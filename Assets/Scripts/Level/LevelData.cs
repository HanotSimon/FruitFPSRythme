using UnityEngine;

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
    [Tooltip("Score à atteindre à la fin de la musique pour gagner (0 = aucune exigence).")]
    public int requiredScore = 0;
}