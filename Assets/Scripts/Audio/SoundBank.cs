using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Tous les sons du jeu. Ajouter les nouveaux à la fin : l'ordre sert à la sauvegarde de la banque.</summary>
public enum SoundId
{
    // Tir
    ShootOff,           // hors rythme : sec et sourd
    ShootGood,
    ShootPerfect,
    KillGood,           // ajouté par-dessus le tir quand un fruit meurt en rythme
    KillPerfect,

    // Dash
    DashOff,
    DashGood,
    DashPerfect,
    DashReady,          // le dash est de nouveau disponible

    // Finisher éclair
    FinisherStart,
    FinisherGood,       // impact à l'arrivée
    FinisherPerfect,

    // Sauts et terrain
    Jump,
    AirJumpGood,
    AirJumpPerfect,
    Land,
    JumpPad,
    SpeedFloor,
    WallDashOff,
    WallDashGood,
    WallDashPerfect,
    WallBoost,

    // Couteau
    KnifeThrow,
    KnifeHit,
    KnifeStick,         // planté dans le décor
    KnifeExplodeGood,
    KnifeExplodePerfect,

    // Fruits explosifs
    Explosion,
    ChainExplosion,     // joué de plus en plus aigu pendant une réaction en chaîne
    Bounce,             // deux fruits qui se cognent

    // Actions longues
    ScreamStart,
    ScreamLoop,
    ScreamEnd,
    ChainsawStart,
    ChainsawLoop,
    ChainsawEnd,
    HoldPerfect,        // action longue réussie

    // Rythme et partie
    BeatMiss,
    Refused,            // action impossible (cooldown, pas de cible, hors rythme)
    ComboUp,            // palier de combo
    MultiplierUp,       // le multiplicateur de vitesse change de palier
    CountTick,
    CountGo,
    Hurt,
    Death,
    Victory,
    Defeat,
    ScoreTick,          // défilement des chiffres de l'écran de fin

    // Interface
    UiHover,
    UiClick,
    UiBack,
    UiOpen,
    UiError,

    // Créateur de maps
    CreatorPlace,
    CreatorDelete,
    CreatorMove,        // cran de la grille
    CreatorUndo,
    CreatorSurprise
}

/// <summary>Un son de la banque : un ou plusieurs clips (choisis au hasard) et son dosage.</summary>
[Serializable]
public class SoundEntry
{
    // Affiché par l'inspecteur comme titre de la case, à la place de « Element 12 ».
    [HideInInspector] public string name;
    public SoundId id;
    [Tooltip("Glisser ici n'importe quel son pour remplacer celui du jeu. Plusieurs clips = un au hasard.")]
    public AudioClip[] clips = Array.Empty<AudioClip>();
    [Range(0f, 1.5f)] public float volume = 1f;
    [Tooltip("Variation de hauteur au hasard, pour que le son ne lasse pas.")]
    [Range(0f, 0.3f)] public float pitchJitter = 0.03f;
}

/// <summary>
/// Tous les sons du jeu au même endroit (Assets/Resources/Sons.asset). Pour en changer un :
/// glisser un autre clip dans sa case, rien d'autre à faire.
/// </summary>
[CreateAssetMenu(menuName = "Pulp Riff/Banque de sons")]
public class SoundBank : ScriptableObject
{
    public List<SoundEntry> sounds = new List<SoundEntry>();

    Dictionary<SoundId, SoundEntry> index;

    /// <summary>Le son demandé, ou null s'il n'est pas dans la banque.</summary>
    public SoundEntry Find(SoundId id)
    {
        if (index == null)
        {
            index = new Dictionary<SoundId, SoundEntry>();
            foreach (SoundEntry entry in sounds)
                index[entry.id] = entry;
        }

        return index.TryGetValue(id, out SoundEntry found) ? found : null;
    }

    /// <summary>À appeler après avoir ajouté ou retiré des sons par code.</summary>
    public void Refresh()
    {
        index = null;
    }

    void OnValidate()
    {
        Refresh();
    }
}
