using System;
using UnityEngine;
using System.Collections;

public class RhythmManager : MonoBehaviour
{
    public static RhythmManager Instance;

    public BeatmapData beatmap;

    private AudioSource audioSource;

    public double timeBeforeStart = 1.0;

    private double songStartDSPTime;

    public Action<BeatEvent> OnBeatReached;

    // Index du prochain beat à juger (ni touché, ni expiré).
    public int nextBeatIndex;

    // Index du prochain beat à annoncer via OnBeatReached.
    private int nextReachedIndex;

    public BeatEvent currentBeat;

    public bool beatActive;

    private void Awake()
    {
        Instance = this;
        audioSource = GetComponent<AudioSource>();
    }

    public void LoadLevel(LevelData level)
    {
        beatmap = level.beatmap;

        LoadLabelsIntoBeatmap();

        nextBeatIndex = 0;
        nextReachedIndex = 0;
        currentBeat = null;
        beatActive = false;

        audioSource.clip = level.beatmap.musicClip;

        songStartDSPTime = AudioSettings.dspTime + timeBeforeStart;

        audioSource.PlayScheduled(songStartDSPTime);

        StartCoroutine(StartAudioWithOffset());

        BeatmapRenderer.Instance.UpdateWindowIndicators();
    }

    private void Update()
    {
        if (beatmap == null || beatmap.beatEvents == null)
            return;

        double currentTime = GetSongTime();
        var events = beatmap.beatEvents;

        // Annonce des beats atteints (indépendant du hit du joueur).
        while (nextReachedIndex < events.Count && currentTime >= events[nextReachedIndex].time)
        {
            currentBeat = events[nextReachedIndex];
            beatActive = true;

            OnBeatReached?.Invoke(currentBeat);
            nextReachedIndex++;
        }

        if (beatActive && currentBeat != null && currentTime > currentBeat.time + beatmap.goodWindow)
        {
            beatActive = false;
            currentBeat = null;
        }

        // Un beat dont la fenêtre "good" est dépassée sans hit est un raté :
        // on passe au suivant pour que les hits suivants soient jugés contre lui.
        while (nextBeatIndex < events.Count && currentTime > events[nextBeatIndex].time + beatmap.goodWindow)
        {
            nextBeatIndex++;
            UIFeedback.Instance.ShowFeedback(BeatResult.Miss);
        }
    }

    public double GetSongTime()
    {
        return AudioSettings.dspTime - songStartDSPTime + beatmap.musicOffset;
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

    /// <summary>Arrête le jugement des beats (fin de partie : plus de "Miss" ni de hits).</summary>
    public void StopJudging()
    {
        enabled = false;
        beatActive = false;
        currentBeat = null;
    }

    private IEnumerator StartAudioWithOffset()
    {
        yield return new WaitUntil(() => AudioSettings.dspTime >= songStartDSPTime);

        audioSource.time = (float)beatmap.musicOffset;
    }

    public BeatResult TryHit(BeatAction action)
    {
        if (beatmap == null || beatmap.beatEvents == null)
            return BeatResult.Miss;

        if (nextBeatIndex >= beatmap.beatEvents.Count)
            return BeatResult.Miss;

        BeatEvent beat = beatmap.beatEvents[nextBeatIndex];

        if (beat.action != action)
            return BeatResult.Miss;

        double currentTime = GetSongTime();
        float diff = Mathf.Abs((float)(beat.time - currentTime));

        if (diff > beatmap.goodWindow)
        {
            UIFeedback.Instance.ShowFeedback(BeatResult.Miss);
            return BeatResult.Miss;
        }

        if (diff <= beatmap.perfectWindow)
        {
            UIFeedback.Instance.ShowFeedback(BeatResult.Perfect, 100);
            BeatmapRenderer.Instance.OnPlayerHit((float)beatmap.goodWindow);
            ScoreManager.Instance.AddScore(100);
            nextBeatIndex++;
            return BeatResult.Perfect;
        }

        UIFeedback.Instance.ShowFeedback(BeatResult.Good, 50);
        BeatmapRenderer.Instance.OnPlayerHit((float)beatmap.goodWindow);
        ScoreManager.Instance.AddScore(50);
        nextBeatIndex++;
        return BeatResult.Good;
    }

    void LoadLabelsIntoBeatmap()
    {
        if (beatmap == null)
        {
            Debug.LogError("No Beatmap assigned");
            return;
        }

        if (beatmap.labels == null)
        {
            Debug.LogError("No labels TextAsset assigned on beatmap: " + beatmap.name);
            return;
        }

        beatmap.beatEvents = BeatmapImporter.ImportLabels(beatmap.labels.text);

        Debug.Log("Beatmap loaded: " + beatmap.name + " (" + beatmap.beatEvents.Count + " beats)");
    }
}

public enum BeatResult
{
    Miss,
    Good,
    Perfect
}
