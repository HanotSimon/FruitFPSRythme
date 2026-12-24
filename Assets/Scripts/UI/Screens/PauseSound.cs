using UnityEngine;

/// <summary>
/// Joue un son du jeu même quand tout est en pause (essai du volume, tonnerre de l'écran de fin).
/// <see cref="Sfx"/> les garderait muets : pendant une pause, il ne laisse passer que l'interface.
/// </summary>
public static class PauseSound
{
    public static void Play(SoundId id, float volume = 1f, float pitch = 1f)
    {
        SoundBank bank = GameAssets.Instance != null ? GameAssets.Instance.sounds : null;
        SoundEntry entry = bank != null ? bank.Find(id) : null;
        if (entry == null || entry.clips.Length == 0)
            return;

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];
        if (clip == null)
            return;

        AudioSource source = new GameObject("Son " + id).AddComponent<AudioSource>();
        source.ignoreListenerPause = true;
        source.spatialBlend = 0f;
        source.clip = clip;
        source.pitch = pitch;
        source.volume = Mathf.Clamp01(entry.volume * volume * GameSettings.Current.sfxVolume);
        source.Play();
        source.gameObject.AddComponent<PauseSoundLife>().seconds = clip.length / Mathf.Max(0.1f, pitch) + 0.2f;
    }

    // Destroy(objet, délai) attendrait la fin de la pause : on compte en temps réel.
    class PauseSoundLife : MonoBehaviour
    {
        public float seconds;

        void Update()
        {
            seconds -= Time.unscaledDeltaTime;
            if (seconds <= 0f)
                Destroy(gameObject);
        }
    }
}
