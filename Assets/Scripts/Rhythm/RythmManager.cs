using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Le chef d'orchestre : lance la musique, sait où elle en est, et juge les actions du joueur.
///
/// Règles :
///  - une action est comparée au beat le plus proche qui attend CETTE action, dans la fenêtre « good »
///  - chaque beat est jugé une seule fois : Perfect + Good + Miss = nombre de beats
///  - une action longue (flammes, tronçonneuse) est jugée à la fin du son, selon le temps tenu
///  - le saut en l'air, le couteau et le wall dash regardent seulement si on est en rythme (<see cref="CheckTiming"/>)
/// </summary>
public class RhythmManager : MonoBehaviour
{
    public static RhythmManager Instance;

    public BeatmapData beatmap;

    private AudioSource audioSource;

    [Tooltip("Secondes entre le chargement et le début de la musique (compte à rebours).")]
    public double timeBeforeStart = 3.0;

    [Header("Actions longues")]
    [Tooltip("Part du son à tenir pour un Perfect.")]
    [Range(0f, 1f)] [SerializeField] private float holdPerfectShare = 0.8f;
    [Tooltip("Part du son à tenir pour un Good.")]
    [Range(0f, 1f)] [SerializeField] private float holdGoodShare = 0.4f;

    [Header("Pulsation du décor")]
    [Tooltip("Vitesse à laquelle le décor se calme après un beat.")]
    [SerializeField] private float pulseFade = 3.5f;

    private double songStartDSPTime;

    /// <summary>La musique vient d'atteindre un beat (que le joueur ait réagi ou non).</summary>
    public Action<BeatEvent> OnBeatReached;

    /// <summary>Un beat vient d'être jugé, une fois pour toutes.</summary>
    public event Action<BeatEvent, BeatResult> BeatJudged;

    /// <summary>Le joueur a tenté une action qui ne correspond à aucun beat (vrai = il était en avance, faux = en retard).</summary>
    public event Action<BeatAction, bool> MissedTiming;

    // Index du premier beat pas encore jugé.
    public int nextBeatIndex;

    // Index du prochain beat à annoncer via OnBeatReached.
    private int nextReachedIndex;

    private bool[] judged = Array.Empty<bool>();
    private bool[] hit = Array.Empty<bool>();
    private float[] held = Array.Empty<float>();
    private bool judging;

    private double clock;
    private double lastDspTime;

    static readonly int BeatPulseId = Shader.PropertyToID("_BeatPulse");

    // ---------- État lisible par le reste du jeu ----------

    public IReadOnlyList<BeatEvent> Beats => beatmap != null && beatmap.beatEvents != null ? beatmap.beatEvents : NoBeats;
    static readonly List<BeatEvent> NoBeats = new List<BeatEvent>();

    public int PerfectCount { get; private set; }
    public int GoodCount { get; private set; }
    public int MissCount { get; private set; }

    /// <summary>Beats réussis d'affilée.</summary>
    public int Combo { get; private set; }
    public int BestCombo { get; private set; }

    /// <summary>1 sur le beat, puis retombe à 0 : fait pulser le décor (aussi envoyé aux shaders sous le nom _BeatPulse).</summary>
    public float BeatPulse { get; private set; }

    public bool IsJudged(int index)
    {
        return index < 0 || index >= judged.Length || judged[index];
    }

    /// <summary>Secondes déjà tenues sur une action longue.</summary>
    public float HeldTime(int index)
    {
        return index >= 0 && index < held.Length ? held[index] : 0f;
    }

    /// <summary>Instant de la fin du dernier beat, en secondes de musique.</summary>
    public float LastBeatTime
    {
        get
        {
            float last = 0f;
            foreach (BeatEvent beat in Beats)
                last = Mathf.Max(last, beat.EndTime);
            return last;
        }
    }

    // ---------- Chargement ----------

    private void Awake()
    {
        Instance = this;
        audioSource = GetComponent<AudioSource>();
        Shader.SetGlobalFloat(BeatPulseId, 0f);
    }

    private void OnEnable()
    {
        GameSettings.Changed += ApplyVolume;
    }

    private void OnDisable()
    {
        GameSettings.Changed -= ApplyVolume;
    }

    private void OnDestroy()
    {
        Shader.SetGlobalFloat(BeatPulseId, 0f);
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Lance une beatmap : le compte à rebours commence tout de suite.</summary>
    public void Load(BeatmapData newBeatmap)
    {
        beatmap = newBeatmap;
        LoadLabelsIntoBeatmap();

        int count = Beats.Count;
        judged = new bool[count];
        hit = new bool[count];
        held = new float[count];
        nextBeatIndex = 0;
        nextReachedIndex = 0;
        PerfectCount = GoodCount = MissCount = Combo = BestCombo = 0;
        BeatPulse = 0f;

        audioSource.spatialBlend = 0f;
        audioSource.clip = beatmap.musicClip;
        audioSource.time = Mathf.Clamp(beatmap.musicOffset, 0f, Mathf.Max(0f, beatmap.musicClip.length - 0.1f));
        ApplyVolume();

        songStartDSPTime = AudioSettings.dspTime + timeBeforeStart;
        audioSource.PlayScheduled(songStartDSPTime);

        clock = lastDspTime = AudioSettings.dspTime;
        judging = true;
        enabled = true;

        if (BeatmapRenderer.Instance != null)
            BeatmapRenderer.Instance.UpdateWindowIndicators();
    }

    void ApplyVolume()
    {
        if (audioSource != null && fadeRoutine == null)
            audioSource.volume = GameSettings.Current.musicVolume;
    }

    void LoadLabelsIntoBeatmap()
    {
        // Les musiques des dossiers externes arrivent avec leurs beats déjà lus.
        if (beatmap.labels != null)
            beatmap.beatEvents = BeatmapImporter.ImportLabels(beatmap.labels.text);

        if (beatmap.beatEvents == null)
            beatmap.beatEvents = new List<BeatEvent>();

        if (Mathf.Abs(beatmap.beatOffset) > 0.0001f)
        {
            // Copie décalée : les beats d'origine ne bougent pas.
            List<BeatEvent> shifted = new List<BeatEvent>(beatmap.beatEvents.Count);
            foreach (BeatEvent beat in beatmap.beatEvents)
                shifted.Add(new BeatEvent { time = beat.time + beatmap.beatOffset, action = beat.action, duration = beat.duration });
            beatmap.beatEvents = shifted;
        }
    }

    // ---------- Horloge ----------

    /// <summary>Part d'un son long à tenir pour un Perfect et pour un Good.</summary>
    public float HoldPerfectShare => holdPerfectShare;
    public float HoldGoodShare => holdGoodShare;

    /// <summary>Position dans la musique, en secondes (négative pendant le compte à rebours).</summary>
    public double GetSongTime()
    {
        if (beatmap == null)
            return 0.0;

        return clock - songStartDSPTime + beatmap.musicOffset - GameSettings.Current.audioLatencyMs * 0.001;
    }

    // L'horloge audio avance par paliers d'environ 20 ms. Entre deux paliers on suit l'horloge du jeu,
    // sinon les cercles avanceraient par à-coups et le jugement perdrait en précision.
    void UpdateClock()
    {
        if (AudioListener.pause)
            return;

        double dsp = AudioSettings.dspTime;
        clock += Time.unscaledDeltaTime;

        double error = dsp - clock;
        if (Math.Abs(error) > 0.08)
            clock = dsp;
        else if (dsp != lastDspTime)
            clock += error * 0.12;

        lastDspTime = dsp;
    }

    /// <summary>True quand la musique a été jouée jusqu'au bout.</summary>
    public bool SongFinished
    {
        get
        {
            if (beatmap == null || beatmap.musicClip == null)
                return false;

            return GetSongTime() >= beatmap.musicClip.length;
        }
    }

    // ---------- Boucle ----------

    private void Update()
    {
        if (beatmap == null)
            return;

        UpdateClock();

        BeatPulse = Mathf.MoveTowards(BeatPulse, 0f, pulseFade * Time.unscaledDeltaTime);

        if (judging)
        {
            AnnounceBeats();
            ExpireBeats();
        }

        Shader.SetGlobalFloat(BeatPulseId, BeatPulse);
    }

    // Annonce des beats atteints (indépendant du hit du joueur).
    void AnnounceBeats()
    {
        double time = GetSongTime();
        while (nextReachedIndex < Beats.Count && time >= Beats[nextReachedIndex].time)
        {
            BeatPulse = 1f;
            OnBeatReached?.Invoke(Beats[nextReachedIndex]);
            nextReachedIndex++;
        }
    }

    // Un beat dont la fenêtre est dépassée sans réaction est un raté.
    void ExpireBeats()
    {
        double time = GetSongTime();

        for (int i = nextBeatIndex; i < Beats.Count; i++)
        {
            BeatEvent beat = Beats[i];

            // Les beats sont triés : au-delà, plus aucun ne peut avoir expiré.
            if (beat.time > time)
                break;

            if (judged[i])
                continue;

            if (beat.IsHold)
            {
                if (time > beat.EndTime)
                    JudgeHold(i);
            }
            else if (time > beat.time + beatmap.goodWindow)
            {
                Judge(i, BeatResult.Miss);
            }
        }

        while (nextBeatIndex < judged.Length && judged[nextBeatIndex])
            nextBeatIndex++;
    }

    // ---------- Jugement ----------

    /// <summary>Le joueur fait une action brève : la compare au beat le plus proche qui l'attend.</summary>
    public BeatResult TryHit(BeatAction action)
    {
        if (!judging || beatmap == null)
            return BeatResult.Miss;

        double time = GetSongTime();
        int best = -1;
        float bestGap = float.MaxValue;

        for (int i = nextBeatIndex; i < Beats.Count; i++)
        {
            if (Beats[i].time > time + beatmap.goodWindow)
                break;

            if (judged[i] || Beats[i].action != action)
                continue;

            float gap = Mathf.Abs((float)(Beats[i].time - time));
            if (gap <= beatmap.goodWindow && gap < bestGap)
            {
                best = i;
                bestGap = gap;
            }
        }

        if (best < 0)
        {
            ReportBadTiming(action, time);
            return BeatResult.Miss;
        }

        BeatResult result = bestGap <= beatmap.perfectWindow ? BeatResult.Perfect : BeatResult.Good;
        hit[best] = true;
        Judge(best, result);
        return result;
    }

    // Hors rythme : aucun beat n'est consommé. On dit seulement au joueur s'il était un peu tôt ou un peu tard.
    void ReportBadTiming(BeatAction action, double time)
    {
        const float near = 0.45f;
        float bestGap = float.MaxValue;

        for (int i = Mathf.Max(0, nextBeatIndex - 4); i < Beats.Count; i++)
        {
            float gap = (float)(Beats[i].time - time);
            if (gap > near)
                break;

            // Un beat déjà réussi n'est ni trop tôt ni trop tard.
            if (Beats[i].action == action && !hit[i] && Mathf.Abs(gap) < Mathf.Abs(bestGap))
                bestGap = gap;
        }

        if (Mathf.Abs(bestGap) <= near)
            MissedTiming?.Invoke(action, bestGap > 0f);
    }

    /// <summary>
    /// Le joueur est-il en rythme maintenant ? Regarde le beat le plus proche, quelle que soit son action,
    /// sans le consommer. Sert aux actions de style : saut en l'air, couteau, wall dash.
    /// </summary>
    /// <param name="beatIndex">Le beat en question, pour n'accorder certains bonus qu'une fois par beat (-1 si aucun).</param>
    public BeatResult CheckTiming(out int beatIndex)
    {
        beatIndex = -1;
        if (!judging || beatmap == null)
            return BeatResult.Miss;

        double time = GetSongTime();
        float bestGap = float.MaxValue;
        bool insideHold = false;

        for (int i = Mathf.Max(0, nextBeatIndex - 8); i < Beats.Count; i++)
        {
            BeatEvent beat = Beats[i];
            if (beat.time > time + beatmap.goodWindow)
                break;

            // Pendant un long son, on est toujours en rythme.
            if (beat.IsHold && time >= beat.time && time <= beat.EndTime)
            {
                insideHold = true;
                if (beatIndex < 0) beatIndex = i;
            }

            float gap = Mathf.Abs((float)(beat.time - time));
            if (gap < bestGap && gap <= beatmap.goodWindow)
            {
                bestGap = gap;
                beatIndex = i;
            }
        }

        if (bestGap <= beatmap.perfectWindow) return BeatResult.Perfect;
        if (bestGap <= beatmap.goodWindow || insideHold) return BeatResult.Good;

        beatIndex = -1;
        return BeatResult.Miss;
    }

    public BeatResult CheckTiming()
    {
        return CheckTiming(out _);
    }

    // ---------- Actions longues ----------

    /// <summary>L'action longue en cours (ou sur le point de commencer), si la musique en est là.</summary>
    public bool TryGetHold(out int index, out BeatEvent beat)
    {
        index = -1;
        beat = null;
        if (!judging || beatmap == null)
            return false;

        double time = GetSongTime();
        for (int i = nextBeatIndex; i < Beats.Count; i++)
        {
            if (Beats[i].time > time + beatmap.goodWindow)
                break;

            if (!judged[i] && Beats[i].IsHold && time <= Beats[i].EndTime)
            {
                index = i;
                beat = Beats[i];
                return true;
            }
        }

        return false;
    }

    /// <summary>Le joueur tient la touche : à appeler à chaque image pendant une action longue.</summary>
    public void AddHeldTime(int index, float seconds)
    {
        if (index < 0 || index >= held.Length || judged[index])
            return;

        // Partir un peu en avance ne compte pas double : on ne tient que pendant le son.
        if (GetSongTime() >= Beats[index].time)
            held[index] += seconds;
    }

    void JudgeHold(int index)
    {
        float share = held[index] / Mathf.Max(0.01f, Beats[index].duration);

        if (share >= holdPerfectShare) Judge(index, BeatResult.Perfect);
        else if (share >= holdGoodShare) Judge(index, BeatResult.Good);
        else Judge(index, BeatResult.Miss);
    }

    void Judge(int index, BeatResult result)
    {
        judged[index] = true;

        switch (result)
        {
            case BeatResult.Perfect: PerfectCount++; break;
            case BeatResult.Good: GoodCount++; break;
            default: MissCount++; break;
        }

        Combo = result == BeatResult.Miss ? 0 : Combo + 1;
        BestCombo = Mathf.Max(BestCombo, Combo);

        int points = 0;
        if (result != BeatResult.Miss && ScoreManager.Instance != null)
            points = ScoreManager.Instance.AddBeat(result == BeatResult.Perfect ? MapRules.PerfectPoints : MapRules.GoodPoints);

        if (UIFeedback.Instance != null)
            UIFeedback.Instance.ShowFeedback(result, points);

        BeatJudged?.Invoke(Beats[index], result);
    }

    // ---------- Fin de partie ----------

    /// <summary>Arrête le jugement des beats (fin de partie : plus de "Miss" ni de hits).</summary>
    public void StopJudging()
    {
        judging = false;
    }

    private Coroutine fadeRoutine;

    /// <summary>
    /// Éteint la musique. <paramref name="slowDown"/> : comme un vinyle qu'on arrête à la main (mort du joueur).
    /// </summary>
    public void FadeOutMusic(float seconds, bool slowDown = false)
    {
        if (fadeRoutine == null)
            fadeRoutine = StartCoroutine(FadeRoutine(seconds, slowDown));
    }

    private IEnumerator FadeRoutine(float seconds, bool slowDown)
    {
        float volume = audioSource.volume;
        float t = 0f;

        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / seconds);
            audioSource.volume = volume * (1f - k);
            if (slowDown)
                audioSource.pitch = Mathf.Lerp(1f, 0.05f, k);
            yield return null;
        }

        audioSource.Stop();
        audioSource.pitch = 1f;
    }
}

public enum BeatResult
{
    Miss,
    Good,
    Perfect
}
