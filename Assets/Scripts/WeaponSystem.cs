using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// L'arme : vise, tire, et s'anime (recul, balancement, balle lumineuse).
/// Un tir hors rythme tue quand même, mais ne rapporte rien et sonne creux.
/// </summary>
public class WeaponSystem : MonoBehaviour
{
    public static WeaponSystem Instance { get; private set; }

    [Header("Tir")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float range = 100f;
    [SerializeField] private LayerMask fruitLayer;
    [Tooltip("Les murs et le décor arrêtent les balles.")]
    [SerializeField] private bool wallsBlockShots = true;
    [Tooltip("Aide à la visée en rythme : rayon de la balle, en mètres (Good, puis Perfect).")]
    [SerializeField] private float assistGood = 0.35f;
    [SerializeField] private float assistPerfect = 0.8f;

    [Header("Effets")]
    [SerializeField] private GameObject hitEffectPrefab;
    [SerializeField] private CameraShake camShake;
    [Tooltip("Bout du canon. Vide = l'enfant nommé « MuzzlePoint ».")]
    [SerializeField] private Transform muzzle;

    [Header("Position de l'arme devant la caméra")]
    [SerializeField] private Vector3 holdPosition = new Vector3(0.34f, -0.34f, 0.5f);
    [SerializeField] private Vector3 holdRotation = new Vector3(0f, -2f, 0f);
    [Tooltip("Recul de l'arme à chaque tir.")]
    [SerializeField] private float kickBack = 0.14f;
    [SerializeField] private float kickUp = 9f;

    [Header("Viseur")]
    [SerializeField] private Image crosshair;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color targetColor = Color.red;

    /// <summary>Le viseur est sur quelque chose que l'on peut abattre.</summary>
    public bool OnTarget { get; private set; }

    /// <summary>L'arme est rangée (la tronçonneuse prend sa place).</summary>
    public bool Lowered { get; set; }

    /// <summary>Le dernier tir était en rythme.</summary>
    public bool LastShotOnBeat { get; private set; }

    /// <summary>Un tir vient de partir (résultat du rythme, a touché quelque chose).</summary>
    public event System.Action<BeatResult, bool> Fired;

    PlayerController player;
    float kick;             // 1 juste après un tir, revient à 0
    float lowered;          // 0 = levée, 1 = rangée
    float bobPhase;
    Vector2 sway;
    float lastYaw;
    float lastPitch;

    void Awake()
    {
        Instance = this;

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (muzzle == null)
            muzzle = transform.Find("MuzzlePoint");
    }

    void Start()
    {
        player = PlayerController.Instance;

        // L'arme suit la caméra, sinon elle ne pointe pas là où on regarde en levant les yeux.
        transform.SetParent(playerCamera.transform, false);
        transform.localPosition = holdPosition;
        transform.localRotation = Quaternion.Euler(holdRotation);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        UpdateCrosshair();
    }

    // ---------- Tir ----------

    public void Shoot()
    {
        // Un beat de tir peut tomber pendant un long son : l'arme rangée ressort le temps du coup.
        if (Lowered)
            lowered = Mathf.Min(lowered, 0.15f);

        BeatResult beatResult = RhythmManager.Instance.TryHit(BeatAction.Shoot);
        LastShotOnBeat = beatResult != BeatResult.Miss;

        Ray ray = AimRay();
        float assist = beatResult == BeatResult.Perfect ? assistPerfect : beatResult == BeatResult.Good ? assistGood : 0f;
        bool touched = Aim(ray, assist, out RaycastHit hit, out IShootable target);

        Vector3 end = touched ? hit.point : ray.GetPoint(range);
        if (!touched && Physics.Raycast(ray, out RaycastHit wall, range, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore))
        {
            end = wall.point;
            Fx.Sparks(wall.point, wall.normal, ShotColor(beatResult), beatResult == BeatResult.Miss ? 4 : 12, 7f);
        }

        ShotFeedback(beatResult, end);

        if (touched)
        {
            if (hitEffectPrefab != null)
                Destroy(Instantiate(hitEffectPrefab, hit.point, Quaternion.LookRotation(hit.normal)), 1f);

            if (beatResult != BeatResult.Miss)
                Sfx.PlayAt(beatResult == BeatResult.Perfect ? SoundId.KillPerfect : SoundId.KillGood, hit.point);
            if (beatResult == BeatResult.Perfect)
                Fx.HitStop(0.03f);

            if (target != null)
                target.OnShot(hit.point, ray.direction);
            else
                Destroy(hit.collider.gameObject);
        }

        Fired?.Invoke(beatResult, touched);
    }

    Ray AimRay()
    {
        return playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
    }

    // Le fruit sous le viseur ; à défaut, le plus proche de la ligne de tir dans la tolérance.
    bool Aim(Ray ray, float assist, out RaycastHit hit, out IShootable target)
    {
        target = null;

        bool found = Physics.Raycast(ray, out hit, range, fruitLayer, QueryTriggerInteraction.Collide);
        if (!found && assist > 0f)
            found = Physics.SphereCast(ray, assist, out hit, range, fruitLayer, QueryTriggerInteraction.Collide);

        if (!found)
            return false;

        if (wallsBlockShots && Physics.Linecast(ray.origin, hit.point, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore))
            return false;

        target = hit.collider.GetComponentInParent<IShootable>();
        return true;
    }

    static Color ShotColor(BeatResult result)
    {
        switch (result)
        {
            case BeatResult.Perfect: return NeonStyle.Perfect;
            case BeatResult.Good: return GameSettings.ColorOf(BeatAction.Shoot);
            default: return new Color(0.65f, 0.6f, 0.75f);
        }
    }

    void ShotFeedback(BeatResult result, Vector3 end)
    {
        Color color = ShotColor(result);
        Vector3 from = muzzle != null ? muzzle.position : transform.position;
        Vector3 direction = (end - from).normalized;

        switch (result)
        {
            case BeatResult.Perfect:
                kick = 1.35f;
                Sfx.Play(SoundId.ShootPerfect);
                Fx.MuzzleFlash(from, direction, color, 1.6f);
                Fx.Tracer(from, end, color, 0.16f, 0.16f);
                Fx.Flash(from, color, 12f, 7f, 0.12f);
                Fx.Punch(-3.5f, 0.18f);
                Fx.Shake(0.35f, 0.14f);
                break;
            case BeatResult.Good:
                kick = 1f;
                Sfx.Play(SoundId.ShootGood);
                Fx.MuzzleFlash(from, direction, color, 1f);
                Fx.Tracer(from, end, color, 0.09f, 0.12f);
                Fx.Shake(0.2f, 0.1f);
                break;
            default:
                kick = 0.55f;
                Sfx.Play(SoundId.ShootOff);
                Fx.MuzzleFlash(from, direction, color, 0.5f);
                Fx.Tracer(from, end, color, 0.04f, 0.08f);
                break;
        }
    }

    // ---------- Viseur ----------

    void UpdateCrosshair()
    {
        OnTarget = Aim(AimRay(), 0f, out _, out _);

        if (crosshair != null)
            crosshair.color = OnTarget ? targetColor : normalColor;
    }

    // ---------- Animation ----------

    // Après la caméra : l'arme réagit au regard de cette image, pas de la précédente.
    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        kick = Mathf.MoveTowards(kick, 0f, dt * 7f * (0.35f + kick));
        lowered = Mathf.MoveTowards(lowered, Lowered ? 1f : 0f, dt * 6f);

        // L'arme traîne un peu derrière le regard.
        float yaw = playerCamera.transform.eulerAngles.y;
        float pitch = playerCamera.transform.eulerAngles.x;
        Vector2 look = new Vector2(Mathf.DeltaAngle(lastYaw, yaw), Mathf.DeltaAngle(lastPitch, pitch)) / dt;
        lastYaw = yaw;
        lastPitch = pitch;
        Vector2 targetSway = Vector2.ClampMagnitude(look * 0.00012f, 0.05f);
        sway = Vector2.Lerp(sway, targetSway, 1f - Mathf.Exp(-12f * dt));

        // Balancement de la course, et respiration à l'arrêt.
        float speed = player != null && player.IsGrounded ? player.WishDirection.magnitude : 0f;
        bobPhase += dt * Mathf.Lerp(1.6f, 11f, speed);
        float bob = Mathf.Lerp(0.004f, 0.016f, speed);
        Vector3 bobOffset = new Vector3(Mathf.Cos(bobPhase * 0.5f) * bob, Mathf.Sin(bobPhase) * bob, 0f);

        // L'arme donne un coup de tête sur le beat.
        float pulse = RhythmManager.Instance != null ? RhythmManager.Instance.BeatPulse : 0f;
        bobOffset.y -= pulse * pulse * 0.012f;

        float eased = lowered * lowered * (3f - 2f * lowered);
        float shot = kick * kick;

        transform.localPosition = holdPosition + bobOffset
            + new Vector3(-sway.x, sway.y - eased * 0.55f, -shot * kickBack - eased * 0.15f);
        transform.localRotation = Quaternion.Euler(holdRotation)
            * Quaternion.Euler(-shot * kickUp + sway.y * 160f + eased * 55f, sway.x * -160f, sway.x * -220f + shot * 2f);
    }
}
