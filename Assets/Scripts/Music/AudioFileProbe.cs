using System;
using System.IO;
using System.Text;

public enum AudioKind { Unknown, Mp3, Ogg, Wav }

/// <summary>
/// Regarde le début d'un fichier audio, sans le charger : est-ce vraiment du son, dans quel format, et combien
/// de temps dure-t-il ? Le vrai format compte, pas l'extension : beaucoup de « .mp3 » sont des fichiers renommés.
/// </summary>
public class AudioFileProbe
{
    public AudioKind kind;
    /// <summary>En secondes, 0 si elle est inconnue. Approximative pour certains MP3.</summary>
    public float duration;
    /// <summary>Ce que le fichier est en réalité, quand le jeu ne sait pas le lire (« un fichier FLAC »). Sinon null.</summary>
    public string foreignFormat;
    /// <summary>Bon format, mais aucun son dedans.</summary>
    public bool empty;

    const int BlockSize = 128 * 1024;

    /// <summary>Sans ouvrir le fichier : on se fie à son extension, la durée sera connue au chargement.</summary>
    public static AudioFileProbe FromName(string path)
    {
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
            case ".wav": return new AudioFileProbe { kind = AudioKind.Wav };
            case ".ogg": return new AudioFileProbe { kind = AudioKind.Ogg };
            default: return new AudioFileProbe { kind = AudioKind.Mp3 };
        }
    }

    public static AudioFileProbe Read(string path)
    {
        AudioFileProbe probe = new AudioFileProbe();

        using (FileStream file = TextFiles.OpenRead(path))
        {
            byte[] head = ReadBlock(file, 0, 4096);

            if (Is(head, 0, "OggS")) probe.ReadOgg(file, head);
            else if ((Is(head, 0, "RIFF") || Is(head, 0, "RF64")) && Is(head, 8, "WAVE")) probe.ReadWav(file);
            else if (Is(head, 0, "fLaC")) probe.foreignFormat = "un fichier FLAC";
            else if (Is(head, 4, "ftyp")) probe.foreignFormat = "un fichier M4A ou MP4";
            else if (Is(head, 0, "FORM")) probe.foreignFormat = "un fichier AIFF";
            else if (Is(head, 0, "\x30\x26\xB2\x75")) probe.foreignFormat = "un fichier WMA";
            else if (Is(head, 0, "\x1A\x45\xDF\xA3")) probe.foreignFormat = "une vidéo WebM ou MKV";
            else if (LooksLikeWebPage(head)) probe.foreignFormat = "une page web, le téléchargement a échoué";
            else probe.ReadMp3(file);
        }

        return probe;
    }

    // ---------- WAV ----------

    void ReadWav(FileStream file)
    {
        kind = AudioKind.Wav;
        long position = 12;
        long bytesPerSecond = 0;

        while (position + 8 <= file.Length)
        {
            byte[] chunk = ReadBlock(file, position, 24);
            if (chunk.Length < 8)
                break;

            long size = UInt32(chunk, 4);
            if (Is(chunk, 0, "fmt ") && chunk.Length >= 20)
            {
                bytesPerSecond = UInt32(chunk, 16);
            }
            else if (Is(chunk, 0, "data"))
            {
                // Un enregistrement interrompu annonce parfois une taille nulle ou absurde.
                long available = file.Length - position - 8;
                if (size == 0 || size > available)
                    size = available;
                duration = bytesPerSecond > 0 ? size / (float)bytesPerSecond : 0f;
                empty = size == 0;
                return;
            }

            position += 8 + size + (size & 1);
        }

        empty = true;
    }

    // ---------- OGG ----------

    void ReadOgg(FileStream file, byte[] head)
    {
        // Le contenu commence après l'en-tête de page (27 octets) et sa table (dont la longueur est à l'octet 26).
        int start = head.Length > 26 ? 27 + head[26] : head.Length;

        if (Is(head, start, "OpusHead"))
        {
            foreignFormat = "un fichier Opus";
            return;
        }

        if (!Is(head, start, "\x01vorbis") || head.Length < start + 16)
        {
            foreignFormat = "un fichier OGG sans piste Vorbis";
            return;
        }

        kind = AudioKind.Ogg;
        long sampleRate = UInt32(head, start + 12);

        byte[] tail = ReadBlock(file, Math.Max(0, file.Length - 70000), 70000);
        for (int i = tail.Length - 14; i >= 0 && sampleRate > 0; i--)
        {
            if (!Is(tail, i, "OggS"))
                continue;

            long samples = BitConverter.ToInt64(tail, i + 6);
            if (samples < 0)
                continue;

            duration = samples / (float)sampleRate;
            empty = samples == 0;
            return;
        }
    }

    // ---------- MP3 ----------

    static readonly int[] Rates = { 44100, 48000, 32000 };
    static readonly int[] Mpeg1Layer3 = { 0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320 };
    static readonly int[] Mpeg1Layer2 = { 0, 32, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 384 };
    static readonly int[] Mpeg2 = { 0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160 };

    struct Frame
    {
        public int length, samples, sampleRate, bitrate, sideInfo;
    }

    void ReadMp3(FileStream file)
    {
        long start = 0;
        byte[] tag = ReadBlock(file, 0, 10);

        // Saute les étiquettes ID3 (titre, artiste, et surtout la pochette, qui peut peser plusieurs Mo).
        while (tag.Length == 10 && Is(tag, 0, "ID3"))
        {
            start += 10 + ((tag[6] & 127) << 21 | (tag[7] & 127) << 14 | (tag[8] & 127) << 7 | (tag[9] & 127));
            if ((tag[5] & 16) != 0)
                start += 10;
            tag = ReadBlock(file, start, 10);
        }

        byte[] block = ReadBlock(file, start, BlockSize);

        for (int i = 0; i + 4 <= block.Length; i++)
        {
            // Deux images de suite au bon endroit : ce n'est pas un hasard, c'est bien du MP3.
            if (!TryReadFrame(block, i, out Frame frame) || !TryReadFrame(block, i + frame.length, out _))
                continue;

            kind = AudioKind.Mp3;
            long frames = CountFrames(block, i, frame);
            duration = frames > 0
                ? frames * (float)frame.samples / frame.sampleRate
                : (file.Length - start - i) * 8f / (frame.bitrate * 1000f);
            return;
        }
    }

    static bool TryReadFrame(byte[] b, int i, out Frame frame)
    {
        frame = default;
        if (i + 4 > b.Length || b[i] != 0xFF || (b[i + 1] & 0xE0) != 0xE0)
            return false;

        int version = (b[i + 1] >> 3) & 3;   // 0 = MPEG 2.5, 2 = MPEG 2, 3 = MPEG 1
        int layer = (b[i + 1] >> 1) & 3;     // 1 = layer III, 2 = layer II
        int bitrateIndex = b[i + 2] >> 4;
        int rateIndex = (b[i + 2] >> 2) & 3;

        if (version == 1 || (layer != 1 && layer != 2) || bitrateIndex == 0 || bitrateIndex == 15 || rateIndex == 3)
            return false;

        bool mpeg1 = version == 3;
        bool mono = (b[i + 3] >> 6) == 3;

        frame.sampleRate = Rates[rateIndex] / (mpeg1 ? 1 : version == 2 ? 2 : 4);
        frame.bitrate = (mpeg1 ? (layer == 1 ? Mpeg1Layer3 : Mpeg1Layer2) : Mpeg2)[bitrateIndex];
        frame.samples = layer == 1 && !mpeg1 ? 576 : 1152;
        frame.length = frame.samples / 8 * frame.bitrate * 1000 / frame.sampleRate + ((b[i + 2] >> 1) & 1);
        frame.sideInfo = mpeg1 ? (mono ? 17 : 32) : (mono ? 9 : 17);
        return true;
    }

    // Les MP3 à débit variable donnent leur nombre d'images dans la première.
    static long CountFrames(byte[] b, int i, Frame frame)
    {
        int info = i + 4 + frame.sideInfo;
        if ((Is(b, info, "Xing") || Is(b, info, "Info")) && info + 12 <= b.Length && (b[info + 7] & 1) != 0)
            return BigEndian(b, info + 8);
        if (Is(b, i + 36, "VBRI") && i + 54 <= b.Length)
            return BigEndian(b, i + 50);
        return 0;
    }

    // ---------- Octets ----------

    static byte[] ReadBlock(FileStream file, long position, int size)
    {
        if (position >= file.Length)
            return Array.Empty<byte>();

        byte[] block = new byte[Math.Min(size, file.Length - position)];
        file.Position = position;

        int count = 0;
        while (count < block.Length)
        {
            int read = file.Read(block, count, block.Length - count);
            if (read == 0)
                break;
            count += read;
        }

        return block;
    }

    static bool Is(byte[] b, int start, string signature)
    {
        if (start < 0 || start + signature.Length > b.Length)
            return false;

        for (int i = 0; i < signature.Length; i++)
        {
            if (b[start + i] != signature[i])
                return false;
        }

        return true;
    }

    static bool LooksLikeWebPage(byte[] head)
    {
        string text = Encoding.ASCII.GetString(head, 0, Math.Min(head.Length, 200)).TrimStart('?', ' ', '\r', '\n', '\t').ToLowerInvariant();
        return text.StartsWith("<!doctype", StringComparison.Ordinal) || text.StartsWith("<html", StringComparison.Ordinal);
    }

    static long UInt32(byte[] b, int i)
    {
        return b[i] | (long)b[i + 1] << 8 | (long)b[i + 2] << 16 | (long)b[i + 3] << 24;
    }

    static long BigEndian(byte[] b, int i)
    {
        return (long)b[i] << 24 | (long)b[i + 1] << 16 | (long)b[i + 2] << 8 | b[i + 3];
    }
}
