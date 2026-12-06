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
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class FruitEnemy : MonoBehaviour, IShootable
{
    enum State { Spawning, Chasing, Windup, Attacking, Recovering, Dancing, Dead }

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

    // ---------- Cycle de vie ----------

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        animator = GetComponentInChildren<Animator>();
        baseScale = transform.localScale;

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

        if (animator != null)
        {
            animator.enabled = true;
            animator.applyRootMotion = false;
            rigPrefix = CleanName() + "Rig|";
        }

        strafeSign = Random.value < 0.5f ? -1f : 1f;
        strafeFlipTime = Time.time + Random.Range(1f, 3f);
        facing = transform.forward;

        EnemyDirector.Register(this);
    }

    void Start()
    {
        // Les ennemis ne bloquent ni le joueur ni les autres ennemis : ils se contournent par steering.
        if (col != null)
        {
            PlayerSplat player = PlayerSplat.Get();
            if (player != null && player.Character != null)
                Physics.IgnoreCollision(col, player.Character);

            foreach (FruitEnemy other in EnemyDirector.All)
            {
                if (other != this && other.col != null)
                    Physics.IgnoreCollision(col, other.col);
            }
        }

        if (RhythmManager.Instance != null)
            RhythmManager.Instance.OnBeatReached += OnBeat;

        Play("Fall", false);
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
        if (state == State.Dead || state == State.Spawning)
            return;

        // Tout le monde "pulse" sur les beats : le niveau a l'air de danser avec la musique.
        pulse = Mathf.Max(pulse, state == State.Windup ? 0.4f : 1f);
    }

    // ---------- Boucle principale ----------

    void Update()
    {
        if (state == State.Dead)
            return;

        if (transform.position.y < -60f)
        {
            Despawn();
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
        }

        UpdateFacing(dt);
        UpdateVisuals(dt);
        KeepAnimationLooping();
    }

    void FixedUpdate()
    {
        if (state == State.Dead)
            return;

        grounded = CheckGrounded();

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

            if (stateTime > 0.35f && flatSpeed < chargeSpeed * 0.35f)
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
        if (state == State.Dead || state == State.Spawning)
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
                          && Mathf.Abs(p.y - BodyCenter.y) < 1.6f;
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

    public void OnShot(Vector3 point, Vector3 direction)
    {
        Kill(direction);
    }

    public void Kill(Vector3 direction)
    {
        if (state == State.Dead)
            return;

        state = State.Dead;
        ClearTelegraph();
        EnemyDirector.Unregister(this);

        Vector3 center = BodyCenter;
        float size = col != null ? Mathf.Clamp(col.bounds.size.y / 1.4f, 0.7f, 1.8f) : 1f;
        JuiceFx.Burst(center, direction, juiceColor, fleshColor, size);

        if (splatClip != null)
            AudioSource.PlayClipAtPoint(splatClip, center);

        Destroy(gameObject);
    }

    void Despawn()
    {
        state = State.Dead;
        ClearTelegraph();
        EnemyDirector.Unregister(this);
        Destroy(gameObject);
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

        transform.localScale = new Vector3(
            baseScale.x * (1f - squash * 0.5f),
            baseScale.y * (1f + squash),
            baseScale.z * (1f - squash * 0.5f)) * spawnScale;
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
        get { return col != null ? col.bounds.center : transform.position + Vector3.up; }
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
        const float radius = 1.8f;

        foreach (FruitEnemy other in EnemyDirector.All)
        {
            if (other == this)
                continue;

            Vector3 away = transform.position - other.transform.position;
            away.y = 0f;
            float d = away.magnitude;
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
        if (Physics.Raycast(near + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 14f, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore))
            return hit.point.y;

        return transform.position.y;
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

        // Hauteur : on compare les plages verticales du joueur et du fruit (et non les centres), sinon les
        // grands fruits (carotte, banane...) dont le collider est centré très haut ne touchent jamais le joueur.
        if (col == null || player.Character == null)
            return Mathf.Abs(d.y) < 1.6f;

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
