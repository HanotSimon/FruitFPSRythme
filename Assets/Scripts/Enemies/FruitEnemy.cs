using UnityEngine;

/// <summary>
/// "Auto" = le comportement dépend du fruit (voir ApplyAutoProfile). Les autres valeurs forcent un type.
/// </summary>
public enum EnemyArchetype
{
    Auto,
    Thrower,   // garde ses distances et lance des projectiles lents
    Charger,   // rugit sur place puis fonce en ligne droite, tout étourdi après
    Hopper,    // s'accroupit puis saute sur une zone marquée au sol
    Turret     // immobile, tire un éventail de projectiles
}

/// <summary>
/// Cerveau d'un fruit ennemi. Ajouté automatiquement par le SpawnPoint si le prefab ne l'a pas.
///
/// Règles de "jeu pas frustrant" :
///  - chaque attaque est annoncée (orbe qui grossit, couloir ou cercle rouge au sol) pendant ~1 seconde
///  - les ennemis marchent bien plus lentement que le joueur
///  - l'EnemyDirector limite les attaques simultanées et impose des trêves
///  - toucher le joueur ne fait que l'éclabousser (voir PlayerSplat), puis le fruit fait une danse de victoire
///    pendant laquelle il est sans défense
///  - après une charge ou un saut, l'ennemi est étourdi/vulnérable
///
/// Un fruit peut aussi être projeté (<see cref="Knock"/>) ou explosif (<see cref="MakeExplosive"/>).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class FruitEnemy : MonoBehaviour, IShootable
{
    // Knocked = projeté (voir FruitBounce), Rising = il se remet debout.
    enum State { Spawning, Chasing, Windup, Attacking, Recovering, Dancing, Knocked, Rising, Dead }

    [Header("Comportement")]
    [SerializeField] private EnemyArchetype archetype = EnemyArchetype.Auto;
    [SerializeField] private float moveSpeed = 2.4f;
    [SerializeField] private float turnSpeed = 420f;
    [Tooltip("À régler si le modèle ne regarde pas dans l'axe Z du prefab.")]
    [SerializeField] private float modelYawOffset = 0f;

    [Header("Rythme d'attaque")]
    [Tooltip("Pendant ce temps après l'apparition, l'ennemi n'attaque pas.")]
    [SerializeField] private float spawnGrace = 1.5f;
    [SerializeField] private float cooldownMin = 2.5f;
    [SerializeField] private float cooldownMax = 4.5f;
    [Tooltip("Durée de l'annonce visuelle avant l'attaque.")]
    [SerializeField] private float windupTime = 1.0f;
    [Tooltip("Durée de la danse de victoire après avoir touché le joueur.")]
    [SerializeField] private float danceTime = 1.5f;

    [Header("Lanceur / Tourelle")]
    [SerializeField] private float preferredMinDistance = 6f;
    [SerializeField] private float preferredMaxDistance = 11f;
    [SerializeField] private float throwMinRange = 4f;
    [SerializeField] private float throwMaxRange = 16f;
    [SerializeField] private float projectileSpeed = 9f;
    [SerializeField] private float projectileSize = 0.45f;
    [SerializeField] private float recoverAfterThrow = 0.8f;

    [Header("Fonceur")]
    [SerializeField] private float chargeMinRange = 4f;
    [SerializeField] private float chargeMaxRange = 13f;
    [SerializeField] private float chargeSpeed = 13f;
    [SerializeField] private float chargeMaxDuration = 0.75f;
    [SerializeField] private float dizzyTime = 1.6f;

    [Header("Sauteur")]
    [SerializeField] private float hopMinRange = 3f;
    [SerializeField] private float hopMaxRange = 10f;
    [SerializeField] private float hopVelocity = 7f;
    [SerializeField] private float slamRadius = 2.4f;
    [SerializeField] private float hopRecoverTime = 1.1f;

    [Header("Contact")]
    [SerializeField] private float hitRadius = 0.7f;

    [Header("Jus (auto selon le fruit si laissé à zéro)")]
    [SerializeField] private Color juiceColor = new Color(0f, 0f, 0f, 0f);
    [SerializeField] private Color fleshColor = new Color(0f, 0f, 0f, 0f);
    [SerializeField] private Color projectileColor = new Color(0f, 0f, 0f, 0f);

    [Header("Sons (optionnels)")]
    [SerializeField] private AudioClip throwClip;
    [SerializeField] private AudioClip splatClip;

    static readonly Color DangerColor = new Color(1f, 0.28f, 0.08f);

    Rigidbody rb;
    Collider col;
    Animator animator;
    Vector3 baseScale;
    string rigPrefix;

    State state = State.Spawning;
    float stateTime;
    float spawnAge;
    float pulse;
    float windupProgress;
    float nextAttackTime;
    float recoverDuration;

    Vector3 facing = Vector3.forward;
    Vector3 desiredVelocity;
    bool controlHorizontal = true;
    bool grounded;

    float strafeSign;
    float strafeFlipTime;

    // Attaque en cours
    GameObject telegraph;
    Vector3 lockedDirection;
    bool locked;
    Vector3 chargeStart;
    Vector3 hopTarget;

    int currentAnimHash;
    bool loopCurrentAnim;

    // Projection
    FruitBounce bounce;
    RigidbodyConstraints walkConstraints;
    Vector3 lastSafeFeet;
    bool hasSafeFeet;
    Vector3 riseFrom;
    Vector3 riseTo;
    Quaternion riseFromRotation;
    Quaternion riseToRotation;
    float lastBowl = -10f;

    // Explosion
    ExplosiveFruit explosive;
    ChainReaction.Chain chain;      // la réaction qui l'a touché (null = il est mort tout seul)
    int chainDepth;

    // Arrivée et danse
    bool droppingIn;
    Vector3 dropPoint;
    Transform rig;
    Vector3 rigPosition;
    Quaternion rigRotation;
    float lean;
    float leanTarget;
    float hopTime = 1f;
    float lastBeatTime = -10f;

    static int created;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        created = 0;
        Killed = null;
    }

    // ---------- Cycle de vie ----------

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        animator = GetComponentInChildren<Animator>();
        baseScale = transform.localScale;
        Number = ++created;
        Size = FruitSpace.Size.Of(gameObject);
        Skin = GetComponentInChildren<SkinnedMeshRenderer>();

        // L'ancien mouvement "Perlin" est remplacé par l'IA.
        FruitMovement legacy = GetComponent<FruitMovement>();
        if (legacy != null)
        {
            legacy.enabled = false;
            Destroy(legacy);
        }

        ApplyAutoProfile();

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.mass = 3f;
        rb.linearDamping = 0f;
        rb.interpolation = RigidbodyInterpolation.None;
        rb.constraints = archetype == EnemyArchetype.Turret
            ? RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation
            : RigidbodyConstraints.FreezeRotation;
        walkConstraints = rb.constraints;
        // Deux fruits qui se chevauchent s'écartent doucement au lieu d'être éjectés.
        rb.maxDepenetrationVelocity = 4f;

        bounce = GetComponent<FruitBounce>();
        if (bounce == null)
            bounce = gameObject.AddComponent<FruitBounce>();

        if (animator != null)
        {
            animator.enabled = true;
            animator.applyRootMotion = false;
            rigPrefix = CleanName() + "Rig|";
        }

        rig = transform.Find(CleanName() + "Rig");
        if (rig != null)
        {
            rigPosition = rig.localPosition;
            rigRotation = rig.localRotation;
        }

        strafeSign = Random.value < 0.5f ? -1f : 1f;
        strafeFlipTime = Time.time + Random.Range(1f, 3f);
        facing = transform.forward;

        EnemyDirector.Register(this);
    }

    void Start()
    {
        IgnorePlayer();

        if (RhythmManager.Instance != null)
            RhythmManager.Instance.OnBeatReached += OnBeat;

        Play("Fall", false);
    }

    /// <summary>
    /// Les ennemis ne bloquent pas le joueur. Entre eux ils se cognent, mais se contournent en marchant (Separation).
    /// À refaire quand le joueur est téléporté : Unity oublie l'exception dès qu'on coupe un collider.
    /// </summary>
    public void IgnorePlayer()
    {
        PlayerSplat player = PlayerSplat.Get();
        if (col != null && player != null && player.Character != null)
            Physics.IgnoreCollision(col, player.Character);
    }

    void OnDestroy()
    {
        if (RhythmManager.Instance != null)
            RhythmManager.Instance.OnBeatReached -= OnBeat;

        EnemyDirector.Unregister(this);
        ClearTelegraph();
    }

    void OnBeat(BeatEvent beat)
    {
        if (state == State.Dead || state == State.Spawning || IsTumbling)
            return;

        // Tout le monde "pulse" sur les beats : le niveau a l'air de danser avec la musique.
        pulse = Mathf.Max(pulse, state == State.Windup ? 0.4f : 1f);

        // Et se balance, un coup à gauche, un coup à droite. Pas pendant une attaque : son annonce doit rester lisible.
        if (state == State.Chasing || state == State.Recovering)
        {
            leanTarget = leanTarget > 0f ? -1f : leanTarget < 0f ? 1f : (Number % 2 == 0 ? 1f : -1f);
            hopTime = 0f;
            lastBeatTime = Time.time;
        }
    }

    // ---------- Boucle principale ----------

    void Update()
    {
        if (state == State.Dead)
            return;

        if (transform.position.y < EnemyDirector.KillHeight)
        {
            Kill(Vector3.down, KillCause.Fall);
            return;
        }

        float dt = Time.deltaTime;
        stateTime += dt;

        desiredVelocity = Vector3.zero;
        controlHorizontal = true;

        switch (state)
        {
            case State.Spawning: UpdateSpawning(); break;
            case State.Chasing: UpdateChasing(); break;
            case State.Windup: UpdateWindup(); break;
            case State.Attacking: UpdateAttacking(); break;
            case State.Recovering: UpdateRecovering(); break;
            case State.Dancing: UpdateDancing(); break;
            case State.Knocked: controlHorizontal = false; break;       // la physique s'en occupe
            case State.Rising: controlHorizontal = false; UpdateRising(); break;
        }

        if (!IsTumbling)
            UpdateFacing(dt);
        UpdateVisuals(dt);
        KeepAnimationLooping();
    }

    void FixedUpdate()
    {
        if (state == State.Dead)
            return;

        if (IsTumbling)
        {
            grounded = false;
            return;
        }

        grounded = CheckGrounded();

        if (grounded && state == State.Chasing)
        {
            lastSafeFeet = transform.position;
            hasSafeFeet = true;
        }

        if (state == State.Attacking && archetype == EnemyArchetype.Charger)
            Bowl();

        if (!controlHorizontal)
            return;

        Vector3 v = rb.linearVelocity;
        Vector3 horizontal = new Vector3(v.x, 0f, v.z);
        float accel = state == State.Attacking ? 80f : 25f;
        horizontal = Vector3.MoveTowards(horizontal, desiredVelocity, accel * Time.fixedDeltaTime);
        rb.linearVelocity = new Vector3(horizontal.x, v.y, horizontal.z);
    }

    // ---------- États ----------

    void UpdateSpawning()
    {
        controlHorizontal = false;

        if ((stateTime > 0.3f && grounded) || stateTime > 4f)
        {
            nextAttackTime = Time.time + spawnGrace + Random.Range(0f, 1f);
            pulse = 1.6f; // petit "splotch" à l'atterrissage
            if (droppingIn)
                LandingEffect();
            EnterState(State.Chasing);
        }
    }

    void UpdateChasing()
    {
        PlayerSplat player = PlayerSplat.Get();
        if (player == null)
        {
            Play("Idle");
            return;
        }

        Vector3 to = FlatDelta(player.Center);
        float dist = to.magnitude;
        Vector3 dir = dist > 0.01f ? to / dist : transform.forward;
        facing = dir;

        Vector3 move = Vector3.zero;
        switch (archetype)
        {
            case EnemyArchetype.Thrower:
                if (dist > preferredMaxDistance) move = dir;
                else if (dist < preferredMinDistance) move = -dir * 0.8f; // recule, ne court jamais
                else move = Strafe(dir) * 0.6f;
                break;

            case EnemyArchetype.Charger:
                move = dist > chargeMaxRange * 0.75f ? dir : Strafe(dir) * 0.5f;
                break;

            case EnemyArchetype.Hopper:
                move = dist > hopMinRange + 2f ? dir : -dir * 0.3f;
                break;
        }

        if (archetype != EnemyArchetype.Turret)
            move += Separation() * 1.2f;

        if (move.sqrMagnitude > 1f)
            move.Normalize();

        move = AvoidWalls(move);
        if (move.sqrMagnitude > 0.01f && grounded && !GroundAhead(move.normalized))
            move = Vector3.zero;
        desiredVelocity = move * moveSpeed;

        Play(move.sqrMagnitude > 0.04f ? "Walk" : "Idle");

        if (Time.time >= nextAttackTime && InAttackRange(dist) && HasLineOfSight() && EnemyDirector.TryBeginAttack(this))
            BeginWindup();
    }

    void BeginWindup()
    {
        EnterState(State.Windup);
        windupProgress = 0f;
        locked = false;

        PlayerSplat player = PlayerSplat.Get();
        Vector3 to = player != null ? FlatDelta(player.Center) : transform.forward;
        lockedDirection = to.sqrMagnitude > 0.001f ? to.normalized : transform.forward;
        facing = lockedDirection;

        switch (archetype)
        {
            case EnemyArchetype.Thrower:
            case EnemyArchetype.Turret:
                telegraph = JuiceFx.CreateVisual(JuiceFx.Shape.Sphere, Color.Lerp(projectileColor, Color.white, 0.25f), Vector3.one * 0.05f);
                Play("Idle");
                break;

            case EnemyArchetype.Charger:
                float length = chargeSpeed * chargeMaxDuration;
                telegraph = JuiceFx.CreateVisual(JuiceFx.Shape.Cube, DangerColor, new Vector3(LaneWidth, 0.04f, length));
                Play("Run", true, 1.7f); // il court sur place, comme un taureau de dessin animé
                break;

            case EnemyArchetype.Hopper:
                hopTarget = ClampHopTarget(player != null ? player.Center : transform.position);
                telegraph = JuiceFx.CreateVisual(JuiceFx.Shape.Sphere, DangerColor, new Vector3(slamRadius * 2f, 0.04f, slamRadius * 2f));
                Play("Idle");
                break;
        }
    }

    void UpdateWindup()
    {
        windupProgress = Mathf.Clamp01(stateTime / windupTime);
        PlayerSplat player = PlayerSplat.Get();

        switch (archetype)
        {
            case EnemyArchetype.Thrower:
            case EnemyArchetype.Turret:
                if (player != null)
                    facing = FlatDelta(player.Center);

                if (telegraph != null)
                {
                    float orb = Mathf.Lerp(0.08f, projectileSize, windupProgress) * (1f + 0.12f * Mathf.Sin(Time.time * 30f));
                    telegraph.transform.position = Muzzle();
                    telegraph.transform.localScale = Vector3.one * orb;
                }
                break;

            case EnemyArchetype.Charger:
                // Il vise pendant les premiers 70 % puis s'engage : on a le temps de se décaler.
                if (!locked && player != null)
                {
                    Vector3 to = FlatDelta(player.Center);
                    if (to.sqrMagnitude > 0.001f)
                        lockedDirection = to.normalized;

                    if (windupProgress >= 0.7f)
                        locked = true;
                }

                facing = lockedDirection;

                if (telegraph != null)
                {
                    float length = chargeSpeed * chargeMaxDuration;
                    Vector3 origin = transform.position + Vector3.up * 0.05f;
                    telegraph.transform.SetPositionAndRotation(origin + lockedDirection * (length * 0.5f), Quaternion.LookRotation(lockedDirection));

                    if (locked)
                        JuiceFx.SetColor(telegraph.GetComponent<MeshRenderer>(), Mathf.Sin(Time.time * 45f) > 0f ? DangerColor : Color.white);
                }
                break;

            case EnemyArchetype.Hopper:
                if (windupProgress < 0.55f && player != null)
                    hopTarget = ClampHopTarget(player.Center);
                else
                    locked = true;

                if (player != null)
                    facing = FlatDelta(hopTarget);

                if (telegraph != null)
                {
                    telegraph.transform.position = new Vector3(hopTarget.x, GroundHeight(hopTarget) + 0.04f, hopTarget.z);

                    if (locked)
                        JuiceFx.SetColor(telegraph.GetComponent<MeshRenderer>(), Mathf.Sin(Time.time * 45f) > 0f ? DangerColor : Color.white);
                }
                break;
        }

        if (stateTime >= windupTime)
            BeginAttack();
    }

    void BeginAttack()
    {
        ClearTelegraph();

        switch (archetype)
        {
            case EnemyArchetype.Thrower:
                FireProjectiles(1, 0f);
                BeginRecovering(recoverAfterThrow, "RunSideAttack", false);
                break;

            case EnemyArchetype.Turret:
                FireProjectiles(3, 16f);
                BeginRecovering(recoverAfterThrow, "RunSideAttack", false);
                break;

            case EnemyArchetype.Charger:
                EnterState(State.Attacking);
                chargeStart = transform.position;
                Play("Run", true, 1.4f);
                break;

            case EnemyArchetype.Hopper:
                EnterState(State.Attacking);
                Hop();
                break;
        }
    }

    void UpdateAttacking()
    {
        if (archetype == EnemyArchetype.Charger)
        {
            desiredVelocity = lockedDirection * chargeSpeed;
            facing = lockedDirection;

            PlayerSplat player = PlayerSplat.Get();
            if (player != null && TouchingPlayer(player) && player.TrySplat(transform.position, juiceColor))
            {
                Taunt();
                return;
            }

            Vector3 v = rb.linearVelocity;
            float flatSpeed = new Vector3(v.x, 0f, v.z).magnitude;
            float traveled = FlatDelta(chargeStart).magnitude;
            float maxDistance = chargeSpeed * chargeMaxDuration;

            // Au bord du vide, il freine des quatre fers.
            if (grounded && !GroundAhead(lockedDirection))
            {
                rb.linearVelocity = new Vector3(0f, v.y, 0f);
                BeginRecovering(dizzyTime, "RunDrunk", true);
                return;
            }

            // Ralenti par un fruit qu'il vient de bousculer : ce n'est pas un mur.
            bool bowling = Time.time - lastBowl < 0.35f;

            if (stateTime > 0.35f && flatSpeed < chargeSpeed * 0.35f && !bowling)
            {
                // Dans le mur ! Splotch comique.
                pulse = 2f;
                JuiceFx.Puff(BodyCenter + lockedDirection * 0.5f, Color.Lerp(juiceColor, Color.white, 0.5f), 0.3f, 1.6f, 0.15f);
                BeginRecovering(dizzyTime, "RunDrunk", true);
            }
            else if (stateTime >= chargeMaxDuration || traveled >= maxDistance)
            {
                BeginRecovering(dizzyTime, "RunDrunk", true);
            }
        }
        else if (archetype == EnemyArchetype.Hopper)
        {
            controlHorizontal = false;

            if (stateTime > 0.2f && grounded)
            {
                if (!Slam())
                    BeginRecovering(hopRecoverTime, "Idle", true);
            }
            else if (stateTime > 3f)
            {
                BeginRecovering(hopRecoverTime, "Idle", true);
            }
        }
    }

    void BeginRecovering(float duration, string anim, bool loop)
    {
        EnemyDirector.EndAttack(this);
        recoverDuration = duration;
        EnterState(State.Recovering);
        Play(anim, loop);
    }

    void UpdateRecovering()
    {
        PlayerSplat player = PlayerSplat.Get();
        if (player != null && archetype != EnemyArchetype.Charger)
            facing = FlatDelta(player.Center);

        if (stateTime >= recoverDuration)
        {
            nextAttackTime = Time.time + Random.Range(cooldownMin, cooldownMax);
            EnterState(State.Chasing);
        }
    }

    /// <summary>Le fruit se moque du joueur qu'il vient de toucher. Il est alors sans défense.</summary>
    public void Taunt()
    {
        if (state == State.Dead || state == State.Spawning || IsTumbling)
            return;

        ClearTelegraph();
        EnemyDirector.EndAttack(this);
        pulse = 1.5f;
        EnterState(State.Dancing);
        Play("WinnerDance");
    }

    void UpdateDancing()
    {
        if (stateTime >= danceTime)
        {
            nextAttackTime = Time.time + Random.Range(cooldownMin, cooldownMax);
            EnterState(State.Chasing);
        }
    }

    // ---------- Attaques ----------

    void FireProjectiles(int count, float spreadDegrees)
    {
        PlayerSplat player = PlayerSplat.Get();
        Vector3 origin = Muzzle();
        Vector3 aim = (player != null ? player.Center : origin + facing) - origin;
        aim.Normalize();

        for (int i = 0; i < count; i++)
        {
            float angle = count == 1 ? 0f : Mathf.Lerp(-spreadDegrees, spreadDegrees, i / (count - 1f));
            Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * aim;
            EnemyProjectile.Spawn(this, origin, dir, projectileSpeed, projectileSize, projectileColor);
        }

        JuiceFx.Puff(origin, Color.Lerp(projectileColor, Color.white, 0.4f), 0.2f, 0.8f, 0.1f);
        pulse = 1.4f;

        if (throwClip != null)
            AudioSource.PlayClipAtPoint(throwClip, origin);
    }

    void Hop()
    {
        Vector3 delta = hopTarget - transform.position;
        delta.y = 0f;
        float dist = Mathf.Min(delta.magnitude, hopMaxRange);
        Vector3 dir = delta.sqrMagnitude > 0.001f ? delta.normalized : transform.forward;

        float airTime = HopAirTime;
        Vector3 horizontal = dir * (dist / airTime);

        facing = dir;
        // Sans ça, la physique freinerait le saut avant l'image suivante : il retomberait à côté du cercle annoncé.
        controlHorizontal = false;
        rb.linearVelocity = new Vector3(horizontal.x, hopVelocity, horizontal.z);
        Play("JumpSpinAround", false);
    }

    /// <summary>Atterrissage du sauteur. Renvoie true si le joueur a été touché (alors le fruit danse).</summary>
    bool Slam()
    {
        Vector3 p = transform.position;
        JuiceFx.Puff(p + Vector3.up * 0.05f, Color.Lerp(juiceColor, Color.white, 0.4f), 0.5f, slamRadius * 2f, 0.28f, true);
        JuiceFx.GroundSplat(p + Vector3.up * 0.5f, juiceColor, slamRadius * 0.8f);
        pulse = 2f;
        ShakeNeighbours(p);

        PlayerSplat player = PlayerSplat.Get();
        if (player == null)
            return false;

        Vector3 d = player.Center - p;
        d.y = 0f;

        // Il suffit de sauter pour éviter l'onde de choc.
        bool inZone = d.magnitude < slamRadius && player.FootY < p.y + 0.7f;
        if (inZone && player.TrySplat(p, juiceColor))
        {
            Taunt();
            return true;
        }

        return false;
    }

    // ---------- Alerte "tu vas être touché" ----------

    float LaneWidth { get { return 2f * (hitRadius + PlayerRadius); } }
    float HopAirTime { get { return 2f * hopVelocity / Mathf.Max(0.1f, Mathf.Abs(Physics.gravity.y)); } }

    const float PlayerRadius = 0.4f;
    const float WarningMargin = 0.2f;

    /// <summary>
    /// Vrai si le joueur se trouve dans la zone d'une attaque qui va le toucher.
    /// timeLeft = secondes avant l'impact (la même zone que celle dessinée au sol, plus une petite marge).
    /// </summary>
    public bool TryGetThreat(PlayerSplat player, out float timeLeft)
    {
        timeLeft = 0f;
        Vector3 p = player.Center;

        if (archetype == EnemyArchetype.Charger && (state == State.Windup || state == State.Attacking))
        {
            Vector3 d = FlatDelta(p);
            float forward = Vector3.Dot(d, lockedDirection);
            float lateral = Mathf.Abs(Vector3.Dot(d, Vector3.Cross(Vector3.up, lockedDirection)));
            float length = chargeSpeed * chargeMaxDuration;

            bool inLane = forward > -0.3f && forward < length + hitRadius
                          && lateral < hitRadius + PlayerRadius + WarningMargin
                          && SameHeight(player);
            if (!inLane)
                return false;

            timeLeft = state == State.Windup
                ? Mathf.Max(0f, windupTime - stateTime) + Mathf.Max(0f, forward) / chargeSpeed
                : Mathf.Max(0f, forward) / chargeSpeed;
            return true;
        }

        if (archetype == EnemyArchetype.Hopper && (state == State.Windup || state == State.Attacking))
        {
            Vector3 d = p - hopTarget;
            d.y = 0f;
            if (d.magnitude > slamRadius + WarningMargin)
                return false;

            timeLeft = state == State.Windup
                ? Mathf.Max(0f, windupTime - stateTime) + HopAirTime
                : Mathf.Max(0f, HopAirTime - stateTime);
            return true;
        }

        return false;
    }

    // ---------- Mort ----------

    /// <summary>Un fruit vient de mourir (le fruit, la cause). Lancé une seule fois par fruit.</summary>
    public static event System.Action<FruitEnemy, KillCause> Killed;

    public bool IsAlive => state != State.Dead;
    public bool IsExplosive => explosive != null;

    public void OnShot(Vector3 point, Vector3 direction)
    {
        Kill(direction, KillCause.Shot);
    }

    /// <summary>Tue le fruit. S'il est explosif, il gonfle un court instant puis explose.</summary>
    public void Kill(Vector3 direction, KillCause cause)
    {
        if (state == State.Dead)
            return;

        EnterState(State.Dead);
        ClearTelegraph();
        EnemyDirector.CountDeath(this);

        if (bounce.Active)
            bounce.End();

        // Le corps ne gêne plus personne : ni les tirs, ni les autres fruits.
        if (col != null)
            col.enabled = false;
        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        rb.isKinematic = true;

        Killed?.Invoke(this, cause);

        if (splatClip != null)
            AudioSource.PlayClipAtPoint(splatClip, Center);

        if (IsExplosive && cause != KillCause.Fall)
        {
            ChainReaction.Ignite(this, explosive, chain, chainDepth, cause);
            return;
        }

        // Selon la cause, le corps disparaît tout de suite ou laisse des restes (fruit grillé).
        FruitDeath.Play(this, direction, cause);
    }

    /// <summary>Touché par l'explosion d'un autre fruit : il rejoint sa réaction en chaîne.</summary>
    public void KillInChain(Vector3 direction, ChainReaction.Chain reaction, int depth)
    {
        chain = reaction;
        chainDepth = depth;
        Kill(direction, KillCause.FruitExplosion);
    }

    // ---------- Fruit explosif ----------

    /// <summary>Transforme ce fruit en fruit explosif : lueur, mèche et cercle au sol.</summary>
    public void MakeExplosive()
    {
        if (explosive == null && IsAlive)
        {
            explosive = gameObject.AddComponent<ExplosiveFruit>();
            explosive.Setup(this);
        }
    }

    // ---------- Projection ----------

    /// <summary>Projeté ou en train de se relever : il ne fait rien d'autre.</summary>
    public bool IsTumbling => state == State.Knocked || state == State.Rising;
    public bool IsKnocked => state == State.Knocked;

    /// <summary>Projette le fruit : il s'envole, rebondit sur les murs et sur les autres fruits.</summary>
    public void Knock(Vector3 velocity)
    {
        if (state == State.Dead)
            return;

        ClearTelegraph();
        EnemyDirector.EndAttack(this);
        droppingIn = false;
        windupProgress = 0f;
        pulse = 0f;
        ApplyScale(0f);
        ResetDance();

        EnterState(State.Knocked);
        currentAnimHash = 0;
        Play("Fall", true, 1.7f);
        bounce.Begin(velocity);
    }

    /// <summary>Fait sautiller un fruit posé au sol, sans l'interrompre (onde d'un sauteur voisin).</summary>
    public void Bump(float upSpeed)
    {
        if (!grounded || rb.isKinematic || state == State.Attacking || state == State.Windup || state == State.Dead)
            return;

        Vector3 v = rb.linearVelocity;
        rb.linearVelocity = new Vector3(v.x, upSpeed, v.z);
        pulse = Mathf.Max(pulse, 1.3f);
    }

    /// <summary>Il s'est calmé : il se remet debout là où il est. Faux s'il n'y a pas la place.</summary>
    public bool TryStandUp(bool force)
    {
        if (state != State.Knocked)
            return false;

        Vector3 feet;
        if (FruitSpace.FindStand(Center, Size, out Vector3 ground))
            feet = ground + Vector3.up * (Size.footGap + 0.03f);
        else if (force && hasSafeFeet)
            feet = lastSafeFeet;
        else
            return false;

        bounce.End();
        rb.constraints = walkConstraints;
        rb.isKinematic = true;

        // On garde la direction dans laquelle il est tombé, à plat.
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.05f)
            forward = Vector3.ProjectOnPlane(-transform.up, Vector3.up);
        if (forward.sqrMagnitude < 0.001f)
            forward = Vector3.forward;

        facing = forward.normalized;
        riseFrom = transform.position;
        riseTo = feet;
        riseFromRotation = transform.rotation;
        riseToRotation = Quaternion.LookRotation(facing, Vector3.up) * Quaternion.Euler(0f, modelYawOffset, 0f);

        EnterState(State.Rising);
        Play("Idle");
        return true;
    }

    void UpdateRising()
    {
        float k = Mathf.Clamp01(stateTime / Mathf.Max(0.05f, FruitTuning.Instance.standUpTime));
        float eased = EaseOutBack(k);

        // Petit bond de culbuto : il décolle un peu en se redressant.
        Vector3 position = Vector3.Lerp(riseFrom, riseTo, Mathf.SmoothStep(0f, 1f, k)) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.6f);
        transform.SetPositionAndRotation(position, Quaternion.SlerpUnclamped(riseFromRotation, riseToRotation, eased));

        if (k < 1f)
            return;

        transform.SetPositionAndRotation(riseTo, riseToRotation);
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        pulse = 1.4f;
        nextAttackTime = Time.time + Random.Range(cooldownMin, cooldownMax);
        EnterState(State.Chasing);
    }

    // Un fonceur envoie valser les fruits devant lui, juste avant de les toucher pour ne pas être freiné.
    void Bowl()
    {
        for (int i = EnemyDirector.All.Count - 1; i >= 0; i--)
        {
            FruitEnemy other = EnemyDirector.All[i];
            if (other == this || other.IsKnocked)
                continue;

            Vector3 to = FlatDelta(other.transform.position);
            float reach = Radius + other.Radius;
            float ahead = Vector3.Dot(to, lockedDirection);
            Vector3 aside = to - lockedDirection * ahead;
            if (ahead < 0f || ahead > reach + 0.7f || aside.magnitude > reach || Mathf.Abs(other.transform.position.y - transform.position.y) > 3f)
                continue;

            // Il part sur le côté où il se trouve : la route du fonceur reste libre.
            Vector3 side = aside.sqrMagnitude > 0.01f ? aside.normalized : Vector3.Cross(Vector3.up, lockedDirection) * strafeSign;
            other.Knock((lockedDirection + side * 0.55f).normalized * chargeSpeed + Vector3.up * 6f);

            Vector3 contact = Center + lockedDirection * Radius;
            Sfx.PlayAt(SoundId.Bounce, contact);
            Fx.Sparks(contact, lockedDirection, GlowTint, 14, 9f);
            lastBowl = Time.time;
        }
    }

    // L'onde d'un sauteur fait sautiller les fruits autour, de moins en moins haut avec la distance.
    void ShakeNeighbours(Vector3 center)
    {
        float reach = slamRadius * 3f;
        foreach (FruitEnemy other in EnemyDirector.All)
        {
            if (other == this)
                continue;

            float distance = FlatDelta(other.transform.position).magnitude;
            if (distance < reach && Mathf.Abs(other.transform.position.y - center.y) < 2f)
                other.Bump(Mathf.Lerp(5f, 2f, distance / reach));
        }
    }

    // ---------- Arrivée ----------

    /// <summary>Entrée en scène : le fruit tombe du ciel, un anneau au sol montre où il va atterrir.</summary>
    public void DropIn(Vector3 ground)
    {
        const float startSpeed = 7f;

        droppingIn = true;
        dropPoint = ground + Vector3.up * 0.06f;
        rb.linearVelocity = Vector3.down * startSpeed;

        float height = Mathf.Max(0.1f, transform.position.y - ground.y);
        float g = Mathf.Max(1f, -Physics.gravity.y);
        float fallTime = (Mathf.Sqrt(startSpeed * startSpeed + 2f * g * height) - startSpeed) / g;
        Fx.Ring(dropPoint, Vector3.up, GlowTint, 4.2f, 0.8f, Mathf.Max(0.25f, fallTime));
    }

    void LandingEffect()
    {
        droppingIn = false;
        Vector3 feet = transform.position + Vector3.up * 0.06f;
        float near = NearPlayer(35f);

        Fx.Ring(feet, Vector3.up, GlowTint, 0.8f, 4.5f, 0.35f);
        JuiceFx.Puff(feet, Color.Lerp(juiceColor, Color.white, 0.5f), 1f, 5f, 0.25f, true);
        Sfx.PlayAt(SoundId.Land, feet, 0.7f, 0.7f);
        if (near > 0f)
            Fx.Shake(0.18f * near, 0.15f);
    }

    /// <summary>1 tout près du joueur, 0 à « range » mètres et au-delà.</summary>
    float NearPlayer(float range)
    {
        PlayerController player = PlayerController.Instance;
        return player == null ? 0f : Mathf.Clamp01(1f - Vector3.Distance(player.transform.position, transform.position) / range);
    }

    // ---------- Corps ----------

    /// <summary>Numéro d'ordre : départage deux fruits qui se cognent.</summary>
    public int Number { get; private set; }
    public Vector3 Center => BodyCenter;
    public FruitSpace.Size Size { get; private set; }
    /// <summary>Demi-largeur réelle, en mètres.</summary>
    public float Radius => Size.radius;
    public SkinnedMeshRenderer Skin { get; private set; }
    public Animator Animator => animator;
    public Rigidbody Body => rb;
    public Collider Collider => col;
    public Color Juice => juiceColor;
    public Color Flesh => fleshColor;
    /// <summary>Debout sur ses pieds, posé au sol.</summary>
    public bool IsStanding => grounded && !IsTumbling && state != State.Dead;

    /// <summary>La couleur du jus, assez vive pour les effets lumineux.</summary>
    public Color GlowTint
    {
        get
        {
            Color.RGBToHSV(juiceColor, out float h, out float s, out float _);
            return Color.HSVToRGB(h, Mathf.Max(0.55f, s), 1f);
        }
    }

    /// <summary>Le corps, sous forme de capsule : un segment et un rayon.</summary>
    public void GetBody(out Vector3 bottom, out Vector3 top, out float radius)
    {
        radius = Size.radius;
        Vector3 center = BodyCenter;
        Vector3 half = transform.up * Mathf.Max(0f, Size.height * 0.5f - radius);
        bottom = center - half;
        top = center + half;
    }

    /// <summary>Distance entre un point et la surface du corps (0 s'il est dedans).</summary>
    public float DistanceTo(Vector3 point)
    {
        GetBody(out Vector3 bottom, out Vector3 top, out float radius);
        Vector3 axis = top - bottom;
        float t = axis.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(point - bottom, axis) / axis.sqrMagnitude) : 0f;
        return Mathf.Max(0f, Vector3.Distance(point, bottom + axis * t) - radius);
    }

    // ---------- Visuels & animation ----------

    void UpdateFacing(float dt)
    {
        Vector3 f = facing;
        f.y = 0f;
        if (f.sqrMagnitude < 0.001f)
            return;

        Quaternion target = Quaternion.LookRotation(f.normalized, Vector3.up) * Quaternion.Euler(0f, modelYawOffset, 0f);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * dt);
    }

    void UpdateVisuals(float dt)
    {
        spawnAge += dt;
        float k = Mathf.Clamp01(spawnAge / 0.4f);
        float spawnScale = Mathf.Lerp(0.2f, 1f, EaseOutBack(k));

        pulse = Mathf.MoveTowards(pulse, 0f, dt * 4f);
        float squash = pulse * pulse * 0.2f;

        if (state == State.Windup)
            squash += -windupProgress * 0.18f + Mathf.Sin(Time.time * 38f) * 0.03f * windupProgress;
        else if (state == State.Dancing)
            squash += Mathf.Sin(Time.time * 14f) * 0.08f;

        // Projeté, il garde sa forme : changer la taille du collider en plein choc le ferait trembler.
        if (!IsTumbling)
            ApplyScale(squash, spawnScale);
    }

    void ApplyScale(float squash, float size = 1f)
    {
        transform.localScale = new Vector3(
            baseScale.x * (1f - squash * 0.5f),
            baseScale.y * (1f + squash),
            baseScale.z * (1f - squash * 0.5f)) * size;
    }

    // La danse ne bouge que le squelette, après l'animation : ni la physique ni les attaques ne sont touchées.
    void LateUpdate()
    {
        if (rig == null || state == State.Dead || IsTumbling)
            return;

        bool dancing = (state == State.Chasing || state == State.Recovering) && Time.time - lastBeatTime < 1.6f;
        lean = Mathf.Lerp(lean, dancing ? leanTarget : 0f, 1f - Mathf.Exp(-14f * Time.deltaTime));

        const float hopDuration = 0.26f;
        hopTime += Time.deltaTime;
        float hop = dancing && hopTime < hopDuration ? Mathf.Sin(hopTime / hopDuration * Mathf.PI) : 0f;

        // Rotation autour des pieds, dans le repère du fruit.
        Quaternion tilt = Quaternion.Euler(0f, 0f, lean * FruitTuning.Instance.danceLean);
        rig.localRotation = tilt * rigRotation;
        rig.localPosition = tilt * rigPosition + Vector3.up * (hop * FruitTuning.Instance.danceHop / Mathf.Max(0.01f, baseScale.y));
    }

    void ResetDance()
    {
        lean = leanTarget = 0f;
        hopTime = 1f;
        if (rig != null)
        {
            rig.localPosition = rigPosition;
            rig.localRotation = rigRotation;
        }
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float x = t - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    void Play(string clip, bool loop = true, float speed = 1f)
    {
        if (animator == null)
            return;

        int hash = Animator.StringToHash(rigPrefix + clip);
        animator.speed = speed;

        if (hash == currentAnimHash)
            return;

        if (!animator.HasState(0, hash))
            return;

        animator.CrossFadeInFixedTime(hash, 0.12f, 0);
        currentAnimHash = hash;
        loopCurrentAnim = loop;
    }

    // Les clips importés ne bouclent pas forcément : on relance ceux qui doivent tourner en continu.
    void KeepAnimationLooping()
    {
        if (animator == null || currentAnimHash == 0 || !loopCurrentAnim || animator.IsInTransition(0))
            return;

        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        if (info.shortNameHash == currentAnimHash && info.normalizedTime >= 1f)
            animator.CrossFadeInFixedTime(currentAnimHash, 0f, 0, 0f);
    }

    void EnterState(State next)
    {
        state = next;
        stateTime = 0f;
    }

    void ClearTelegraph()
    {
        if (telegraph != null)
        {
            Destroy(telegraph);
            telegraph = null;
        }
    }

    // ---------- Aides ----------

    Vector3 BodyCenter
    {
        // Pas col.bounds : il est vide dès que le collider est coupé, à la mort du fruit.
        get
        {
            return col is CapsuleCollider capsule
                ? transform.TransformPoint(capsule.center)
                : transform.position + transform.up * (Size.height * 0.5f);
        }
    }

    Vector3 Muzzle()
    {
        Vector3 f = facing;
        f.y = 0f;
        f = f.sqrMagnitude > 0.001f ? f.normalized : transform.forward;
        return BodyCenter + f * 0.6f + Vector3.up * 0.2f;
    }

    Vector3 FlatDelta(Vector3 worldTarget)
    {
        Vector3 d = worldTarget - transform.position;
        d.y = 0f;
        return d;
    }

    Vector3 Strafe(Vector3 dirToPlayer)
    {
        if (Time.time > strafeFlipTime)
        {
            strafeSign = -strafeSign;
            strafeFlipTime = Time.time + Random.Range(1.5f, 3.5f);
        }

        return Vector3.Cross(Vector3.up, dirToPlayer) * strafeSign;
    }

    Vector3 Separation()
    {
        Vector3 push = Vector3.zero;

        foreach (FruitEnemy other in EnemyDirector.All)
        {
            if (other == this)
                continue;

            Vector3 away = transform.position - other.transform.position;
            away.y = 0f;
            float d = away.magnitude;
            // Ils s'écartent avant de se toucher : leurs largeurs réelles, plus une marge.
            float radius = Radius + other.Radius + 1.2f;
            if (d < radius && d > 0.001f)
                push += away / d * (1f - d / radius);
        }

        return push;
    }

    Vector3 AvoidWalls(Vector3 move)
    {
        if (move.sqrMagnitude < 0.001f)
            return move;

        Vector3 origin = transform.position + Vector3.up * 0.5f;
        if (Physics.SphereCast(origin, 0.3f, move.normalized, out RaycastHit hit, 1.2f,
                               JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore)
            && !(hit.collider is CharacterController)
            && Mathf.Abs(hit.normal.y) < 0.5f)
        {
            // On longe le mur au lieu de s'y coller.
            return Vector3.ProjectOnPlane(move, hit.normal).normalized * move.magnitude;
        }

        return move;
    }

    bool InAttackRange(float dist)
    {
        switch (archetype)
        {
            case EnemyArchetype.Thrower:
            case EnemyArchetype.Turret: return dist >= throwMinRange && dist <= throwMaxRange;
            case EnemyArchetype.Charger: return dist >= chargeMinRange && dist <= chargeMaxRange;
            case EnemyArchetype.Hopper: return dist >= hopMinRange && dist <= hopMaxRange + 1f;
        }

        return false;
    }

    bool HasLineOfSight()
    {
        PlayerSplat player = PlayerSplat.Get();
        if (player == null)
            return false;

        Vector3 from = BodyCenter + Vector3.up * 0.3f;
        if (Physics.Linecast(from, player.Center, out RaycastHit hit, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore))
            return hit.collider is CharacterController;

        return true;
    }

    bool CheckGrounded()
    {
        Vector3 origin = col != null
            ? new Vector3(col.bounds.center.x, col.bounds.min.y + 0.1f, col.bounds.center.z)
            : transform.position + Vector3.up * 0.1f;

        return Physics.Raycast(origin, Vector3.down, 0.25f, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore);
    }

    float GroundHeight(Vector3 near)
    {
        if (!Physics.Raycast(near + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 14f, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore))
            return transform.position.y;

        // La tête du joueur n'est pas le sol : on repart de ses pieds.
        if (hit.collider is CharacterController)
        {
            near.y = hit.collider.bounds.min.y + 0.1f;
            if (!Physics.Raycast(near, Vector3.down, out hit, 14f, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore))
                return transform.position.y;
        }

        return hit.point.y;
    }

    /// <summary>Y a-t-il de quoi poser les pieds dans cette direction ? Descendre d'une plateforme est permis, pas sauter dans le vide.</summary>
    bool GroundAhead(Vector3 direction)
    {
        Vector3 from = transform.position + direction * (hitRadius + 0.8f) + Vector3.up * 0.5f;
        return Physics.Raycast(from, Vector3.down, 40f, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore);
    }

    Vector3 ClampHopTarget(Vector3 playerPosition)
    {
        Vector3 delta = playerPosition - transform.position;
        delta.y = 0f;
        if (delta.magnitude > hopMaxRange)
            delta = delta.normalized * hopMaxRange;

        return transform.position + delta;
    }

    bool TouchingPlayer(PlayerSplat player)
    {
        Vector3 d = player.Center - BodyCenter;
        float flat = new Vector3(d.x, 0f, d.z).magnitude;
        if (flat >= hitRadius + PlayerRadius)
            return false;

        return SameHeight(player);
    }

    // On compare les plages verticales du joueur et du fruit (et non les centres), sinon les grands fruits
    // (carotte, banane...) dont le collider est centré très haut ne touchent jamais le joueur.
    bool SameHeight(PlayerSplat player)
    {
        if (col == null || player.Character == null)
            return Mathf.Abs(player.Center.y - BodyCenter.y) < 1.6f;

        Bounds fruit = col.bounds;
        Bounds body = player.Character.bounds;
        return body.min.y < fruit.max.y && body.max.y > fruit.min.y;
    }

    string CleanName()
    {
        return name.Replace("(Clone)", "").Trim();
    }

    // ---------- Personnalité de chaque fruit ----------

    void ApplyAutoProfile()
    {
        string n = name.ToLowerInvariant();

        Color juice = new Color(1f, 0.6f, 0.1f);
        Color flesh = new Color(1f, 0.85f, 0.5f);
        Color proj = juice;
        EnemyArchetype arch = EnemyArchetype.Thrower;
        bool customProj = false;
        float pSpeed = projectileSpeed;
        float pSize = projectileSize;

        if (n.Contains("aubergine"))
        {
            // Lanceur classique. Le modèle est indigo très sombre, pas violet vif.
            juice = new Color(0.17f, 0.09f, 0.36f);
            flesh = new Color(0.86f, 0.86f, 0.6f);
        }
        else if (n.Contains("avocado"))
        {
            // Crache son noyau : plus gros et plus lent.
            juice = new Color(0.25f, 0.42f, 0.1f);
            flesh = new Color(0.78f, 0.88f, 0.38f);
            proj = new Color(0.36f, 0.2f, 0.1f);
            customProj = true;
            pSpeed = 7.5f;
            pSize = 0.6f;
        }
        else if (n.Contains("banana"))
        {
            arch = EnemyArchetype.Charger;
            juice = new Color(0.8f, 0.68f, 0.18f);
            flesh = new Color(1f, 0.95f, 0.7f);
        }
        else if (n.Contains("cactus"))
        {
            // Tourelle immobile : éventail de petites épines vertes.
            arch = EnemyArchetype.Turret;
            juice = new Color(0.15f, 0.4f, 0.1f);
            flesh = new Color(0.65f, 0.85f, 0.45f);
            pSpeed = 10f;
            pSize = 0.3f;
        }
        else if (n.Contains("carrot"))
        {
            arch = EnemyArchetype.Charger;
            juice = new Color(0.9f, 0.45f, 0.1f);
            flesh = new Color(1f, 0.7f, 0.3f);
        }
        else if (n.Contains("chilli") || n.Contains("chili"))
        {
            // Boules de feu : plus rapides mais petites.
            juice = new Color(0.68f, 0.1f, 0.12f);
            flesh = new Color(1f, 0.85f, 0.7f);
            proj = new Color(1f, 0.35f, 0.05f);
            customProj = true;
            pSpeed = 11f;
            pSize = 0.4f;
        }
        else if (n.Contains("lemon"))
        {
            arch = EnemyArchetype.Hopper;
            juice = new Color(0.85f, 0.75f, 0.18f);
            flesh = new Color(1f, 0.97f, 0.6f);
        }
        else if (n.Contains("melon"))
        {
            arch = EnemyArchetype.Hopper;
            // Le modèle est vert rayé : melon type "honeydew".
            juice = new Color(0.2f, 0.45f, 0.15f);
            flesh = new Color(0.8f, 0.9f, 0.55f);
            slamRadius = Mathf.Max(slamRadius, 3f);
        }

        if (archetype == EnemyArchetype.Auto)
        {
            archetype = arch;
            projectileSpeed = pSpeed;
            projectileSize = pSize;

            switch (arch)
            {
                case EnemyArchetype.Turret: windupTime = 1.2f; break;
                case EnemyArchetype.Charger: windupTime = 1.1f; break;
                case EnemyArchetype.Hopper: windupTime = 0.95f; break;
            }
        }

        if (juiceColor.a < 0.01f) juiceColor = juice;
        if (fleshColor.a < 0.01f) fleshColor = flesh;
        if (projectileColor.a < 0.01f) projectileColor = customProj ? proj : juiceColor;
    }
}
