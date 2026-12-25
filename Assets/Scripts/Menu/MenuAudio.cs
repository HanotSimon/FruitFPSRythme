using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Le son des menus : la boucle du menu, et l'extrait de la musique choisie qui prend sa place en fondu.
/// Donne aussi le beat (<see cref="Pulse"/>) et l'énergie du son, pour faire vivre le décor et le logo.
/// </summary>
public class MenuAudio : MonoBehaviour
{
    const float MenuVolume = 0.8f;
    const float PreviewVolume = 0.7f;       // un extrait accompagne la lecture, il ne la couvre pas
    const float PreviewLength = 24f;
    const float FadeTime = 0.45f;
    const float PulseTime = 0.34f;

    public static MenuAudio Instance { get; private set; }

    /// <summary>La musique dont on entend l'extrait (ou qui se charge pour ça), sinon null.</summary>
    public SongInfo Previewing { get; private set; }

    /// <summary>1 pile sur le beat, puis redescend à 0.</summary>
    public float Pulse { get; private set; }

    /// <summary>Force du son en ce moment, de 0 à 1.</summary>
    public float Energy { get; private set; }

    public event Action Beat;

    AudioSource menu, preview;
    float menuFade, previewFade;

    /// <summary>Coupe la musique du menu (pendant la mesure du décalage, elle fausserait tout).</summary>
    public bool Muted;
    float bpm = 100f;
    int lastBeat;

    SongInfo playing;               // l'extrait réellement en lecture
    float startAt, stopAt;
    Action<string> onError;

    readonly float[] samples = new float[256];
    static readonly int BeatPulseId = Shader.PropertyToID("_BeatPulse");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
    }

    public static MenuAudio Create(AudioClip music, float bpm)
    {
        MenuAudio audio = new GameObject("Son du menu").AddComponent<MenuAudio>();
        audio.bpm = Mathf.Max(30f, bpm);
        audio.menu.clip = music;
        if (music != null)
            audio.menu.Play();
        return audio;
    }

    void Awake()
    {
        Instance = this;
        menu = NewSource();
        menu.loop = true;
        preview = NewSource();
        StartCoroutine(PreviewLoop());
    }

    AudioSource NewSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
        return source;
    }

    void OnDestroy()
    {
        Shader.SetGlobalFloat(BeatPulseId, 0f);
        if (Instance == this)
            Instance = null;
    }

    // ---------- Extraits ----------

    /// <summary>Fait entendre un extrait. Une seule musique à la fois : le précédent s'efface en fondu.</summary>
    /// <param name="delay">Secondes d'attente : en parcourant la liste, on ne charge pas tout ce qu'on survole.</param>
    public void Preview(SongInfo song, float delay = 0f, Action<string> error = null)
    {
        if (song == null || !song.IsPlayable)
        {
            StopPreview();
            return;
        }

        if (Previewing == song)
            return;

        Previewing = song;
        onError = error;
        startAt = Time.unscaledTime + delay;
    }

    public void StopPreview()
    {
        Previewing = null;
    }

    // Une seule boucle, un seul chargement à la fois : changer d'avis très vite ne mélange jamais deux musiques.
    IEnumerator PreviewLoop()
    {
        while (true)
        {
            if (playing != null && (Previewing != playing || Time.unscaledTime >= stopAt || !preview.isPlaying))
            {
                if (Previewing == playing)
                    Previewing = null;

                while (previewFade > 0f && preview.isPlaying)
                {
                    previewFade -= Time.unscaledDeltaTime / FadeTime;
                    yield return null;
                }

                previewFade = 0f;
                preview.Stop();
                playing = null;
            }

            if (playing == null && Previewing != null && Time.unscaledTime >= startAt)
            {
                SongInfo target = Previewing;
                AudioClip clip = null;
                string problem = null;
                yield return MusicLibrary.LoadClip(target, c => clip = c, e => problem = e);

                if (Previewing == target)
                {
                    if (clip != null)
                    {
                        StartPreview(target, clip);
                    }
                    else
                    {
                        Previewing = null;
                        onError?.Invoke(problem);
                    }
                }
            }

            yield return null;
        }
    }

    void StartPreview(SongInfo song, AudioClip clip)
    {
        // On commence quand ça bouge : au quart des beats, avec une petite avance.
        float start = song.beats.Count > 0 ? song.beats[song.beats.Count / 4].time - 1f : clip.length * 0.25f;

        playing = song;
        lastBeat = 0;
        previewFade = 0f;
        preview.clip = clip;
        preview.volume = 0f;
        preview.Play();
        preview.time = Mathf.Clamp(start, 0f, Mathf.Max(0f, clip.length - PreviewLength));
        stopAt = Time.unscaledTime + PreviewLength;
    }

    // ---------- Chaque image ----------

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        bool previewing = playing != null && Previewing == playing;

        menuFade = Mathf.MoveTowards(menuFade, previewing || Muted ? 0f : 1f, dt / (previewing ? FadeTime : 0.9f));
        if (previewing)
            previewFade = Mathf.MoveTowards(previewFade, 1f, dt / FadeTime);

        // Pendant un changement de scène, c'est le rideau qui éteint le son.
        if (!SceneChanger.Busy)
        {
            float volume = GameSettings.Current.musicVolume;
            menu.volume = volume * MenuVolume * Smooth(menuFade);
            preview.volume = volume * PreviewVolume * Smooth(previewFade);
        }

        FollowBeat(dt);
        FollowEnergy(dt);
    }

    static float Smooth(float t)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
    }

    void FollowBeat(float dt)
    {
        Pulse = Mathf.MoveTowards(Pulse, 0f, dt / PulseTime);

        int beat = lastBeat;
        if (playing != null)
        {
            // Les vrais beats de la musique écoutée : le décor montre déjà ce qu'on va jouer.
            float time = preview.time;
            while (beat < playing.beats.Count && playing.beats[beat].time <= time)
                beat++;
        }
        else if (menu.clip != null && menu.isPlaying)
        {
            beat = Mathf.FloorToInt(menu.time * bpm / 60f);
        }

        if (beat != lastBeat)
        {
            lastBeat = beat;
            Pulse = 1f;
            Beat?.Invoke();
        }

        Shader.SetGlobalFloat(BeatPulseId, Pulse);
    }

    void FollowEnergy(float dt)
    {
        AudioSource source = playing != null ? preview : menu;
        float target = 0f;

        if (source.isPlaying && source.volume > 0.01f)
        {
            source.GetOutputData(samples, 0);
            float sum = 0f;
            foreach (float s in samples)
                sum += s * s;
            target = Mathf.Clamp01(Mathf.Sqrt(sum / samples.Length) / source.volume * 3f);
        }

        Energy = Mathf.Lerp(Energy, target, 1f - Mathf.Exp(-(target > Energy ? 20f : 5f) * dt));
    }
}
