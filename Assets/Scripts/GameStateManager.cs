using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Déroulement d'une partie : victoire, défaite, pause et bilan.
///  - DÉFAITE : les PV du joueur tombent à 0.
///  - VICTOIRE : la map est finie (quelques secondes après le dernier beat, ou à la fin de la musique
///    selon le réglage de la map) ET le score demandé est atteint.
///  - DÉFAITE aussi si la map se termine sans avoir atteint le score.
/// Créé par le <see cref="LevelManager"/> ; les écrans sont dans le dossier UI/Screens.
/// </summary>
public class GameStateManager : MonoBehaviour
{
    public enum State { Playing, Won, Lost }

    public static GameStateManager Instance { get; private set; }

    public State Current { get; private set; } = State.Playing;
    public int RequiredScore { get; private set; }
    public MapData Map { get; private set; }

    public bool IsPaused { get; private set; }
    /// <summary>Le compte à rebours qui suit une pause est en cours.</summary>
    public bool IsResuming { get; private set; }

    /// <summary>Le bilan de la partie, une fois terminée.</summary>
    public GameResult Result { get; private set; }

    // Compte à rebours après une pause, pour reprendre le rythme avant que ça reparte.
    const float ResumeDelay = 1.5f;
    // La musique s'éteint en douceur avant l'écran de fin.
    const float FadeBeforeEnd = 1.6f;

    PlayerHealth health;
    int kills;
    float endTime;
    bool fading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
    }

    /// <summary>Crée le gestionnaire pour la map donnée.</summary>
    public static GameStateManager Create(MapData map, int requiredScore)
    {
        GameObject go = new GameObject("GameStateManager");
        GameStateManager manager = go.AddComponent<GameStateManager>();
        manager.Map = map;
        manager.RequiredScore = Mathf.Max(0, requiredScore);
        return manager;
    }

    /// <summary>La map ne peut pas démarrer (musique introuvable ou illisible) : on explique et on propose de revenir.</summary>
    public static void ShowLoadingError(MapData map, string message)
    {
        Debug.LogWarning("Map « " + map.name + " » : " + message);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        LoadingErrorScreen.Show(map, message);
    }

    // ---------- Mise en place ----------

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // Une partie (re)commence toujours à vitesse normale, son actif.
        Time.timeScale = 1f;
        AudioListener.pause = false;

        // PlayerSplat.Get() ajoute le joueur "touchable" ET ses PV (voir PlayerSplat.Awake).
        PlayerSplat splat = PlayerSplat.Get();
        if (splat != null)
            health = splat.GetComponent<PlayerHealth>();

        if (health != null)
        {
            health.SetMax(Map.rules.health);
            health.Died += OnPlayerDied;
        }

        if (ScoreManager.Instance != null)
            ScoreManager.Instance.SetTarget(RequiredScore);

        FruitEnemy.Killed += OnFruitKilled;
    }

    void OnDestroy()
    {
        FruitEnemy.Killed -= OnFruitKilled;

        if (health != null)
            health.Died -= OnPlayerDied;

        if (Instance == this)
            Instance = null;
    }

    void OnFruitKilled(FruitEnemy fruit, KillCause cause)
    {
        if (Current != State.Playing)
            return;

        kills++;

        if (!CountsInRhythm(cause) || ScoreManager.Instance == null)
            return;

        int points = ScoreManager.Instance.AddBeat(MapRules.KillPoints);
        Fx.WorldText(fruit.Center + Vector3.up * 2f, "+" + points, NeonStyle.Gold, 0.7f);
    }

    // Tir et couteau hors rythme ne rapportent rien ; tout le reste demande du rythme ou une belle réaction.
    public static bool CountsInRhythm(KillCause cause)
    {
        switch (cause)
        {
            case KillCause.Shot: return WeaponSystem.Instance != null && WeaponSystem.Instance.LastShotOnBeat;
            case KillCause.FruitExplosion: return ChainReaction.Scoring;
            case KillCause.Knife:
            case KillCause.Fall: return false;
            default: return true;
        }
    }

    // ---------- Boucle ----------

    void Update()
    {
        if (Current != State.Playing)
            return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !IsPaused && !IsResuming
            && !SceneChanger.Busy && !NeonUI.EscapeUsed)
        {
            Pause();
            return;
        }

        if (!IsPaused && !IsResuming)
            CheckEnd();
    }

    void CheckEnd()
    {
        RhythmManager rhythm = RhythmManager.Instance;
        if (rhythm == null || rhythm.beatmap == null)
            return;

        // Recalculé une seule fois : la liste des beats ne change plus pendant la partie.
        if (endTime <= 0f)
            endTime = EndTimeOf(rhythm);

        double time = rhythm.GetSongTime();

        // Le dernier beat s'entend toujours à plein volume, même si l'écran de fin arrive juste après.
        float fadeStart = Mathf.Max(endTime - FadeBeforeEnd, rhythm.LastBeatTime + 0.1f);
        if (!fading && Map.rules.end == MapEnd.AfterLastBeat && time >= fadeStart)
        {
            fading = true;
            rhythm.FadeOutMusic(Mathf.Max(0.1f, endTime - fadeStart));
        }

        if (time < endTime)
            return;

        int score = ScoreManager.Instance != null ? ScoreManager.Instance.GetScore() : 0;
        StartCoroutine(EndGame(score >= RequiredScore ? State.Won : State.Lost));
    }

    // Instant de la musique où la map se termine.
    float EndTimeOf(RhythmManager rhythm)
    {
        float length = rhythm.beatmap.musicClip != null ? rhythm.beatmap.musicClip.length : 0f;

        if (rhythm.Beats.Count == 0)
            return length;

        // Jamais avant la fin de la fenêtre du dernier beat : il doit pouvoir être joué et jugé.
        float last = rhythm.LastBeatTime + rhythm.beatmap.goodWindow + 0.1f;
        if (Map.rules.end == MapEnd.EndOfMusic)
            return Mathf.Max(length, last);

        // Pas de long silence une fois la musique finie.
        return Mathf.Max(last, Mathf.Min(length, rhythm.LastBeatTime + Map.rules.endDelay));
    }

    // ---------- Fin de partie ----------

    void OnPlayerDied()
    {
        if (Current == State.Playing)
            StartCoroutine(EndGame(State.Lost));
    }

    IEnumerator EndGame(State result)
    {
        Current = result;
        GameInput.Blocked = true;
        Result = BuildResult(result);

        RhythmManager rhythm = RhythmManager.Instance;
        if (rhythm != null)
            rhythm.StopJudging();

        if (Result.died)
            yield return DeathScene(rhythm);
        else if (Result.won)
            yield return VictoryScene();
        else
            Sfx.Play(SoundId.Defeat);

        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        EndScreen.Show(Result);
    }

    // Mort : tout ralentit, la musique s'arrête comme un vinyle qu'on retient.
    IEnumerator DeathScene(RhythmManager rhythm)
    {
        const float duration = 1.1f;

        Sfx.Play(SoundId.Death);
        Fx.ScreenFlash(NeonStyle.Danger, 0.6f, 1f);
        if (rhythm != null)
            rhythm.FadeOutMusic(duration, true);

        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            Time.timeScale = Mathf.Lerp(0.6f, 0.05f, t / duration);
            yield return null;
        }
    }

    // Victoire : les fruits encore debout éclatent un par un, comme un bouquet final.
    IEnumerator VictoryScene()
    {
        const int maxBursts = 14;
        const float duration = 1.5f;

        Sfx.Play(SoundId.Victory);
        Fx.ScreenFlash(NeonStyle.Gold, 0.35f, 0.6f);

        float start = Time.unscaledTime;
        for (int i = 0; i < maxBursts && EnemyDirector.All.Count > 0; i++)
        {
            FruitEnemy fruit = EnemyDirector.All[Random.Range(0, EnemyDirector.All.Count)];
            if (fruit != null && fruit.IsAlive)
            {
                Fx.Explosion(fruit.Center, 4f, Color.HSVToRGB(Random.value, 0.75f, 1f));
                fruit.Kill(Vector3.up, KillCause.Finisher);
            }

            yield return new WaitForSecondsRealtime(0.09f);
        }

        while (Time.unscaledTime - start < duration)
            yield return null;
    }

    GameResult BuildResult(State state)
    {
        RhythmManager rhythm = RhythmManager.Instance;
        SpeedMeter speed = SpeedMeter.Instance;

        GameResult result = new GameResult
        {
            map = Map,
            won = state == State.Won,
            died = health != null && health.IsDead,
            score = ScoreManager.Instance != null ? ScoreManager.Instance.GetScore() : 0,
            requiredScore = RequiredScore,
            kills = kills,
            averageMultiplier = speed != null ? speed.AverageMultiplier : 1f,
            previousBest = BestScores.Get(Map.id)
        };

        if (rhythm != null)
        {
            result.perfect = rhythm.PerfectCount;
            result.good = rhythm.GoodCount;
            // Mort en cours de route : les beats jamais atteints comptent comme ratés, le total reste exact.
            result.beats = rhythm.Beats.Count;
            result.miss = result.beats - result.perfect - result.good;
            result.bestCombo = rhythm.BestCombo;
        }

        // Une partie de test, ou perdue avant la fin, n'entre pas au palmarès.
        if (!GameSession.IsTest && !result.died)
            result.newBest = BestScores.Submit(Map.id, result.score);

        return result;
    }

    // ---------- Pause ----------

    public void Pause()
    {
        if (IsPaused || IsResuming || Current != State.Playing)
            return;

        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        GameInput.Blocked = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        PauseScreen.Show();
    }

    Coroutine resuming;

    /// <summary>Reprend la partie après un court compte à rebours.</summary>
    public void Resume()
    {
        if (IsPaused && !IsResuming)
            resuming = StartCoroutine(ResumeRoutine());
    }

    IEnumerator ResumeRoutine()
    {
        IsPaused = false;
        IsResuming = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        PauseScreen.ShowCountdown(ResumeDelay);
        yield return new WaitForSecondsRealtime(ResumeDelay);

        IsResuming = false;
        GameInput.Blocked = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    // Alt-Tab dans le vrai jeu : on se met en pause tout seul. Pas dans l'éditeur, où on change sans cesse de fenêtre.
    void OnApplicationFocus(bool focused)
    {
        if (focused || Application.isEditor)
            return;

        // Parti pendant le compte à rebours de reprise : on l'annule, le jeu ne doit pas repartir sans lui.
        if (IsResuming)
        {
            StopCoroutine(resuming);
            PauseScreen.HideCountdown();
            IsResuming = false;
        }

        Pause();
    }
}
