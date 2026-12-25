using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

/// <summary>
/// Lit le sous-dossier d'un morceau et explique, en phrases claires, ce qui manque ou ne va pas.
/// Ne lève jamais d'exception : tout problème finit dans <see cref="SongInfo.errors"/> ou <see cref="SongInfo.warnings"/>.
/// </summary>
public static class SongFolderReader
{
    static readonly string[] AudioExtensions = { ".mp3", ".ogg", ".wav" };
    static readonly string[] OtherMediaExtensions =
        { ".m4a", ".aac", ".flac", ".wma", ".aiff", ".aif", ".opus", ".mp4", ".webm", ".mkv", ".mov", ".avi", ".mid", ".midi" };
    // Des .txt qui accompagnent souvent un morceau et ne sont pas ses beats.
    static readonly string[] NotesNames = { "lisez-moi", "lisezmoi", "lisez moi", "readme", "read me", "licence", "license", "credits", "crédits", "paroles", "lyrics" };

    const string ExportToMp3 = "Ouvre-le dans Audacity, exporte-le en MP3 et mets le nouveau fichier dans ce dossier.";
    const string AcceptedLabels = " Labels acceptés : " + BeatmapImporter.LabelNames + ".";
    const long BiggestAudio = 500L * 1024 * 1024;
    const long BiggestText = 5L * 1024 * 1024;
    const int QuotedLines = 3;

    public static SongInfo Read(string folder)
    {
        string name = Path.GetFileName(folder);
        SongInfo song = new SongInfo { id = MusicLibrary.FolderPrefix + name, title = name, folder = folder };

        try
        {
            List<string> files = Directory.GetFiles(folder).Where(f => !IsHidden(f)).ToList();
            files.Sort(CompareNames);

            if (files.Count == 0)
            {
                song.errors.Add(EmptyFolderMessage(folder, name));
                return song;
            }

            ReadAudio(song, files);
            ReadBeats(song, files);

            // Vérification rapide, avec une marge : la durée exacte n'est connue qu'une fois le son chargé.
            if (song.IsPlayable && song.duration > 0f)
                song.CheckBeatsAfterEnd(song.duration + 2f, false);
        }
        catch (Exception e)
        {
            song.errors.Add($"Le dossier « {name} » n'a pas pu être lu : {TextFiles.Explain(e)}");
        }

        return song;
    }

    /// <summary>Un fichier audio posé directement dans Musiques : l'oubli le plus courant, à signaler.</summary>
    public static SongInfo ReadLooseFile(string path)
    {
        string file = Path.GetFileName(path);
        string name = Path.GetFileNameWithoutExtension(path);

        SongInfo song = new SongInfo { id = MusicLibrary.FolderPrefix + file, title = name, folder = Path.GetDirectoryName(path) };
        song.errors.Add($"« {file} » est posé directement dans le dossier Musiques. Crée un sous-dossier « {name} » "
            + "et mets-y ce fichier avec le .txt de ses beats.");
        return song;
    }

    public static bool IsAudio(string path)
    {
        return HasExtension(path, AudioExtensions) || HasExtension(path, OtherMediaExtensions);
    }

    public static bool IsHidden(string path)
    {
        return Path.GetFileName(path).StartsWith(".", StringComparison.Ordinal)
            || (File.GetAttributes(path) & FileAttributes.Hidden) != 0;
    }

    /// <summary>Ordre alphabétique, celui de la langue du joueur.</summary>
    public static int CompareNames(string a, string b)
    {
        return string.Compare(Path.GetFileName(a), Path.GetFileName(b), StringComparison.CurrentCultureIgnoreCase);
    }

    // ---------- Audio ----------

    static void ReadAudio(SongInfo song, List<string> files)
    {
        List<string> candidates = files.Where(f => HasExtension(f, AudioExtensions)).ToList();

        if (candidates.Count == 0)
        {
            string other = files.FirstOrDefault(f => HasExtension(f, OtherMediaExtensions));
            song.errors.Add(other != null
                ? $"Dossier « {song.title} » : « {Path.GetFileName(other)} » est au format {Path.GetExtension(other).ToLowerInvariant()}, et le jeu lit seulement .mp3, .ogg et .wav. {ExportToMp3}"
                : $"Dossier « {song.title} » : il manque la musique. Ajoute un fichier .mp3, .ogg ou .wav.");
            return;
        }

        // Le premier qui marche. S'ils ont tous un problème, on explique celui du premier.
        string firstError = null;

        foreach (string path in candidates)
        {
            string error = CheckAudio(song.title, path, out AudioFileProbe probe);
            if (error != null)
            {
                firstError = firstError ?? error;
                continue;
            }

            song.audioPath = path;
            song.audioKind = probe.kind;
            song.duration = probe.duration;

            if (candidates.Count > 1)
                song.warnings.Add($"Dossier « {song.title} » : il y a {candidates.Count} fichiers audio, « {Path.GetFileName(path)} » est utilisé. Garde un seul fichier audio par dossier.");
            if (probe.duration > 20 * 60)
                song.warnings.Add($"Dossier « {song.title} » : la musique dure {FormatTime(probe.duration)}, son chargement peut être long.");
            return;
        }

        song.errors.Add(firstError);
    }

    static bool IsOnlineOnly(string path)
    {
        const int recallOnDataAccess = 0x400000;
        return ((int)File.GetAttributes(path) & recallOnDataAccess) != 0;
    }

    static string CheckAudio(string folderName, string path, out AudioFileProbe probe)
    {
        string start = $"Dossier « {folderName} » : « {Path.GetFileName(path)} »";
        probe = null;

        try
        {
            long size = new FileInfo(path).Length;
            if (size == 0)
                return start + " est vide (0 octet). Remplace-le par ton fichier audio, copié à nouveau.";
            if (size > BiggestAudio)
                return start + $" est trop gros ({size / (1024 * 1024)} Mo, 500 au maximum). {ExportToMp3}";

            // Fichier OneDrive resté en ligne : le lire ici figerait le jeu le temps de le télécharger.
            probe = IsOnlineOnly(path) ? AudioFileProbe.FromName(path) : AudioFileProbe.Read(path);
        }
        catch (Exception e)
        {
            return start + " n'a pas pu être lu : " + TextFiles.Explain(e);
        }

        if (probe.foreignFormat != null)
            return start + $" est en réalité {probe.foreignFormat}. "
                + (probe.foreignFormat.StartsWith("une page web", StringComparison.Ordinal) ? "Télécharge à nouveau la musique." : ExportToMp3);
        if (probe.kind == AudioKind.Unknown)
            return start + " n'est pas un fichier audio, ou il est abîmé. Vérifie qu'il s'ouvre dans un lecteur, puis remplace-le.";
        if (probe.empty)
            return start + " ne contient aucun son. Exporte-le à nouveau depuis Audacity.";

        return null;
    }

    // ---------- Beats ----------

    class BeatFile
    {
        public string path;
        public List<BeatEvent> beats = new List<BeatEvent>();
        public List<string> ignored = new List<string>();
        public List<string> corrected = new List<string>();
        public string error;
    }

    static void ReadBeats(SongInfo song, List<string> files)
    {
        List<BeatFile> candidates = files
            .Where(f => HasExtension(f, ".txt") && !IsNotes(f))
            .Select(f => ReadBeatFile(song.title, f))
            .ToList();

        if (candidates.Count == 0)
        {
            string project = files.FirstOrDefault(f => HasExtension(f, ".aup3", ".aup"));
            song.errors.Add($"Dossier « {song.title} » : il manque le fichier .txt des beats. " + (project != null
                ? $"« {Path.GetFileName(project)} » est le projet Audacity : ouvre-le, fais Fichier, Exporter, Exporter les marqueurs, et mets le .txt dans ce dossier."
                : $"Place les marqueurs dans Audacity puis exporte-les dans ce dossier (explications dans {PlayerFolder.ReadmeName})."));
            return;
        }

        // Le fichier qui contient le plus de beats (le premier par ordre alphabétique en cas d'égalité).
        BeatFile best = candidates.OrderByDescending(c => c.beats.Count).First();
        song.labelsPath = best.path;

        if (best.beats.Count == 0)
        {
            song.errors.Add(best.error);
            return;
        }

        song.beats = best.beats;

        string start = $"Dossier « {song.title} » : « {Path.GetFileName(best.path)} »";
        int usable = candidates.Count(c => c.beats.Count > 0);
        if (usable > 1)
            song.warnings.Add($"Dossier « {song.title} » : {usable} fichiers .txt contiennent des beats, « {Path.GetFileName(best.path)} » est utilisé car il en a le plus. Garde seulement le bon.");
        if (best.ignored.Count > 0)
            song.warnings.Add(start + $" : {Count(best.ignored.Count, "ligne ignorée", "lignes ignorées")}. " + Quote(best.ignored) + AcceptedLabels);
        if (best.corrected.Count > 0)
            song.warnings.Add(start + $" : {Count(best.corrected.Count, "long son sans durée", "longs sons sans durée")}. " + Quote(best.corrected));
    }

    /// <summary>Remplit <see cref="BeatFile.error"/> quand aucun beat n'est utilisable.</summary>
    static BeatFile ReadBeatFile(string folderName, string path)
    {
        BeatFile result = new BeatFile { path = path };
        string start = $"Dossier « {folderName} » : « {Path.GetFileName(path)} »";

        try
        {
            if (new FileInfo(path).Length > BiggestText)
            {
                result.error = start + " est bien trop gros pour un fichier de beats. Exporte à nouveau les marqueurs depuis Audacity.";
                return result;
            }

            string text = TextFiles.Read(path);

            if (string.IsNullOrWhiteSpace(text.Trim('\uFEFF')))
                result.error = start + " est vide. Place les marqueurs dans Audacity, puis exporte-les à nouveau.";
            else if (text.IndexOf('\0') >= 0)
                result.error = start + " n'est pas un fichier texte. Exporte les marqueurs depuis Audacity au lieu de renommer un autre fichier.";
            else
                result.beats = BeatmapImporter.ImportLabels(text, result.ignored, result.corrected);

            if (result.error == null && result.beats.Count == 0)
                result.error = start + $" ne contient aucun beat utilisable. " + Quote(result.ignored, 1) + AcceptedLabels;
        }
        catch (Exception e)
        {
            result.error = start + " n'a pas pu être lu : " + TextFiles.Explain(e);
        }

        return result;
    }

    static bool IsNotes(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        return NotesNames.Any(n => name.StartsWith(n, StringComparison.OrdinalIgnoreCase));
    }

    // ---------- Phrases ----------

    static string EmptyFolderMessage(string folder, string name)
    {
        string inner = Directory.GetDirectories(folder).FirstOrDefault(d => Directory.GetFiles(d).Any(IsAudio));

        return inner != null
            ? $"Dossier « {name} » : les fichiers sont un niveau trop bas, dans « {Path.GetFileName(inner)} ». Remonte-les directement dans « {name} »."
            : $"Le dossier « {name} » est vide. Mets-y un fichier audio (.mp3, .ogg ou .wav) et le .txt de ses beats.";
    }

    static string Quote(List<string> lines, int count = QuotedLines)
    {
        int hidden = lines.Count - Math.Min(count, lines.Count);
        return string.Join(" ", lines.Take(count)) + (hidden > 0 ? $" (et {Count(hidden, "autre ligne", "autres lignes")})." : "");
    }

    public static string Count(int count, string one, string many)
    {
        return count + " " + (count > 1 ? many : one);
    }

    /// <summary>« 3:45 »</summary>
    public static string FormatTime(float seconds)
    {
        int total = (int)Math.Round(seconds);
        return $"{total / 60}:{total % 60:00}";
    }

    static bool HasExtension(string path, params string[] extensions)
    {
        return extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
    }
}
