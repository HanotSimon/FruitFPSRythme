using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Prépare la partie : construit la map choisie dans le menu, place le joueur, charge la musique,
/// puis donne le départ. Les niveaux du projet et les maps des joueurs passent tous par ici.
/// </summary>
public class LevelManager : MonoBehaviour
{
#if UNITY_EDITOR
    // Niveau lancé quand on démarre cette scène directement dans Unity : touches 1 et 2, gardé quand la scène se recharge.
    private static int editorLevel = 1;
#endif

    /// <summary>La map en cours, une fois construite.</summary>
    public static BuiltMap CurrentMap { get; private set; }

    /// <summary>Vrai tant que la musique n'est pas prête.</summary>
    public static bool Loading { get; private set; }

    /// <summary>Tout est prêt, le compte à rebours commence.</summary>
    public static event System.Action<MapData> Started;

    void Start()
    {
        MapData map = GameSession.Map;

#if UNITY_EDITOR
        // Scène lancée directement depuis Unity : niveau 1 par défaut.
        LevelData[] levels = GameAssets.Instance != null ? GameAssets.Instance.levels : null;
        if (map == null && levels != null && levels.Length >= editorLevel && levels[editorLevel - 1] != null)
            map = levels[editorLevel - 1].ToMap();
#endif

        if (map == null)
        {
            Debug.LogError("Aucune map à lancer.");
            return;
        }

        StartCoroutine(Load(map));
    }

    void OnDestroy()
    {
        CurrentMap = null;
        Loading = false;
    }

#if UNITY_EDITOR
    void Update()
    {
        if (GameSession.Map != null || Keyboard.current == null)
            return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame) { editorLevel = 1; GameSession.Restart(); }
        if (Keyboard.current.digit2Key.wasPressedThisFrame) { editorLevel = 2; GameSession.Restart(); }
    }
#endif

    // Une grosse musique sur un disque lent : on peut renoncer.
    void LateUpdate()
    {
        if (Loading && !SceneChanger.Busy && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            GameSession.Leave();
    }

    IEnumerator Load(MapData map)
    {
        Loading = true;
        GameInput.Blocked = true;
        GameHud.Create();

        CurrentMap = MapBuilder.Build(map, null);
        AddMissingSpawnPoints(CurrentMap, map.arena.size);
        EnemyDirector.Configure(map.fruits);

        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            player.ApplyRules(map.rules);
            player.PlaceAt(CurrentMap.playerPosition, CurrentMap.playerYaw, CurrentMap.killHeight);
        }

        // Musique : celles des dossiers externes se chargent en quelques secondes.
        SongInfo song = MusicLibrary.Find(map.music);
        string error = null;
        AudioClip clip = null;

        if (song == null)
            error = MusicLibrary.NotFound;
        else if (!song.IsPlayable)
            error = song.errors[0];
        else
            yield return MusicLibrary.LoadClip(song, c => clip = c, e => error = e);

        if (clip == null)
        {
            // Une erreur connue d'avance arrive avant le Start du joueur, qui cacherait le curseur juste après.
            yield return null;
            Loading = false;
            GameStateManager.ShowLoadingError(map, error ?? "La musique n'a pas pu être chargée.");
            yield break;
        }

        // Copie de travail : les fichiers du projet ne sont jamais modifiés en jouant.
        BeatmapData beatmap = ScriptableObject.CreateInstance<BeatmapData>();
        beatmap.name = song.title;
        beatmap.songTitle = song.title;
        beatmap.musicClip = clip;
        beatmap.musicOffset = song.builtIn != null ? song.builtIn.musicOffset : 0f;
        beatmap.beatOffset = map.audioOffsetMs * 0.001f;
        beatmap.perfectWindow = map.rules.perfectWindow;
        beatmap.goodWindow = map.rules.goodWindow;
        beatmap.beatEvents = song.beats;

        GameStateManager.Create(map, MapRules.RequiredScore(map, song.beats));

        Loading = false;
        GameInput.Blocked = false;

        RhythmManager.Instance.Load(beatmap);
        Started?.Invoke(map);
    }

    /// <summary>Une map sans aucun point d'apparition reste jouable : on en met quatre autour du joueur.</summary>
    static void AddMissingSpawnPoints(BuiltMap map, float arenaSize)
    {
        if (FindAnyObjectByType<SpawnPoint>() != null)
            return;

        float distance = Mathf.Clamp(arenaSize * 0.28f, 8f, 25f);
        for (int i = 0; i < 4; i++)
        {
            GameObject point = new GameObject("Apparition de secours " + (i + 1));
            point.transform.SetParent(map.root, false);
            point.transform.position = map.playerPosition
                + Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward * distance + Vector3.up;
            point.AddComponent<SpawnPoint>().spawnRadius = 5f;
        }
    }
}
