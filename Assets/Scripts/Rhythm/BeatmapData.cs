using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Rhythm/Beatmap")]
public class BeatmapData : ScriptableObject
{
    [Tooltip("Nom de la musique affiché dans les menus (vide = nom du fichier audio).")]
    public string songTitle;

    public AudioClip musicClip;

    [Tooltip("Fichier .txt de labels (début\\tfin\\tlabel), importé comme TextAsset.")]
    public TextAsset labels;

    [Header("Timing")]
    [Tooltip("La musique commence à cette position, en secondes.")]
    public float musicOffset = 0f;
    [Tooltip("Décale tous les beats, en secondes (positif = beats plus tard).")]
    public float beatOffset = 0f;

    [Header("Windows")]
    public float perfectWindow = 0.08f;
    public float goodWindow = 0.15f;

    public List<BeatEvent> beatEvents;

    public string Title
    {
        get
        {
            if (!string.IsNullOrEmpty(songTitle)) return songTitle;
            return musicClip != null ? musicClip.name : name;
        }
    }
}

public enum BeatAction
{
    Shoot,
    Dash,
    Finisher,
    Scream,     // action longue : flammes, touche maintenue
    Chainsaw    // action longue : tronçonneuse, touche maintenue
}

[System.Serializable]
public class BeatEvent
{
    public float time;
    public BeatAction action;

    [Tooltip("Durée en secondes d'une action longue (colonne « fin » du .txt). 0 pour une action brève.")]
    public float duration;

    public float EndTime => time + duration;
    public bool IsHold => action.IsHold();
}

public static class BeatActions
{
    public static readonly BeatAction[] All =
        { BeatAction.Shoot, BeatAction.Dash, BeatAction.Finisher, BeatAction.Scream, BeatAction.Chainsaw };

    /// <summary>Vrai pour les actions longues, à maintenir pendant tout le son.</summary>
    public static bool IsHold(this BeatAction action)
    {
        return action == BeatAction.Scream || action == BeatAction.Chainsaw;
    }

    /// <summary>Nom affiché à l'écran.</summary>
    public static string Label(this BeatAction action)
    {
        switch (action)
        {
            case BeatAction.Shoot: return "Tir";
            case BeatAction.Dash: return "Dash";
            case BeatAction.Finisher: return "Finisher";
            case BeatAction.Scream: return "Scream";
            default: return "Tronçonneuse";
        }
    }

    /// <summary>Commande du joueur qui déclenche cette action.</summary>
    public static GameAction Input(this BeatAction action)
    {
        switch (action)
        {
            case BeatAction.Shoot: return GameAction.Shoot;
            case BeatAction.Dash: return GameAction.Dash;
            case BeatAction.Finisher: return GameAction.Finisher;
            default: return GameAction.Hold;
        }
    }
}
