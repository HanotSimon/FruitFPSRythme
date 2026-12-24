using UnityEngine;

/// <summary>
/// Actions longues : pendant un long son de la musique, maintenir la touche (R) crache des flammes (« Scream »)
/// ou sort la tronçonneuse (« Chainsaw »). Le temps tenu décide du Perfect, du Good ou du Miss,
/// et on gagne des points en continu.
/// </summary>
public class HoldAction : MonoBehaviour
{
    public static HoldAction Instance { get; private set; }

    [Header("Flammes")]
    [SerializeField] private float flameRange = 14f;
    [SerializeField] private float flameAngle = 20f;

    [Header("Tronçonneuse")]
    [SerializeField] private float sawRange = 5f;
    [SerializeField] private float sawAngle = 55f;
    [Tooltip("On court plus vite avec la tronçonneuse en marche.")]
    [SerializeField] private float sawSpeedFactor = 1.4f;

    [Header("Rythme des coups")]
    [Tooltip("Secondes entre deux passages de dégâts.")]
    [SerializeField] private float hitInterval = 0.08f;
    [Tooltip("Secondes entre deux gains de points.")]
    [SerializeField] private float pointsInterval = 0.25f;

    /// <summary>Le joueur crache des flammes ou découpe en ce moment.</summary>
    public bool IsActive { get; private set; }
    public BeatAction ActiveAction { get; private set; } = BeatAction.Scream;
    public float SpeedFactor => IsActive && ActiveAction == BeatAction.Chainsaw ? sawSpeedFactor : 1f;

    PlayerController player;
    FlameJet flames;
    ChainsawView chainsaw;
    AudioSource loop;
    float nextHit;
    float nextPoints;
    int activeBeat = -1;
    int kills;

    void Awake()
    {
        Instance = this;
        player = GetComponent<PlayerController>();
    }

    void Start()
    {
        // Créés d'avance : rien ne doit accrocher au moment où le cri commence.
        flames = FlameJet.Create(player.cameraTransform);
        flames.transform.localPosition = new Vector3(0f, -0.28f, 0.45f);
        chainsaw = ChainsawView.Create(player.cameraTransform);

        if (RhythmManager.Instance != null)
            RhythmManager.Instance.BeatJudged += OnBeatJudged;
    }

    void OnDestroy()
    {
        if (RhythmManager.Instance != null)
            RhythmManager.Instance.BeatJudged -= OnBeatJudged;

        Stop();
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (Time.timeScale <= 0f || RhythmManager.Instance == null)
            return;

        bool available = RhythmManager.Instance.TryGetHold(out int index, out BeatEvent beat);

        if (!available && GameInput.Down(GameAction.Hold))
            Sfx.Play(SoundId.Refused, 0.7f);

        if (!available || !GameInput.Held(GameAction.Hold))
        {
            Stop();
            return;
        }

        if (!IsActive || index != activeBeat)
            Begin(index, beat);

        // Temps réel : les petits arrêts sur image des coups ne doivent pas faire perdre un Perfect.
        RhythmManager.Instance.AddHeldTime(index, Time.unscaledDeltaTime);
        Hurt();
        EarnPoints();

        // Tout vibre tant qu'on tient.
        Fx.Shake(ActiveAction == BeatAction.Chainsaw ? 0.16f : 0.22f, 0.1f);
        if (ActiveAction == BeatAction.Scream)
            Fx.SpeedLines(0.45f);
    }

    void Begin(int index, BeatEvent beat)
    {
        Stop();

        IsActive = true;
        activeBeat = index;
        ActiveAction = beat.action;
        kills = 0;
        nextHit = 0f;
        nextPoints = Time.time + pointsInterval;

        // Les flammes sortent de la bouche : l'arme reste en main. La tronçonneuse, elle, prend sa place.
        if (WeaponSystem.Instance != null)
            WeaponSystem.Instance.Lowered = ActiveAction == BeatAction.Chainsaw;

        Color color = GameSettings.ColorOf(ActiveAction);
        Fx.ScreenFlash(color, 0.25f, 0.3f);
        Fx.Punch(ActiveAction == BeatAction.Scream ? 12f : 7f, 0.35f);

        if (ActiveAction == BeatAction.Scream)
        {
            flames.SetBurning(true);
            Sfx.Play(SoundId.ScreamStart);
            loop = Sfx.PlayLoop(SoundId.ScreamLoop);
        }
        else
        {
            chainsaw.SetRunning(true);
            Sfx.Play(SoundId.ChainsawStart);
            loop = Sfx.PlayLoop(SoundId.ChainsawLoop);
        }
    }

    void Stop()
    {
        if (!IsActive)
            return;

        IsActive = false;
        Sfx.StopLoop(loop);
        loop = null;

        if (WeaponSystem.Instance != null)
            WeaponSystem.Instance.Lowered = false;

        if (ActiveAction == BeatAction.Scream)
        {
            if (flames != null) flames.SetBurning(false);
            Sfx.Play(SoundId.ScreamEnd);
        }
        else
        {
            if (chainsaw != null) chainsaw.SetRunning(false);
            Sfx.Play(SoundId.ChainsawEnd);
        }
    }

    void Hurt()
    {
        if (Time.time < nextHit)
            return;

        nextHit = Time.time + hitInterval;

        Transform eye = player.cameraTransform;
        bool saw = ActiveAction == BeatAction.Chainsaw;
        int killed = FruitQuery.KillInCone(eye.position, eye.forward,
            saw ? sawRange : flameRange, saw ? sawAngle : flameAngle,
            saw ? KillCause.Chainsaw : KillCause.Flames);

        if (killed == 0)
            return;

        kills += killed;
        Sfx.PlayAt(SoundId.KillPerfect, eye.position + eye.forward * 3f, 0.8f);
        if (saw)
        {
            chainsaw.Bite();
            Fx.HitStop(0.03f);
            Fx.Shake(0.5f, 0.15f);
        }
    }

    void EarnPoints()
    {
        if (Time.time < nextPoints || ScoreManager.Instance == null)
            return;

        nextPoints += pointsInterval;
        ScoreManager.Instance.AddBeat(Mathf.RoundToInt(MapRules.HoldPointsPerSecond * pointsInterval));
    }

    // Fin du son : on fête un long son bien tenu, et les fruits cuits ou découpés au passage.
    void OnBeatJudged(BeatEvent beat, BeatResult result)
    {
        if (!beat.IsHold)
            return;

        if (result == BeatResult.Perfect)
        {
            Sfx.Play(SoundId.HoldPerfect);
            Fx.ScreenFlash(GameSettings.ColorOf(beat.action), 0.3f, 0.4f);
        }

        if (kills >= 2 && result != BeatResult.Miss && ScoreManager.Instance != null)
            ScoreManager.Instance.AddBonus(25 * (kills - 1), (beat.action == BeatAction.Scream ? "FRUITS FLAMBÉS ×" : "JUS PRESSÉ ×") + kills);

        kills = 0;
    }
}
