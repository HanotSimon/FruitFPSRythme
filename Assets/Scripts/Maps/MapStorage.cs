using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>Lit, enregistre et range les maps du joueur (un fichier .json par map dans Documents\FruitFPSRythme\Maps).</summary>
public static class MapStorage
{
    /// <summary>Sous-dossier de StreamingAssets/Exemples : ses maps sont proposées comme niveaux fournis.</summary>
    public const string ExampleMapsFolder = "Maps";

    const string TrashFolder = "Corbeille";
    const string Extension = ".json";
    const int LongestFileName = 60;

    static readonly List<string> problems = new List<string>();

    static string Trash => Path.Combine(GameFolders.Maps, TrashFolder);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        problems.Clear();
    }

    /// <summary>Fichiers de maps illisibles trouvés par le dernier <see cref="LoadAll"/>, en phrases claires.</summary>
    public static IReadOnlyList<string> Problems => problems;

    // ---------- Lecture ----------

    /// <summary>Les niveaux fournis, puis les maps du joueur (la dernière modifiée d'abord). Relit le dossier.</summary>
    public static List<MapData> LoadAll()
    {
        problems.Clear();
        GameFolders.EnsureExist();

        List<MapData> maps = LoadBuiltIn();
        maps.AddRange(LoadPlayerMaps(new HashSet<string>(maps.Select(m => m.id))));
        return maps;
    }

    static List<MapData> LoadBuiltIn()
    {
        List<MapData> maps = new List<MapData>();
        GameAssets assets = GameAssets.Instance;

        if (assets != null)
        {
            foreach (LevelData level in assets.levels)
            {
                if (level == null)
                    continue;

                MapData map = level.ToMap();
                MapRules.Repair(map);
                maps.Add(map);
            }
        }

        foreach (string path in FindFiles(Path.Combine(GameFolders.Examples, ExampleMapsFolder)))
        {
            MapData map = ReadMap(path, out string problem);
            if (problem != null)
                Debug.LogWarning("Map fournie : " + problem);
            if (map == null)
                continue;

            map.builtIn = true;
            map.filePath = "";
            maps.Add(map);
        }

        return maps;
    }

    static List<MapData> LoadPlayerMaps(HashSet<string> usedIds)
    {
        List<MapData> maps = new List<MapData>();

        foreach (string path in FindFiles(GameFolders.Maps))
        {
            MapData map = ReadMap(path, out string problem);
            if (problem != null)
                problems.Add(problem);
            if (map != null)
                maps.Add(map);
        }

        // Un fichier copié dans l'explorateur a le même identifiant que l'original : les deux partageraient leur meilleur
        // score. La copie reçoit le sien. L'original est celui qui porte le nom de sa map, sinon le plus ancien.
        foreach (MapData map in maps.OrderByDescending(HasOwnName).ThenBy(m => TimeOf(m, File.GetCreationTimeUtc)))
        {
            if (!usedIds.Add(map.id))
                MakeIndependent(map, usedIds);
        }

        return maps.OrderByDescending(m => TimeOf(m, File.GetLastWriteTimeUtc)).ToList();
    }

    static List<string> FindFiles(string folder)
    {
        try
        {
            if (!Directory.Exists(folder))
                return new List<string>();

            // Windows compte aussi « .json.bak » pour « *.json » dans certains cas : on vérifie l'extension nous-mêmes.
            List<string> files = Directory.GetFiles(folder)
                .Where(f => f.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) && !SongFolderReader.IsHidden(f)).ToList();
            files.Sort(SongFolderReader.CompareNames);
            return files;
        }
        catch (Exception e)
        {
            problems.Add($"Le dossier des maps n'a pas pu être lu : {TextFiles.Explain(e)}");
            return new List<string>();
        }
    }

    /// <summary>Lit un fichier de map. Null s'il est inutilisable ; <paramref name="problem"/> peut aussi être un simple avertissement.</summary>
    static MapData ReadMap(string path, out string problem)
    {
        string file = $"« {Path.GetFileName(path)} »";
        problem = null;

        try
        {
            string text = TextFiles.Read(path);
            if (string.IsNullOrWhiteSpace(text.Trim('\uFEFF', '\0')))
            {
                problem = file + " est vide : supprime-le, ou remplace-le par une copie de la map.";
                return null;
            }

            // N'importe quel JSON se convertirait en map par défaut : on vérifie que c'en est vraiment une.
            Dictionary<string, object> parts = JsonFiles.FromJson<Dictionary<string, object>>(text);
            if (parts == null || !(parts.ContainsKey("musique") || parts.ContainsKey("arene") || parts.ContainsKey("objets")))
            {
                problem = file + " n'est pas une map de Pulp Riff. Retire-le du dossier Maps.";
                return null;
            }

            List<string> ignored = new List<string>();
            MapData map = JsonFiles.FromJson<MapData>(text, ignored);
            MapRules.Repair(map);
            map.filePath = path;

            if (map.version > MapData.CurrentVersion)
                problem = file + " vient d'une version plus récente du jeu : une partie de la map peut manquer.";
            else if (ignored.Count > 0)
                problem = file + $" : valeur illisible pour « {string.Join(" », « ", ignored.Take(3))} »"
                    + (ignored.Count > 3 ? $" et {SongFolderReader.Count(ignored.Count - 3, "autre", "autres")}" : "") + ", remplacée par celle par défaut.";

            return map;
        }
        catch (JsonReaderException e) when (e.LineNumber > 0)
        {
            problem = file + $" est mal écrit, vers la ligne {e.LineNumber} : il manque sans doute une virgule, un guillemet ou une accolade. "
                + "Corrige-le dans le Bloc-notes, ou retire-le du dossier Maps.";
        }
        catch (JsonException)
        {
            problem = file + " n'est pas une map de Pulp Riff. Retire-le du dossier Maps.";
        }
        catch (Exception e)
        {
            problem = file + " n'a pas pu être lu : " + TextFiles.Explain(e);
        }

        return null;
    }

    static bool HasOwnName(MapData map)
    {
        return string.Equals(Path.GetFileNameWithoutExtension(map.filePath), FileNameFor(map.name), StringComparison.OrdinalIgnoreCase);
    }

    static DateTime TimeOf(MapData map, Func<string, DateTime> read)
    {
        try
        {
            return read(map.filePath);
        }
        catch (Exception)
        {
            return DateTime.MinValue;
        }
    }

    // La copie prend aussi le nom de son fichier (« X - Copie »), pour qu'on la distingue dans la liste.
    static void MakeIndependent(MapData copy, HashSet<string> usedIds)
    {
        copy.id = MapRules.NewId();
        copy.name = Path.GetFileNameWithoutExtension(copy.filePath);
        usedIds.Add(copy.id);

        try
        {
            // La date ne change pas : la map garde sa place dans la liste.
            DateTime modified = File.GetLastWriteTimeUtc(copy.filePath);
            JsonFiles.Write(copy.filePath, copy);
            File.SetLastWriteTimeUtc(copy.filePath, modified);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Copie de map non enregistrée : " + e.Message);
        }
    }

    // ---------- Écriture ----------

    /// <summary>Enregistre la map (le fichier porte son nom). Renvoie un message d'erreur, ou null si tout va bien.</summary>
    public static string Save(MapData map)
    {
        if (map == null)
            return "Il n'y a aucune map à enregistrer.";
        if (map.builtIn)
            return $"« {map.name} » est fournie avec le jeu : duplique-la pour la modifier.";

        try
        {
            if (string.IsNullOrWhiteSpace(map.id))
                map.id = MapRules.NewId();
            if (string.IsNullOrWhiteSpace(map.name))
                map.name = "Map sans nom";

            string previous = !string.IsNullOrEmpty(map.filePath) && File.Exists(map.filePath) ? map.filePath : null;
            string path = FindPath(map, previous);

            bool renamed = previous != null && !SamePath(previous, path);
            if (renamed)
                File.SetAttributes(previous, File.GetAttributes(previous) & ~FileAttributes.ReadOnly);

            JsonFiles.Write(path, map);
            map.filePath = path;

            // La map a changé de nom : l'ancien fichier part seulement une fois le nouveau bien écrit.
            if (renamed)
                DeleteOld(previous);

            return null;
        }
        catch (Exception e)
        {
            return $"« {map.name} » n'a pas pu être enregistrée : {TextFiles.Explain(e)}";
        }
    }

    // Un ancien fichier retenu par un antivirus ne doit pas faire croire que la map n'est pas enregistrée.
    static void DeleteOld(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Ancien fichier de map non supprimé : " + path + " (" + e.Message + ")");
        }
    }

    // « Nom.json », ou « Nom (2).json » si une autre map s'appelle déjà comme ça.
    static string FindPath(MapData map, string previous)
    {
        string name = FileNameFor(map.name);

        for (int number = 1; ; number++)
        {
            string path = Path.Combine(GameFolders.Maps, number == 1 ? name + Extension : $"{name} ({number}){Extension}");

            if (previous != null && SamePath(path, previous))
                return previous;
            if (!File.Exists(path) && !Directory.Exists(path))
                return path;
            if (previous == null && IdIn(path) == map.id)
                return path;
        }
    }

    static string IdIn(string path)
    {
        return ReadMap(path, out _)?.id;
    }

    static bool SamePath(string a, string b)
    {
        return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Un nom de fichier que Windows accepte, le plus proche possible du nom de la map (sans l'extension).</summary>
    public static string FileNameFor(string mapName)
    {
        const string forbidden = "<>:\"/\\|?*";
        StringBuilder text = new StringBuilder();

        foreach (char c in (mapName ?? "").Normalize(NormalizationForm.FormC))
        {
            if (forbidden.IndexOf(c) >= 0)
                text.Append('-');
            else if (char.IsWhiteSpace(c))
                text.Append(' ');
            else if (!char.IsControl(c) && char.GetUnicodeCategory(c) != UnicodeCategory.Format)
                text.Append(c);
        }

        string name = Regex.Replace(text.ToString(), " {2,}", " ").Trim();

        if (name.Length > LongestFileName)
        {
            // Ne pas couper un émoji en deux : il est fait de deux caractères.
            int length = char.IsHighSurrogate(name[LongestFileName - 1]) ? LongestFileName - 1 : LongestFileName;
            name = name.Substring(0, length);
        }

        // Windows retire lui-même les points et espaces de la fin.
        name = name.TrimEnd('.', ' ');

        if (name.Length == 0)
            return "Map";

        // Noms réservés par Windows depuis MS-DOS, même suivis d'un point.
        if (Regex.IsMatch(name, @"^(CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|(COM|LPT)[0-9¹²³])\s*(\.|$)", RegexOptions.IgnoreCase))
            name = "Map " + name;

        return name;
    }

    // ---------- Ranger ----------

    /// <summary>Copie modifiable d'une map, enregistrée tout de suite sous un nouveau nom.</summary>
    public static MapData Duplicate(MapData map)
    {
        MapData copy = Duplicate(map, out string error);
        if (error != null)
            Debug.LogWarning(error);
        return copy;
    }

    /// <summary>Même chose. La copie est rendue même si elle n'a pas pu être enregistrée (voir <paramref name="error"/>).</summary>
    public static MapData Duplicate(MapData map, out string error)
    {
        MapData copy = map.Clone();
        copy.id = MapRules.NewId();
        copy.builtIn = false;
        copy.filePath = "";
        copy.name = NameOfCopy(map.name, new HashSet<string>(LoadAll().Select(m => m.name), StringComparer.CurrentCultureIgnoreCase));

        error = Save(copy);
        return copy;
    }

    // La copie de « X (copie) » s'appelle « X (copie 2) », pas « X (copie) (copie) ».
    static string NameOfCopy(string name, HashSet<string> used)
    {
        string original = Regex.Replace(name ?? "", @"\s*\(copie( \d+)?\)$", "");
        string copy = original + " (copie)";

        for (int number = 2; used.Contains(copy); number++)
            copy = $"{original} (copie {number})";

        return copy;
    }

    /// <summary>Envoie la map dans le dossier Maps\Corbeille, d'où elle peut être récupérée à la main. Renvoie un message d'erreur, ou null.</summary>
    public static string Delete(MapData map)
    {
        if (map == null)
            return null;
        if (map.builtIn)
            return $"« {map.name} » est fournie avec le jeu : elle ne peut pas être supprimée.";

        try
        {
            if (!string.IsNullOrEmpty(map.filePath) && File.Exists(map.filePath))
            {
                Directory.CreateDirectory(Trash);

                string name = Path.GetFileNameWithoutExtension(map.filePath);
                string target = Path.Combine(Trash, name + Extension);
                for (int number = 2; File.Exists(target); number++)
                    target = Path.Combine(Trash, $"{name} ({number}){Extension}");

                File.Move(map.filePath, target);
            }

            map.filePath = "";
            return null;
        }
        catch (Exception e)
        {
            return $"« {map.name} » n'a pas pu être supprimée : {TextFiles.Explain(e)}";
        }
    }
}
