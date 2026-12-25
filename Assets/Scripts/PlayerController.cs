using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Le joueur : regard, déplacement, saut, dash et finisher éclair.
/// Le couteau, le wall dash et les actions longues ont chacun leur script dans le dossier Player.
///
/// Toutes les vitesses (course, chute, poussées, dash, finisher) sont additionnées puis appliquées
/// en un seul déplacement par image : c'est ce qui rend la détection du sol fiable.
/// </summary>
public class PlayerController : MonoBehaviour
{
    // Ancien Input.GetAxis("Mouse X") renvoyait ~0.1 x le delta souris brut.
    private const float MouseDeltaScale = 0.1f;

    public static PlayerController Instance { get; private set; }

    [Header("Déplacement")]
    public float moveSpeed = 10f;
    [Tooltip("Sensibilité de base, multipliée par celle des Options.")]
    public float mouseSensitivity = 3f;
    public Transform cameraTransform;
    [Tooltip("Accélération au sol (m/s²). Plus c'est haut, plus les changements de direction sont secs.")]
    [SerializeField] private float groundAcceleration = 130f;
    [Tooltip("Accélération en l'air (m/s²).")]
    [SerializeField] private float airAcceleration = 60f;

    [Header("Saut")]
    [Tooltip("Hauteur du saut, en mètres.")]
    public float jumpForce = 1f;
    public float gravity = -9.81f;
    [Tooltip("On peut encore sauter ce temps après avoir quitté le sol.")]
    [SerializeField] private float coyoteTime = 0.12f;
    [Tooltip("Un saut demandé juste avant de toucher le sol part à l'atterrissage.")]
    [SerializeField] private float jumpBuffer = 0.12f;

    [Header("Saut en l'air (en rythme, un par beat)")]
    [Tooltip("Hauteur gagnée sur un Good, en mètres.")]
    [SerializeField] private float airJumpGoodHeight = 2.6f;
    [Tooltip("Hauteur gagnée sur un Perfect, en mètres.")]
    [SerializeField] private float airJumpPerfectHeight = 4.6f;

    [Header("Dash")]
    [Tooltip("Recharge après un dash hors rythme, en secondes.")]
    public float dashCooldown = 1.2f;
    [Tooltip("Recharge après un dash Good. Sur un Perfect, il n'y en a pas.")]
    [SerializeField] private float dashCooldownGood = 0.35f;
    [Tooltip("Un dash pile sur un beat « Dash » part même pendant la recharge : le rythme passe toujours avant.")]
    [SerializeField] private bool beatIgnoresCooldown = true;
    [SerializeField] private float dashDuration = 0.25f;
    [SerializeField] private float dashSpeed = 30f;
    [Tooltip("Vitesse d'un dash Perfect, par rapport à un dash normal.")]
    [SerializeField] private float dashPerfectBoost = 1.25f;
    [Tooltip("Largeur balayée par le dash, autour du joueur.")]
    [SerializeField] private float dashHitRadius = 1.3f;
    [Tooltip("Vitesse donnée aux fruits bousculés par un dash hors rythme.")]
    [SerializeField] private float dashKnockSpeed = 15f;

    [Header("Finisher éclair")]
    [Tooltip("Vitesse minimum de la ruée, en m/s. Elle augmente avec la distance.")]
    [SerializeField] private float finishSpeed = 110f;
    [Tooltip("Durée maximum de la ruée, quelle que soit la distance.")]
    [SerializeField] private float finishDuration = 0.35f;
    [SerializeField] private float finishRange = 300f;
    [Tooltip("Tolérance de visée, en degrés autour du viseur.")]
    [SerializeField] private float finishAimAngle = 22f;
    [Tooltip("Distance parcourue quand aucun fruit n'est visé.")]
    [SerializeField] private float finishFreeDistance = 12f;
    [Tooltip("Rebond après le coup, pour enchaîner en l'air.")]
    [SerializeField] private float finishHop = 6.5f;
    [Tooltip("Rayon de l'onde qui projette les fruits autour, sur un Perfect.")]
    [SerializeField] private float finishPerfectRadius = 9f;

    [Header("Chute hors de l'arène")]
    [SerializeField] private int fallDamage = 1;

    [Header("Références")]
    [SerializeField] private WeaponSystem weapon;
    [SerializeField] private LayerMask fruitLayer;

    private CharacterController controller;
    private SpeedMeter speedMeter;
    private WallDash wallDash;
    private HoldAction hold;

    // Vitesses en cours
    private Vector3 runVelocity;            // course
    private Vector3 velocity;               // chute et sauts (y seulement)
    private Vector3 boostVelocity;          // poussées : jump pads, murs, sols accélérateurs
    private float boostDamping = 5f;
    private float hangTimer;                // la gravité attend un instant après un wall dash
    private float xRotation;

    // Saut
    private bool grounded;
    private bool wasGrounded = true;
    private float lastGroundedTime = -1f;
    private float lastJumpTime = -1f;
    private float jumpBufferedUntil = -1f;
    private int lastAirJumpBeat = -1;

    // Dash
    private bool isDashing;
    private Vector3 dashDirection;
    private float dashTimer;
    private float currentDashSpeed;
    private bool dashFromGround;
    private BeatResult dashResult;
    private float dashReadyTime;
    private float dashCooldownLength = 1f;
    private bool dashReadyAnnounced = true;
    private readonly HashSet<FruitEnemy> dashHits = new HashSet<FruitEnemy>();
    private int dashKills;

    // Finisher
    private bool isFinishing;
    private FruitEnemy finishTarget;
    private Vector3 finishPoint;
    private Vector3 finishStart;
    private Vector3 lastBoltPoint;
    private float currentFinishSpeed;
    private float finishTimer;
    private BeatResult finishResult;

    // Chute
    private float killHeight = -60f;
    private Vector3 safePosition;
    private float nextSafeCheck;
    private float untouchableUntil;

    static readonly Collider[] Overlaps = new Collider[32];

    // ---------- État lisible par le reste du jeu ----------

    /// <summary>De 1 (vient de dasher) à 0 (prêt).</summary>
    public float DashCooldownLeft => Mathf.Clamp01((dashReadyTime - Time.time) / Mathf.Max(0.01f, dashCooldownLength));
    public bool IsDashing => isDashing;
    public bool IsGrounded => grounded;
    /// <summary>Pendant un dash, un finisher ou juste après une chute, rien ne peut toucher le joueur.</summary>
    public bool IsUntouchable => isDashing || isFinishing || Time.time < untouchableUntil;
    /// <summary>Un mur ou un wall boost est à portée : la touche F marche.</summary>
    public bool WallInReach => wallDash != null && wallDash.InReach;
    /// <summary>En l'air et en rythme : la touche Saut ferait un saut de plus.</summary>
    public bool AirJumpReady
    {
        get
        {
            if (grounded || isFinishing || RhythmManager.Instance == null)
                return false;
            return RhythmManager.Instance.CheckTiming(out int beat) != BeatResult.Miss && beat != lastAirJumpBeat;
        }
    }
    /// <summary>Le fruit que le finisher prendrait pour cible maintenant (null si aucun).</summary>
    public FruitEnemy FinisherTarget { get; private set; }
    /// <summary>Direction voulue par le joueur (touches de déplacement), à l'horizontale. Zéro s'il ne touche à rien.</summary>
    public Vector3 WishDirection { get; private set; }
    /// <summary>Milieu du corps.</summary>
    public Vector3 Center => transform.position + Vector3.up;

    // ---------- Mise en place ----------

    void Awake()
    {
        Instance = this;
        controller = GetComponent<CharacterController>();
        safePosition = transform.position;

        // Les scripts compagnons se branchent tout seuls s'ils ne sont pas déjà sur le joueur.
        speedMeter = GetOrAdd<SpeedMeter>();
        wallDash = GetOrAdd<WallDash>();
        hold = GetOrAdd<HoldAction>();
        GetOrAdd<KnifeThrower>();
    }

    T GetOrAdd<T>() where T : Component
    {
        T component = GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    /// <summary>Applique les règles de la map (0 = garder la valeur de l'inspecteur).</summary>
    public void ApplyRules(RuleSettings rules)
    {
        if (rules.playerSpeed > 0f) moveSpeed = rules.playerSpeed;
        if (rules.gravity > 0f) gravity = -rules.gravity;
        if (rules.jumpHeight > 0f) jumpForce = rules.jumpHeight;
    }

    /// <summary>Place le joueur au départ de la map.</summary>
    /// <param name="fallLimit">En dessous de cette hauteur, il est tombé hors de l'arène.</param>
    public void PlaceAt(Vector3 feet, float yaw, float fallLimit)
    {
        killHeight = fallLimit;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        xRotation = 0f;
        safePosition = feet + Vector3.up * 0.1f;
        Teleport(safePosition);
    }

    void Teleport(Vector3 position)
    {
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;

        foreach (FruitEnemy fruit in EnemyDirector.All)
        {
            if (fruit != null && fruit.IsAlive)
                fruit.IgnorePlayer();
        }

        runVelocity = velocity = boostVelocity = Vector3.zero;
        isDashing = isFinishing = false;
        if (speedMeter != null)
            speedMeter.Teleported();
    }

    // ---------- Boucle ----------

    void Update()
    {
        // Jeu figé (pause, écran de fin) : plus rien ne bouge.
        if (Time.timeScale <= 0f)
            return;

        if (!GameInput.Blocked)
        {
            Look();

            if (GameInput.Down(GameAction.Shoot) && weapon != null)
                weapon.Shoot();

            Finisher();
            Dash();
            Jump();
        }

        Run();
        Gravity();
        ApplyMovement();

        DashHits();
        RememberSafeGround();

        if (transform.position.y < killHeight)
            FellOut();
    }

    void ApplyMovement()
    {
        float dt = Time.deltaTime;

        if (isFinishing)
        {
            FinisherMovement(dt);
        }
        else if (isDashing)
        {
            // Pendant un dash, la course et la chute attendent : la trajectoire est toujours la même.
            // Parti du sol, on reste collé dessus, pour pouvoir sauter à tout moment du dash.
            Vector3 stick = dashFromGround ? Vector3.down * 3f : Vector3.zero;
            velocity.y = 0f;
            controller.Move((dashDirection * currentDashSpeed + boostVelocity + stick) * dt);

            dashTimer -= dt;
            if (dashTimer <= 0f)
                EndDash();
        }
        else
        {
            controller.Move((runVelocity + boostVelocity + velocity) * dt);

            if (velocity.y > 0f && (controller.collisionFlags & CollisionFlags.Above) != 0)
                velocity.y = 0f;
        }

        boostVelocity *= Mathf.Exp(-boostDamping * dt);
        if (boostVelocity.sqrMagnitude < 0.01f)
            boostVelocity = Vector3.zero;

        UpdateGrounded();

        float strength = isDashing || isFinishing ? 1f : Mathf.InverseLerp(0.45f, 1f, speedMeter.Level) * 0.7f;
        if (strength > 0f)
            Fx.SpeedLines(strength);
    }

    void UpdateGrounded()
    {
        float fallSpeed = -velocity.y;
        grounded = controller.isGrounded && !isFinishing;

        if (grounded)
        {
            lastGroundedTime = Time.time;

            if (!wasGrounded && fallSpeed > 5f)
            {
                Sfx.Play(SoundId.Land, Mathf.InverseLerp(4f, 22f, fallSpeed));
                Fx.Punch(-Mathf.Lerp(1f, 5f, Mathf.InverseLerp(5f, 25f, fallSpeed)), 0.2f);
            }
        }

        wasGrounded = grounded;
    }

    // Une poussée s'arrête contre un mur au lieu de glisser dessus indéfiniment.
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.normal.y > 0.6f)
            return;

        float into = Vector3.Dot(boostVelocity, hit.normal);
        if (into < 0f)
            boostVelocity -= hit.normal * into;

        if (isDashing && Vector3.Dot(dashDirection, hit.normal) < -0.85f)
            dashTimer = Mathf.Min(dashTimer, 0.03f);
    }

    // ---------- Regard et course ----------

    void Look()
    {
        Vector2 delta = Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
        float sensitivity = MouseDeltaScale * mouseSensitivity * GameSettings.Current.sensitivity;

        xRotation = Mathf.Clamp(xRotation - delta.y * sensitivity, -90f, 90f);

        cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        transform.Rotate(Vector3.up * (delta.x * sensitivity));
    }

    void Run()
    {
        float x = (GameInput.Held(GameAction.Right) ? 1f : 0f) - (GameInput.Held(GameAction.Left) ? 1f : 0f);
        float z = (GameInput.Held(GameAction.Forward) ? 1f : 0f) - (GameInput.Held(GameAction.Back) ? 1f : 0f);

        // Limité à 1 : courir en diagonale ne va pas plus vite.
        WishDirection = Vector3.ClampMagnitude(transform.right * x + transform.forward * z, 1f);

        float speed = moveSpeed * (hold != null ? hold.SpeedFactor : 1f);
        float acceleration = grounded ? groundAcceleration : airAcceleration;
        runVelocity = Vector3.MoveTowards(runVelocity, WishDirection * speed, acceleration * Time.deltaTime);
    }

    void Gravity()
    {
        if (grounded && velocity.y < 0f)
            velocity.y = -2f;

        if (hangTimer > 0f && velocity.y <= 0f)
        {
            hangTimer -= Time.deltaTime;
            velocity.y = 0f;
            return;
        }

        velocity.y += gravity * Time.deltaTime;
    }

    // ---------- Saut ----------

    void Jump()
    {
        bool pressed = GameInput.Down(GameAction.Jump);
        bool canJump = Time.time - lastGroundedTime <= coyoteTime && Time.time - lastJumpTime > 0.2f;

        if (canJump && (pressed || Time.time < jumpBufferedUntil))
        {
            GroundJump();
            return;
        }

        if (pressed && !isFinishing)
            AirJump();
    }

    void GroundJump()
    {
        KeepDashMomentum();
        velocity.y = SpeedForHeight(jumpForce);
        lastJumpTime = Time.time;
        jumpBufferedUntil = -1f;
        lastGroundedTime = -1f;
        Sfx.Play(SoundId.Jump);
    }

    void AirJump()
    {
        BeatResult result = RhythmManager.Instance.CheckTiming(out int beat);

        if (result == BeatResult.Miss || beat == lastAirJumpBeat)
        {
            // Trop tôt avant le sol : le saut partira à l'atterrissage. Sinon, c'était hors rythme.
            jumpBufferedUntil = Time.time + jumpBuffer;
            if (!Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, 1.6f, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore))
                Sfx.Play(SoundId.Refused, 0.7f);
            return;
        }

        bool perfect = result == BeatResult.Perfect;
        lastAirJumpBeat = beat;
        lastJumpTime = Time.time;
        KeepDashMomentum();

        velocity.y = SpeedForHeight(perfect ? airJumpPerfectHeight : airJumpGoodHeight);

        Color color = perfect ? NeonStyle.Perfect : NeonStyle.Good;
        Sfx.Play(perfect ? SoundId.AirJumpPerfect : SoundId.AirJumpGood);
        Fx.Ring(transform.position, Vector3.up, color, 0.4f, perfect ? 4.5f : 2.5f, 0.35f);
        Fx.Sparks(transform.position, Vector3.down, color, perfect ? 22 : 10, 7f);
        Fx.Punch(perfect ? 8f : 4f, 0.3f);
    }

    // Sauter en plein dash garde une partie de l'élan : c'est la façon la plus rapide de traverser l'arène.
    void KeepDashMomentum()
    {
        if (!isDashing)
            return;

        Push(dashDirection * (currentDashSpeed * 0.55f), 1.6f);
        EndDash();
    }

    float SpeedForHeight(float height)
    {
        return Mathf.Sqrt(2f * -gravity * Mathf.Max(0.1f, height));
    }

    // ---------- Poussées venues du décor ----------

    /// <summary>Propulse vers le haut (jump pads, souffle d'une explosion).</summary>
    public void Launch(float force)
    {
        if (isFinishing)
            return;

        velocity.y = force;
        hangTimer = 0f;
        lastGroundedTime = -1f;
        lastJumpTime = Time.time;
        KeepDashMomentum();
    }

    /// <summary>Propulse à l'horizontale (wall boosts).</summary>
    /// <param name="damping">Freinage : 5 = la poussée s'éteint en une demi-seconde environ.</param>
    public void LaunchHorizontal(Vector3 direction, float force, float damping)
    {
        boostVelocity = direction * force;
        boostDamping = Mathf.Max(0.1f, damping);
    }

    /// <summary>Ajoute une poussée à celle en cours.</summary>
    public void Push(Vector3 push, float damping)
    {
        boostVelocity += push;
        boostDamping = damping;
    }

    /// <summary>Emporte le joueur : à appeler à chaque image tant qu'il est sur un sol accélérateur. L'élan est gardé ensuite.</summary>
    public void Carry(Vector3 carryVelocity)
    {
        boostVelocity = Vector3.MoveTowards(boostVelocity, carryVelocity, 180f * Time.deltaTime);
        boostDamping = 1.8f;
    }

    /// <summary>La gravité attend un court instant (wall dash le long d'un mur).</summary>
    public void Hang(float seconds)
    {
        hangTimer = seconds;
    }

    // ---------- Dash ----------

    void Dash()
    {
        bool ready = Time.time >= dashReadyTime;
        if (ready && !dashReadyAnnounced)
        {
            dashReadyAnnounced = true;
            Sfx.Play(SoundId.DashReady);
        }

        if (isFinishing || !GameInput.Down(GameAction.Dash))
            return;

        BeatResult result = ready || beatIgnoresCooldown
            ? RhythmManager.Instance.TryHit(BeatAction.Dash)
            : BeatResult.Miss;

        if (!ready && result == BeatResult.Miss)
        {
            Sfx.Play(SoundId.Refused);
            return;
        }

        StartDash(result);
    }

    void StartDash(BeatResult result)
    {
        bool perfect = result == BeatResult.Perfect;

        dashDirection = WishDirection.sqrMagnitude > 0.01f ? WishDirection.normalized : transform.forward;
        currentDashSpeed = perfect ? dashSpeed * dashPerfectBoost : dashSpeed;
        dashResult = result;
        dashTimer = dashDuration;
        dashHits.Clear();
        dashKills = 0;
        dashFromGround = grounded;
        isDashing = true;

        switch (result)
        {
            case BeatResult.Perfect: SetDashCooldown(0f); break;
            case BeatResult.Good: SetDashCooldown(dashCooldownGood); break;
            default: SetDashCooldown(dashCooldown); break;
        }

        Color color = GameSettings.ColorOf(BeatAction.Dash);
        float side = Vector3.Dot(dashDirection, transform.right);
        Fx.Tilt(side * -5f, 0.3f);

        switch (result)
        {
            case BeatResult.Perfect:
                Sfx.Play(SoundId.DashPerfect);
                Fx.Punch(16f, 0.35f);
                Fx.ScreenFlash(color, 0.22f, 0.25f);
                Fx.Ring(Center, dashDirection, color, 0.6f, 4f, 0.35f);
                Fx.Sparks(Center, -dashDirection, color, 26, 12f);
                break;
            case BeatResult.Good:
                Sfx.Play(SoundId.DashGood);
                Fx.Punch(11f, 0.3f);
                Fx.ScreenFlash(color, 0.12f, 0.2f);
                Fx.Sparks(Center, -dashDirection, color, 12, 9f);
                break;
            default:
                Sfx.Play(SoundId.DashOff);
                Fx.Punch(6f, 0.25f);
                break;
        }
    }

    /// <summary>Recharge le dash (0 = tout de suite).</summary>
    public void SetDashCooldown(float seconds)
    {
        dashCooldownLength = Mathf.Max(0.01f, seconds);
        dashReadyTime = Time.time + seconds;
        dashReadyAnnounced = seconds < 0.4f;
    }

    void EndDash()
    {
        isDashing = false;
        // On sort du dash en courant, pas à l'arrêt.
        runVelocity = dashDirection * moveSpeed;

        if (dashKills >= 2 && ScoreManager.Instance != null)
            ScoreManager.Instance.AddBonus(25 * (dashKills - 1), "BROCHETTE ×" + dashKills);
    }

    // Les fruits traversés : tranchés si on est en rythme, sinon juste bousculés.
    void DashHits()
    {
        if (!isDashing)
            return;

        Vector3 bottom = transform.position + Vector3.up * 0.5f;
        Vector3 top = transform.position + Vector3.up * 2.5f;
        Vector3 back = -dashDirection * (currentDashSpeed * Time.deltaTime * 0.5f);
        int count = Physics.OverlapCapsuleNonAlloc(bottom + back, top + back, dashHitRadius, Overlaps, fruitLayer, QueryTriggerInteraction.Collide);

        for (int i = 0; i < count; i++)
        {
            FruitEnemy fruit = Overlaps[i].GetComponentInParent<FruitEnemy>();
            if (fruit == null)
            {
                // Projectile ennemi : le dash le balaie.
                IShootable other = Overlaps[i].GetComponentInParent<IShootable>();
                if (other != null)
                    other.OnShot(Overlaps[i].transform.position, dashDirection);
                continue;
            }

            if (!fruit.IsAlive || !dashHits.Add(fruit))
                continue;

            if (dashResult == BeatResult.Miss)
            {
                fruit.Knock(dashDirection * dashKnockSpeed + Vector3.up * 6f);
                Sfx.PlayAt(SoundId.Bounce, fruit.Center);
                Fx.Shake(0.25f, 0.15f);
                continue;
            }

            dashKills++;
            Vector3 center = fruit.Center;
            fruit.Kill(dashDirection, KillCause.Dash);
            Fx.Lightning(Center, center, GameSettings.ColorOf(BeatAction.Dash), 0.2f, 0.18f);
            Sfx.PlayAt(dashResult == BeatResult.Perfect ? SoundId.KillPerfect : SoundId.KillGood, center);
            Fx.Shake(0.4f, 0.15f);
            Fx.HitStop(0.035f);
        }
    }

    // ---------- Finisher ----------

    void Finisher()
    {
        if (isFinishing)
        {
            FinisherTarget = null;
            return;
        }

        FinisherTarget = FruitQuery.BestTarget(cameraTransform.position, cameraTransform.forward, finishRange, finishAimAngle);

        if (!GameInput.Down(GameAction.Finisher))
            return;

        BeatResult result = RhythmManager.Instance.TryHit(BeatAction.Finisher);

        if (result == BeatResult.Miss)
        {
            Sfx.Play(SoundId.Refused);
            Fx.Shake(0.12f, 0.12f);
            return;
        }

        StartFinisher(result);
    }

    void StartFinisher(BeatResult result)
    {
        if (isDashing)
            EndDash();

        finishResult = result;
        finishTarget = FinisherTarget;
        finishStart = lastBoltPoint = Center;
        finishPoint = finishTarget != null
            ? finishTarget.Center
            : Center + cameraTransform.forward * finishFreeDistance;

        float distance = Vector3.Distance(finishStart, finishPoint);
        currentFinishSpeed = Mathf.Max(finishSpeed, distance / Mathf.Max(0.05f, finishDuration));
        finishTimer = distance / currentFinishSpeed + 0.12f;

        isFinishing = true;
        velocity = boostVelocity = Vector3.zero;
        hangTimer = 0f;

        Color color = GameSettings.ColorOf(BeatAction.Finisher);
        Sfx.Play(SoundId.FinisherStart);
        Fx.Punch(24f, 0.4f);
        Fx.Lightning(finishStart, finishPoint, color, 0.55f, 0.35f);
        Fx.Flash(finishStart, color, 14f, 10f, 0.2f);
        if (finishTarget != null)
            Fx.Lightning(finishStart + Vector3.up, finishPoint + Vector3.up * 1.5f, Color.white, 0.18f, 0.25f);
    }

    void FinisherMovement(float dt)
    {
        // La cible peut bouger pendant la ruée : on la suit.
        if (finishTarget != null && finishTarget.IsAlive)
            finishPoint = finishTarget.Center;

        Vector3 toPoint = finishPoint - Center;
        float distance = toPoint.magnitude;
        // On s'arrête juste devant le fruit, pas dedans.
        float stop = finishTarget != null ? 1.8f : 0.2f;
        float step = currentFinishSpeed * dt;

        if (distance > stop)
        {
            Vector3 before = transform.position;
            controller.Move(toPoint / distance * Mathf.Min(step, distance - stop));

            // Un obstacle barre la route (bord de plateforme...) : la foudre finit le trajet sans nous.
            if ((transform.position - before).sqrMagnitude < 0.0001f)
                finishTimer = 0f;

            // Traînée d'éclairs derrière le joueur.
            if ((Center - lastBoltPoint).sqrMagnitude > 25f)
            {
                Fx.Lightning(lastBoltPoint, Center, GameSettings.ColorOf(BeatAction.Finisher), 0.3f, 0.3f);
                lastBoltPoint = Center;
            }
        }

        finishTimer -= dt;
        if (finishTimer <= 0f || distance - step <= stop)
            EndFinisher();
    }

    void EndFinisher()
    {
        isFinishing = false;
        untouchableUntil = Time.time + 0.25f;

        bool perfect = finishResult == BeatResult.Perfect;
        Color color = GameSettings.ColorOf(BeatAction.Finisher);
        Vector3 direction = (finishPoint - finishStart).normalized;

        if (finishTarget != null && finishTarget.IsAlive)
        {
            Vector3 center = finishTarget.Center;
            Fx.Lightning(Center, center, color, 0.5f, 0.25f);
            finishTarget.Kill(direction, KillCause.Finisher);

            Fx.Lightning(center + Vector3.up * 28f, center, color, perfect ? 1.1f : 0.6f, 0.3f);
            Fx.Sparks(center, -direction, color, perfect ? 40 : 20, 14f);
            Fx.Shake(perfect ? 0.9f : 0.6f, 0.3f);
            Fx.HitStop(perfect ? 0.1f : 0.06f);
            Fx.ScreenFlash(color, perfect ? 0.35f : 0.2f, 0.3f);

            if (perfect)
            {
                Fx.Ring(center, Vector3.up, color, 1f, finishPerfectRadius, 0.45f);
                FruitQuery.KnockInSphere(center, finishPerfectRadius, 18f);
            }

            velocity.y = finishHop;
        }
        else
        {
            Fx.Shake(0.3f, 0.2f);
            velocity.y = finishHop * 0.4f;
        }

        Sfx.Play(perfect ? SoundId.FinisherPerfect : SoundId.FinisherGood);

        // On garde un peu d'élan vers l'avant.
        Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
        Push(flat * 9f, 2.5f);
        finishTarget = null;
        lastGroundedTime = -1f;
    }

    // ---------- Chute hors de l'arène ----------

    // Retient régulièrement un endroit sûr : au sol, avec du sol tout autour.
    void RememberSafeGround()
    {
        if (!grounded || Time.time < nextSafeCheck)
            return;

        nextSafeCheck = Time.time + 0.25f;
        Vector3 origin = transform.position + Vector3.up * 0.5f;

        for (int i = 0; i < 4; i++)
        {
            Vector3 offset = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 1.2f;
            if (!Physics.Raycast(origin + offset, Vector3.down, 1.2f, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore))
                return;
        }

        safePosition = transform.position;
    }

    void FellOut()
    {
        Fx.ScreenFlash(NeonStyle.Danger, 0.5f, 0.5f);
        Sfx.Play(SoundId.Hurt);

        PlayerHealth health = GetComponent<PlayerHealth>();
        bool dead = health != null && health.TakeDamage(fallDamage);

        Teleport(safePosition + Vector3.up * 0.3f);
        untouchableUntil = Time.time + 1.5f;

        if (!dead)
        {
            Fx.Ring(transform.position, Vector3.up, NeonStyle.Cyan, 0.5f, 5f, 0.5f);
            Fx.Lightning(transform.position + Vector3.up * 25f, transform.position, NeonStyle.Cyan, 0.5f, 0.3f);
        }
    }
}
