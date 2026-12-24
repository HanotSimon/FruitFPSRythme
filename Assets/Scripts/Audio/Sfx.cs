using UnityEngine;

/// <summary>
/// Joue les sons du jeu : Sfx.Play(SoundId.DashPerfect). Les clips viennent de la <see cref="SoundBank"/>,
/// le volume suit les options du joueur. Un son sans clip reste simplement muet.
/// </summary>
public static class Sfx
{
    static SfxPlayer player;
    static bool quitting;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        player = null;
        quitting = false;
        Application.quitting -= OnQuit;
        Application.quitting += OnQuit;
    }

    static void OnQuit()
    {
        quitting = true;
    }

    // Tout est chargé dès le lancement : le premier tir ne doit pas saccader.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void WarmUp()
    {
        if (Player != null)
            player.LoadClips();
    }

    static SfxPlayer Player
    {
        get
        {
            // En quittant, des objets jouent encore leur son de fin : recréer le lecteur le laisserait traîner.
            if (player == null && !quitting && Application.isPlaying)
                player = SfxPlayer.Create();
            return player;
        }
    }

    /// <summary>Son sans position (actions du joueur, interface).</summary>
    public static void Play(SoundId id, float volume = 1f, float pitch = 1f)
    {
        if (Player != null)
            player.Play(id, volume, pitch);
    }

    /// <summary>Son placé dans le monde (explosion, fruit...).</summary>
    public static void PlayAt(SoundId id, Vector3 position, float volume = 1f, float pitch = 1f)
    {
        if (Player != null)
            player.PlayAt(id, position, volume, pitch);
    }

    /// <summary>
    /// Son en boucle. L'arrêter avec <see cref="StopLoop"/>. Renvoie null si le son n'a pas de clip.
    /// </summary>
    public static AudioSource PlayLoop(SoundId id, float volume = 1f)
    {
        return Player != null ? player.PlayLoop(id, volume) : null;
    }

    /// <summary>Arrête une boucle en douceur. Sans effet si elle est déjà arrêtée.</summary>
    public static void StopLoop(AudioSource source, float fadeSeconds = 0.12f)
    {
        if (player != null && source != null)
            player.StopLoop(source, fadeSeconds);
    }
}
