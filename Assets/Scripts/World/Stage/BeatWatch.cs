using UnityEngine;

/// <summary>Repère les beats de la musique pour le matériel de scène, sans s'abonner à quoi que ce soit.</summary>
public struct BeatWatch
{
    float last;

    /// <summary>Lumière du beat : 1 pile dessus, puis redescend à 0. Vaut 0 sans musique (menus, créateur).</summary>
    // Dans le menu il n'y a pas de RhythmManager : c'est la musique du menu qui donne le beat (voir MenuAudio).
    public static float Pulse => RhythmManager.Instance != null ? RhythmManager.Instance.BeatPulse : Shader.GetGlobalFloat(BeatPulseId);
    static readonly int BeatPulseId = Shader.PropertyToID("_BeatPulse");

    /// <summary>Vrai une seule fois par beat. À appeler à chaque image.</summary>
    public bool Tick()
    {
        float pulse = Pulse;
        bool beat = pulse > last + 0.05f;
        last = pulse;
        return beat;
    }
}
