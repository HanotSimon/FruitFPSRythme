using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>Une musique jouable : une de celles du projet, ou un sous-dossier de Documents\FruitFPSRythme\Musiques.</summary>
public class SongInfo
{
    /// <summary>Identifiant écrit dans les maps : « projet/SongA » ou « dossier/Mon morceau ».</summary>
    public string id;
    public string title;

    /// <summary>Beatmap du projet (null pour une musique d'un dossier).</summary>
    public BeatmapData builtIn;
    public string folder;
    public string audioPath;
    public string labelsPath;

    /// <summary>Le vrai format du fichier audio, quelle que soit son extension.</summary>
    public AudioKind audioKind;

    /// <summary>En secondes, 0 si elle est inconnue. Exacte une fois la musique chargée.</summary>
    public float duration;

    /// <summary>Beats lus dans le .txt, triés. Jamais null.</summary>
    public List<BeatEvent> beats = new List<BeatEvent>();

    /// <summary>Ce qui empêche de jouer cette musique, en phrases claires qui disent quoi corriger.</summary>
    public List<string> errors = new List<string>();
    /// <summary>Ce qui mérite d'être corrigé, mais n'empêche pas de jouer.</summary>
    public List<string> warnings = new List<string>();

    public bool IsPlayable => errors.Count == 0;

    string endWarning;
    bool trimmed;

    /// <summary>Prévient si des beats sont placés après la fin de la musique, et les retire si demandé : ils seraient injouables.</summary>
    internal void CheckBeatsAfterEnd(float end, bool remove)
    {
        // Déjà fait au chargement précédent : l'avertissement reste affiché.
        if (trimmed)
            return;

        if (endWarning != null)
            warnings.Remove(endWarning);

        int late = beats.Count(b => b.time >= end);
        endWarning = late == 0 ? null
            : $"Dossier « {title} » : {SongFolderReader.Count(late, "beat est placé", "beats sont placés")} après la fin de la musique"
            + $" ({SongFolderReader.FormatTime(duration)}) et ne {(late > 1 ? "seront pas joués" : "sera pas joué")}. Vérifie que le .txt va bien avec ce fichier audio.";

        if (endWarning != null)
            warnings.Add(endWarning);

        if (!remove)
            return;

        // Une nouvelle liste : celle d'une partie en cours ne doit pas changer.
        trimmed = true;
        beats = beats
            .Where(b => b.time < end)
            .Select(b => b.EndTime <= end ? b : new BeatEvent { time = b.time, action = b.action, duration = end - b.time })
            .ToList();
    }
}

/// <summary>
/// La liste des musiques proposées, et leur chargement.
/// </summary>
public static class MusicLibrary
{
    public const string BuiltInPrefix = "projet/";
    public const string FolderPrefix = "dossier/";

    const float LoadTimeout = 60f;

    static readonly List<SongInfo> songs = new List<SongInfo>();
    // Musiques des maps fournies, lues directement dans le jeu quand le joueur a supprimé leur copie.
    static readonly Dictionary<string, SongInfo> examples = new Dictionary<string, SongInfo>();
    static bool listed;

    /// <summary>La liste vient d'être relue.</summary>
    public static event Action Refreshed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        songs.Clear();
        examples.Clear();
        loaded.Clear();
        listed = false;
        Refreshed = null;
    }

    /// <summary>Toutes les musiques, y compris celles qui ont un problème (voir <see cref="SongInfo.errors"/>).</summary>
    public static IReadOnlyList<SongInfo> Songs
    {
        get
        {
            if (!listed)
                ReadAll();
            return songs;
        }
    }

    /// <summary>Relit le dossier Musiques.</summary>
    public static void Refresh()
    {
        ReadAll();
        Refreshed?.Invoke();
    }

    /// <summary>La musique d'une map, ou null si elle n'existe plus.</summary>
    public static SongInfo Find(string id)
    {
        if (string.IsNullOrEmpty(id))
            return null;

        // Un nom de dossier peut changer de majuscules, ou d'écriture des accents, en passant d'un PC à l'autre.
        id = id.Trim().Normalize(NormalizationForm.FormC);

        foreach (SongInfo song in Songs)
        {
            if (string.Equals(song.id.Normalize(NormalizationForm.FormC), id, StringComparison.OrdinalIgnoreCase))
                return song;
        }

        return FindExample(id);
    }

    // ---------- Liste ----------

    static void ReadAll()
    {
        listed = true;
        songs.Clear();
        examples.Clear();

        GameAssets assets = GameAssets.Instance;
        if (assets != null)
        {
            foreach (LevelData level in assets.levels)
            {
                if (level != null && level.beatmap != null && songs.All(s => s.builtIn != level.beatmap))
                    songs.Add(ReadBuiltIn(level.beatmap));
            }
        }

        PlayerFolder.Prepare();

        try
        {
            if (!Directory.Exists(GameFolders.Music))
                return;

            List<string> folders = Directory.GetDirectories(GameFolders.Music).Where(d => !SongFolderReader.IsHidden(d)).ToList();
            folders.Sort(SongFolderReader.CompareNames);
            foreach (string folder in folders)
                songs.Add(SongFolderReader.Read(folder));

            List<string> loose = Directory.GetFiles(GameFolders.Music).Where(SongFolderReader.IsAudio).ToList();
            loose.Sort(SongFolderReader.CompareNames);
            foreach (string file in loose)
                songs.Add(SongFolderReader.ReadLooseFile(file));
        }
        catch (Exception e)
        {
            Debug.LogWarning("Dossier Musiques illisible : " + e.Message);
        }
    }

    static SongInfo ReadBuiltIn(BeatmapData beatmap)
    {
        SongInfo song = new SongInfo
        {
            id = BuiltInPrefix + beatmap.name,
            title = CleanTitle(beatmap),
            builtIn = beatmap,
            duration = beatmap.musicClip != null ? beatmap.musicClip.length : 0f,
            // Le .txt fait foi, comme dans RhythmManager. La liste de l'asset n'est qu'une copie faite dans Unity.
            beats = beatmap.labels != null
                ? BeatmapImporter.ImportLabels(beatmap.labels.text)
                : new List<BeatEvent>(beatmap.beatEvents ?? new List<BeatEvent>())
        };

        if (beatmap.musicClip == null)
            song.errors.Add($"« {song.title} » : la beatmap « {beatmap.name} » n'a pas de musique. Remplis son champ Music Clip dans Unity.");
        else if (song.beats.Count == 0)
            song.errors.Add($"« {song.title} » : la beatmap « {beatmap.name} » n'a aucun beat. Remplis son champ Labels dans Unity.");

        return song;
    }

    // « ACDC - Back In Black (Official Video) » devient « ACDC - Back In Black ». Un titre écrit à la main reste tel quel.
    static string CleanTitle(BeatmapData beatmap)
    {
        if (!string.IsNullOrWhiteSpace(beatmap.songTitle))
            return beatmap.songTitle.Trim();

        string title = Regex.Replace(beatmap.Title.Replace('_', ' '),
            @"\s*[\(\[][^\)\]]*\b(official|officiel|video|vidéo|lyrics?|paroles|audio|hd|hq|4k|remastered)\b[^\)\]]*[\)\]]", "", RegexOptions.IgnoreCase).Trim();

        return title.Length > 0 ? char.ToUpper(title[0]) + title.Substring(1) : beatmap.name;
    }

    static SongInfo FindExample(string id)
    {
        if (!id.StartsWith(FolderPrefix, StringComparison.OrdinalIgnoreCase))
            return null;

        if (!examples.TryGetValue(id, out SongInfo song))
        {
            string name = id.Substring(FolderPrefix.Length);
            if (name.Length > 0 && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && name.Trim('.').Length > 0)
            {
                string folder = Path.Combine(GameFolders.Examples, name);
                if (Directory.Exists(folder))
                    song = SongFolderReader.Read(folder);
            }

            examples[id] = song;
        }

        return song;
    }

    // ---------- Chargement ----------

    class LoadedClip
    {
        public string key;
        public AudioClip clip;
        public bool builtIn;
    }

    // Du plus ancien au plus récent. Deux et pas un : le menu peut encore faire disparaître la musique
    // précédente en fondu pendant que la suivante se charge.
    const int ClipsInMemory = 2;
    static readonly List<LoadedClip> loaded = new List<LoadedClip>();

    /// <summary>
    /// Charge le son d'une musique (coroutine). Appelle <paramref name="onReady"/> avec le clip,
    /// ou <paramref name="onError"/> avec une phrase claire. Immédiat si c'est la dernière musique chargée.
    /// </summary>
    public static string NotFound => "La musique de cette map est introuvable. Vérifie que son dossier est bien dans " + GameFolders.Music + ".";

    public static IEnumerator LoadClip(SongInfo song, Action<AudioClip> onReady, Action<string> onError)
    {
        if (song == null)
        {
            onError?.Invoke(NotFound);
            yield break;
        }

        if (!song.IsPlayable)
        {
            onError?.Invoke(song.errors[0]);
            yield break;
        }

        AudioClip clip = null;
        string error = null;
        IEnumerator loading = song.builtIn != null
            ? LoadBuiltIn(song, c => clip = c, e => error = e)
            : LoadFile(song, c => clip = c, e => error = e);

        while (loading.MoveNext())
            yield return loading.Current;

        if (error != null || clip == null)
            onError?.Invoke(error ?? $"« {song.title} » n'a pas pu être chargée.");
        else
            onReady?.Invoke(clip);
    }

    static IEnumerator LoadBuiltIn(SongInfo song, Action<AudioClip> onReady, Action<string> onError)
    {
        AudioClip clip = song.builtIn.musicClip;

        if (clip == null)
        {
            onError($"« {song.title} » n'a plus de fichier audio dans le projet.");
            yield break;
        }

        if (clip.loadState == AudioDataLoadState.Unloaded || clip.loadState == AudioDataLoadState.Failed)
            clip.LoadAudioData();

        float limit = Time.realtimeSinceStartup + LoadTimeout;
        while (clip.loadState == AudioDataLoadState.Loading && Time.realtimeSinceStartup < limit)
            yield return null;

        if (clip.loadState != AudioDataLoadState.Loaded)
        {
            onError($"« {song.title} » n'a pas pu être chargée. Relance le jeu, et réinstalle-le si ça recommence.");
            yield break;
        }

        Remember(song.id, clip, true);
        onReady(clip);
    }

    static IEnumerator LoadFile(SongInfo song, Action<AudioClip> onReady, Action<string> onError)
    {
        string file = Path.GetFileName(song.audioPath);
        string start = $"Dossier « {song.title} » : « {file} »";

        if (!TryDescribe(song.audioPath, out string key, out string uri, out string problem))
        {
            onError(start + " n'a pas pu être lu : " + problem);
            yield break;
        }

        AudioClip clip = Recall(key);

        if (clip == null)
        {
            using (UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(uri, TypeOf(song.audioKind)))
            {
                request.SendWebRequest();

                float limit = Time.realtimeSinceStartup + LoadTimeout;
                while (!request.isDone && Time.realtimeSinceStartup < limit)
                    yield return null;

                if (!request.isDone)
                {
                    request.Abort();
                    onError(start + " met trop de temps à se charger. Copie-le sur le disque de l'ordinateur, ou exporte-le en MP3.");
                    yield break;
                }

                if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.ProtocolError)
                {
                    onError(start + $" n'a pas pu être lu ({request.error}). Vérifie qu'il s'ouvre dans un lecteur audio.");
                    yield break;
                }

                clip = TakeClip(request);

                while (clip != null && clip.loadState == AudioDataLoadState.Loading && Time.realtimeSinceStartup < limit)
                    yield return null;
            }

            if (clip == null || clip.loadState != AudioDataLoadState.Loaded || clip.samples == 0)
            {
                if (clip != null)
                    UnityEngine.Object.Destroy(clip);
                onError(start + " est abîmé ou dans un format que le jeu ne sait pas lire. Ouvre-le dans Audacity et exporte-le en MP3.");
                yield break;
            }

            clip.name = song.title;

            // La même musique a pu être demandée deux fois de suite : on garde la première arrivée.
            AudioClip twin = Recall(key);
            if (twin != null)
            {
                UnityEngine.Object.Destroy(clip);
                clip = twin;
            }
        }

        Remember(key, clip, false);

        song.duration = clip.length;
        song.CheckBeatsAfterEnd(clip.length, true);

        if (song.beats.Count == 0)
        {
            onError($"Dossier « {song.title} » : tous les beats sont après la fin de la musique ({SongFolderReader.FormatTime(clip.length)}). "
                + "Le .txt ne va sans doute pas avec ce fichier audio.");
            yield break;
        }

        onReady(clip);
    }

    // La date et la taille font partie de la clé : un fichier remplacé est rechargé.
    static bool TryDescribe(string path, out string key, out string uri, out string problem)
    {
        key = uri = problem = null;

        try
        {
            FileInfo info = new FileInfo(path);
            key = path + "|" + info.Length + "|" + info.LastWriteTimeUtc.Ticks;
            // Unity prend un « + » pour une espace : il faut le protéger en plus du reste.
            uri = new Uri(path).AbsoluteUri.Replace("+", "%2B");

            // L'ouvrir pour de bon donne une cause précise (supprimé, verrouillé...), ce que Unity ne fait pas.
            TextFiles.OpenRead(path).Dispose();
            return true;
        }
        catch (Exception e)
        {
            problem = TextFiles.Explain(e);
            return false;
        }
    }

    static AudioClip TakeClip(UnityWebRequest request)
    {
        try
        {
            return DownloadHandlerAudioClip.GetContent(request);
        }
        catch (Exception)
        {
            // Unity lève une exception quand les données ne sont pas du son.
            return null;
        }
    }

    static AudioType TypeOf(AudioKind kind)
    {
        switch (kind)
        {
            case AudioKind.Ogg: return AudioType.OGGVORBIS;
            case AudioKind.Wav: return AudioType.WAV;
            default: return AudioType.MPEG;
        }
    }

    // ---------- Mémoire ----------

    static AudioClip Recall(string key)
    {
        foreach (LoadedClip item in loaded)
        {
            if (item.key == key && item.clip != null)
                return item.clip;
        }

        return null;
    }

    static void Remember(string key, AudioClip clip, bool builtIn)
    {
        loaded.RemoveAll(item => item.clip == null || item.clip == clip);
        loaded.Add(new LoadedClip { key = key, clip = clip, builtIn = builtIn });

        while (loaded.Count > ClipsInMemory)
        {
            LoadedClip oldest = loaded[0];
            loaded.RemoveAt(0);

            // Un clip du projet se décharge seulement : le détruire abîmerait l'asset.
            if (oldest.builtIn)
                oldest.clip.UnloadAudioData();
            else
                UnityEngine.Object.Destroy(oldest.clip);
        }
    }
}
