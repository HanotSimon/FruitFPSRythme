using System;
using System.Globalization;
using System.IO;
using System.Text;

/// <summary>Écrit la musique et ses beats sur le disque, dans les formats lus par le jeu.</summary>
public static class SongFiles
{
    /// <summary>WAV stéréo 16 bits.</summary>
    public static void WriteWav(string path, SongStereo sound)
    {
        int bytes = sound.Length * 4;
        using (BinaryWriter w = new BinaryWriter(File.Create(path)))
        {
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + bytes);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);                        // taille du bloc de format
            w.Write((short)1);                  // entiers, sans compression
            w.Write((short)2);
            w.Write(SongDsp.Rate);
            w.Write(SongDsp.Rate * 4);
            w.Write((short)4);
            w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(bytes);

            // Un souffle inaudible cache les petites marches du 16 bits quand le son s'éteint.
            SongRandom random = new SongRandom(16);
            for (int i = 0; i < sound.Length; i++)
            {
                w.Write(To16(sound.L[i], random));
                w.Write(To16(sound.R[i], random));
            }
        }
    }

    static short To16(float x, SongRandom random)
    {
        double noise = random.Next() - random.Next();
        return (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, Math.Round(x * 32767.0 + noise)));
    }

    /// <summary>Le fichier de beats, comme un export de labels d'Audacity : « début, fin, label » séparés par des tabulations.</summary>
    public static void WriteBeats(string path, SongScore score)
    {
        StringBuilder text = new StringBuilder();
        foreach (SongBeat beat in score.Beats)
            text.Append(Seconds(beat.Time)).Append('\t').Append(Seconds(beat.Time + beat.Length)).Append('\t').Append(beat.Label).Append('\n');
        File.WriteAllText(path, text.ToString(), new UTF8Encoding(false));
    }

    static string Seconds(double time) { return time.ToString("0.000000", CultureInfo.InvariantCulture); }
}
