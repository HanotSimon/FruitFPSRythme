using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

/// <summary>
/// Le lecteur caché derrière <see cref="Sfx"/> : un objet qui survit aux changements de scène,
/// avec des sources audio recyclées. Quand toutes sont prises, la plus ancienne laisse sa place.
/// </summary>
public class SfxPlayer : MonoBehaviour
{
    const int FlatVoices = 24;              // actions du joueur, interface
    const int WorldVoices = 14;             // sons placés dans le monde
    const int MaxSameSound = 5;             // au-delà, le même son en boucle ne fait plus que de la bouillie

    const float RepeatDelay = 0.03f;        // deux fois le même son dans ce délai : on n'en joue qu'un
    const float FullVolumeDistance = 6f;
    const float SilentDistance = 80f;
    const float LoopFadeIn = 0.3f;          // la boucle prend le relais de son attaque (ScreamStart, ChainsawStart)

    // Une source audio et ce qu'elle joue.
    class Voice
    {
        public AudioSource source;
        public SoundEntry entry;            // null = libre
        public SoundId id;
        public bool isLoop;
        public bool ignoresPause;
        public float volume;                // volume demandé par le jeu
        public float fade, fadeSpeed;       // fondu (0 à 1) et sa vitesse
        public float endsAt;
        public long order;
    }

    // Dernier lancement de chaque son.
    struct Recent
    {
        public float time;
        public Voice voice;
        public AudioClip clip;
    }

    readonly List<Voice> flat = new List<Voice>();
    readonly List<Voice> world = new List<Voice>();
    readonly Recent[] recents = new Recent[Enum.GetValues(typeof(SoundId)).Length];
    readonly Dictionary<AudioClip, int> starts = new Dictionary<AudioClip, int>();

    long nextOrder;
    float gameClock;                        // s'arrête quand le son du jeu est en pause

    public static SfxPlayer Create()
    {
        GameObject holder = new GameObject("Sons");
        DontDestroyOnLoad(holder);
        return holder.AddComponent<SfxPlayer>();
    }

    void Awake()
    {
        for (int i = 0; i < recents.Length; i++)
            recents[i].time = -1f;

        for (int i = 0; i < FlatVoices; i++)
            flat.Add(NewVoice(gameObject));

        AnimationCurve distance = DistanceCurve();
        for (int i = 0; i < WorldVoices; i++)
        {
            GameObject point = new GameObject("Son 3D " + (i + 1));
            point.transform.SetParent(transform, false);

            Voice voice = NewVoice(point);
            voice.source.priority = 160;
            voice.source.spatialBlend = 1f;
            voice.source.dopplerLevel = 0f;     // on file à toute allure : le Doppler fausserait les notes
            voice.source.spread = 60f;          // jamais complètement dans une seule oreille
            voice.source.rolloffMode = AudioRolloffMode.Custom;
            voice.source.maxDistance = SilentDistance;
            voice.source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, distance);
            world.Add(voice);
        }

        GameSettings.Changed += ApplyVolumes;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    void OnDestroy()
    {
        GameSettings.Changed -= ApplyVolumes;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }

    static Voice NewVoice(GameObject holder)
    {
        AudioSource source = holder.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.priority = 140;                  // la musique (128) passe avant tout le reste
        return new Voice { source = source };
    }

    // Plein volume jusqu'à 6 m, puis une descente douce : une explosion à 40 m s'entend encore bien.
    static AnimationCurve DistanceCurve()
    {
        const float near = FullVolumeDistance / SilentDistance;
        return new AnimationCurve(
            new Keyframe(0f, 1f, 0f, 0f),
            new Keyframe(near, 1f, 0f, -1.5f / (1f - near)),
            new Keyframe(1f, 0f, -0.5f / (1f - near), 0f));
    }

    // ---------- Lecture ----------

    public void Play(SoundId id, float volume, float pitch)
    {
        PlayOnce(flat, id, volume, pitch);
    }

    public void PlayAt(SoundId id, Vector3 position, float volume, float pitch)
    {
        Voice voice = PlayOnce(world, id, volume, pitch);
        if (voice != null)
            voice.source.transform.position = position;
    }

    Voice PlayOnce(List<Voice> voices, SoundId id, float volume, float pitch)
    {
        // Lancé pendant la pause, un son du jeu attendrait la reprise pour éclater hors de propos.
        if (volume <= 0f || (AudioListener.pause && !IgnoresPause(id)))
            return null;

        float now = Time.unscaledTime;
        Recent recent = recents[(int)id];
        if (recent.time >= 0f && now - recent.time < RepeatDelay)
        {
            // Même son, même instant : un seul suffit, au volume du plus fort.
            Voice same = recent.voice;
            if (same != null && same.entry != null && same.id == id && same.volume < volume)
            {
                same.volume = volume;
                ApplyVolume(same);
            }
            return null;
        }

        SoundEntry entry = FindEntry(id);
        AudioClip clip = PickClip(entry, recent.clip);
        if (clip == null)
            return null;

        Voice voice = TakeVoice(voices, id);
        if (voice == null)
            return null;

        float finalPitch = Mathf.Clamp(pitch * (1f + Random.Range(-entry.pitchJitter, entry.pitchJitter)), 0.1f, 3f);
        int start = StartOf(clip);

        Begin(voice, id, entry, clip, volume, finalPitch, start);
        voice.fade = 1f;
        voice.fadeSpeed = 0f;
        voice.endsAt = Clock(voice) + (clip.length - (float)start / clip.frequency) / finalPitch + 0.1f;
        ApplyVolume(voice);
        voice.source.Play();

        recents[(int)id] = new Recent { time = now, voice = voice, clip = clip };
        return voice;
    }

    public AudioSource PlayLoop(SoundId id, float volume)
    {
        SoundEntry entry = FindEntry(id);
        AudioClip clip = PickClip(entry, null);
        Voice voice = clip != null ? TakeVoice(flat, id) : null;
        if (voice == null)
            return null;

        Begin(voice, id, entry, clip, volume, 1f, 0);
        voice.isLoop = true;
        voice.source.loop = true;
        voice.fade = 0f;
        voice.fadeSpeed = 1f / LoopFadeIn;
        ApplyVolume(voice);
        voice.source.Play();
        return voice.source;
    }

    public void StopLoop(AudioSource source, float fadeSeconds)
    {
        foreach (Voice voice in flat)
        {
            // La source a pu être reprise par un autre son depuis : seules les boucles sont concernées.
            if (voice.source == source && voice.isLoop)
                FadeOut(voice, fadeSeconds);
        }
    }

    void Begin(Voice voice, SoundId id, SoundEntry entry, AudioClip clip, float volume, float pitch, int start)
    {
        voice.entry = entry;
        voice.id = id;
        voice.volume = volume;
        voice.ignoresPause = IgnoresPause(id);
        voice.order = nextOrder++;

        AudioSource source = voice.source;
        source.ignoreListenerPause = voice.ignoresPause;
        source.clip = clip;
        source.loop = false;
        source.pitch = pitch;
        source.timeSamples = start;
    }

    // Une source libre, sinon la plus ancienne. Les boucles ne se font jamais voler leur place.
    Voice TakeVoice(List<Voice> voices, SoundId id)
    {
        Voice free = null, oldest = null, oldestSame = null;
        int same = 0;

        foreach (Voice voice in voices)
        {
            if (voice.entry == null)
            {
                free = voice;
                continue;
            }

            if (voice.isLoop)
                continue;

            if (oldest == null || voice.order < oldest.order)
                oldest = voice;

            if (voice.id == id)
            {
                same++;
                if (oldestSame == null || voice.order < oldestSame.order)
                    oldestSame = voice;
            }
        }

        Voice taken = same >= MaxSameSound ? oldestSame : free ?? oldest;
        if (taken != null)
            Release(taken);
        return taken;
    }

    static void Release(Voice voice)
    {
        voice.source.Stop();
        voice.source.clip = null;
        voice.entry = null;
        voice.isLoop = false;
    }

    static void FadeOut(Voice voice, float seconds)
    {
        voice.fadeSpeed = -1f / Mathf.Max(0.01f, seconds);
    }

    // ---------- Au fil du temps ----------

    float Clock(Voice voice)
    {
        return voice.ignoresPause ? Time.unscaledTime : gameClock;
    }

    void Update()
    {
        if (!AudioListener.pause)
            gameClock += Time.unscaledDeltaTime;

        UpdateVoices(flat);
        UpdateVoices(world);
    }

    void UpdateVoices(List<Voice> voices)
    {
        foreach (Voice voice in voices)
        {
            if (voice.entry == null)
                continue;

            if (voice.fadeSpeed != 0f)
            {
                voice.fade = Mathf.Clamp01(voice.fade + voice.fadeSpeed * Time.unscaledDeltaTime);
                ApplyVolume(voice);

                if (voice.fade <= 0f && voice.fadeSpeed < 0f)
                {
                    Release(voice);
                    continue;
                }

                if (voice.fade >= 1f)
                    voice.fadeSpeed = 0f;
            }

            // On compte le temps nous-mêmes : pendant une pause, Unity ne dit pas si une source a fini ou attend.
            if (!voice.isLoop && Clock(voice) >= voice.endsAt)
                Release(voice);
        }
    }

    void ApplyVolumes()
    {
        foreach (Voice voice in flat)
            ApplyVolume(voice);
        foreach (Voice voice in world)
            ApplyVolume(voice);
    }

    static void ApplyVolume(Voice voice)
    {
        if (voice.entry != null)
            voice.source.volume = Mathf.Clamp01(voice.entry.volume * voice.volume * GameSettings.Current.sfxVolume) * voice.fade;
    }

    // La partie est finie : ses explosions ne doivent pas résonner dans le menu. Les clics de l'interface, si.
    void OnSceneUnloaded(Scene scene)
    {
        StopGameSounds(flat);
        StopGameSounds(world);
    }

    static void StopGameSounds(List<Voice> voices)
    {
        foreach (Voice voice in voices)
        {
            if (voice.entry == null || IsInterface(voice.id))
                continue;

            // Figé par la pause, il ressortirait un instant à la reprise : on l'arrête net.
            if (AudioListener.pause && !voice.ignoresPause)
                Release(voice);
            else
                FadeOut(voice, 0.2f);
        }
    }

    // ---------- Choix des clips ----------

    static bool IsInterface(SoundId id)
    {
        return id >= SoundId.UiHover && id <= SoundId.UiError;
    }

    // Ce qu'on doit entendre même quand le jeu est figé : interface, créateur, compte à rebours, écran de fin.
    static bool IgnoresPause(SoundId id)
    {
        switch (id)
        {
            case SoundId.CountTick:
            case SoundId.CountGo:
            case SoundId.ScoreTick:
            case SoundId.Victory:
            case SoundId.Defeat:
            case SoundId.Death:
            case SoundId.CreatorPlace:
            case SoundId.CreatorDelete:
            case SoundId.CreatorMove:
            case SoundId.CreatorUndo:
            case SoundId.CreatorSurprise:
                return true;
            default:
                return IsInterface(id);
        }
    }

    static SoundEntry FindEntry(SoundId id)
    {
        GameAssets assets = GameAssets.Instance;
        return assets != null && assets.sounds != null ? assets.sounds.Find(id) : null;
    }

    // Un clip au hasard, mais pas deux fois de suite le même.
    static AudioClip PickClip(SoundEntry entry, AudioClip last)
    {
        if (entry == null || entry.clips == null || entry.clips.Length == 0)
            return null;

        int count = entry.clips.Length;
        int first = Random.Range(0, count);
        AudioClip fallback = null;
        for (int i = 0; i < count; i++)
        {
            AudioClip clip = entry.clips[(first + i) % count];
            if (clip == null)
                continue;
            if (clip != last)
                return clip;
            fallback = clip;
        }

        return fallback;
    }

    /// <summary>Charge d'avance tous les clips, et repère le silence au début de chacun.</summary>
    public void LoadClips()
    {
        GameAssets assets = GameAssets.Instance;
        if (assets == null || assets.sounds == null)
            return;

        foreach (SoundEntry entry in assets.sounds.sounds)
        {
            if (entry.clips == null)
                continue;

            foreach (AudioClip clip in entry.clips)
            {
                if (clip == null)
                    continue;
                if (clip.loadState == AudioDataLoadState.Unloaded)
                    clip.LoadAudioData();
                StartOf(clip);
            }
        }
    }

    // Où le son commence vraiment. Beaucoup d'enregistrements débutent par un silence (0,14 s pour failsound) :
    // joués tels quels, ils sembleraient en retard sur l'action.
    int StartOf(AudioClip clip)
    {
        const float heard = 0.05f;
        const float searchSeconds = 0.5f;

        if (starts.TryGetValue(clip, out int start))
            return start;

        // Lisible seulement pour les clips décompressés et déjà chargés.
        if (clip.loadType != AudioClipLoadType.DecompressOnLoad || clip.loadState != AudioDataLoadState.Loaded)
            return 0;

        int channels = clip.channels;
        int count = Mathf.Min(clip.samples, (int)(searchSeconds * clip.frequency));
        float[] data = new float[count * channels];
        start = 0;

        if (clip.GetData(data, 0))
        {
            int loud = 0;
            while (loud < data.Length && Mathf.Abs(data[loud]) < heard)
                loud++;

            // On recule jusqu'au dernier passage par zéro : démarrer au milieu d'une onde ferait un « clic ».
            if (loud < data.Length)
            {
                start = loud / channels;
                while (start > 0 && data[start * channels] * data[(start - 1) * channels] > 0f)
                    start--;
            }
        }

        starts[clip] = start;
        return start;
    }
}
