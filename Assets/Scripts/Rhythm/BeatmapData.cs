using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Rhythm/Beatmap")]
public class BeatmapData : ScriptableObject
{
    public AudioClip musicClip;

    [Tooltip("Fichier .txt de labels (début\\tfin\\tlabel), importé comme TextAsset.")]
    public TextAsset labels;

    [Header("Timing")]
    public float musicOffset = 0f;

    [Header("Windows")]
    public float perfectWindow = 0.08f;
    public float goodWindow = 0.15f;

    public List<BeatEvent> beatEvents;
}

public enum BeatAction
{
    Shoot,
    Dash,
    Finisher
}

[System.Serializable]
public class BeatEvent
{
    public float time;
    public BeatAction action;
}
