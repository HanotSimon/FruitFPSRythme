using UnityEngine;

/// <summary>
/// Un niveau préparé dans Unity (arène en prefab + beatmap). Au lancement il est converti en
/// <see cref="MapData"/> : il suit donc exactement le même chemin qu'une map créée par un joueur.
/// </summary>
[CreateAssetMenu(menuName = "Core/Level Data")]
public class LevelData : ScriptableObject
{
    [Header("General")]
    public string levelName;

    [Header("Beatmap")]
    public BeatmapData beatmap;

    [Header("Environment")]
    public GameObject arenaPrefab;

    [Header("Victoire")]
    [Tooltip("Score à atteindre à la fin pour gagner (0 = aucune exigence).")]
    public int requiredScore = 0;

    [Header("Fin de la map")]
    public MapEnd end = MapEnd.AfterLastBeat;
    [Tooltip("Secondes entre le dernier beat et l'écran de fin.")]
    public float endDelay = 3f;

    [Header("Fruits")]
    [Tooltip("Nombre total de fruits (0 = sans limite).")]
    public int totalFruits = 0;
    public int maxFruitsAlive = 8;
    [Tooltip("Part de fruits explosifs, de 0 (aucun) à 1 (tous).")]
    [Range(0f, 1f)] public float explosiveShare = 0.12f;

    [Header("Joueur (0 = la valeur de l'inspecteur du joueur)")]
    public int health = 5;
    public float playerSpeed = 0f;
    public float gravity = 0f;
    public float jumpHeight = 0f;

    public MapData ToMap()
    {
        MapData map = new MapData
        {
            id = name,
            name = levelName,
            builtIn = true,
            music = beatmap != null ? MusicLibrary.BuiltInPrefix + beatmap.name : ""
        };

        map.arena.shape = ArenaShape.Project;
        map.arena.prefab = arenaPrefab != null ? arenaPrefab.name : "";
        map.ambience.preset = "origine";

        map.fruits.total = totalFruits;
        map.fruits.maxAlive = maxFruitsAlive;
        map.fruits.spawnInterval = 0f;
        map.fruits.explosiveShare = explosiveShare;

        map.rules.autoScore = false;
        map.rules.requiredScore = requiredScore;
        map.rules.health = health;
        map.rules.playerSpeed = playerSpeed;
        map.rules.gravity = gravity;
        map.rules.jumpHeight = jumpHeight;
        map.rules.end = end;
        map.rules.endDelay = endDelay;

        if (beatmap != null)
        {
            map.audioOffsetMs = beatmap.beatOffset * 1000f;
            map.rules.perfectWindow = beatmap.perfectWindow;
            map.rules.goodWindow = beatmap.goodWindow;
        }

        return map;
    }
}
