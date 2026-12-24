using UnityEngine;

/// <summary>
/// Un fruit projeté : il vole, tournoie, rebondit sur le décor et transmet son élan aux fruits qu'il cogne,
/// comme une boule de billard. Quand il s'est calmé, <see cref="FruitEnemy.TryStandUp"/> le remet debout.
/// Ajouté automatiquement par <see cref="FruitEnemy"/>.
/// </summary>
public class FruitBounce : MonoBehaviour
{
    // Même poussé par une grosse explosion, un fruit reste suivable des yeux.
    const float MaxSpeed = 36f;
    // Choc sous lequel il ne se passe rien de spécial.
    const float SoftHit = 2.5f;

    static PhysicsMaterial bouncy;

    FruitEnemy fruit;
    Rigidbody rb;
    PhysicsMaterial usualMaterial;
    Vector3 incoming;           // vitesse juste avant le choc : après, la physique l'a déjà changée
    float age;
    float calm;
    float nextEffect;
    float nextTry;

    public bool Active { get; private set; }

    void Awake()
    {
        fruit = GetComponent<FruitEnemy>();
        rb = GetComponent<Rigidbody>();
    }

    /// <summary>Lance le fruit à cette vitesse.</summary>
    public void Begin(Vector3 velocity)
    {
        if (!Active)
        {
            usualMaterial = fruit.Collider != null ? fruit.Collider.sharedMaterial : null;
            Active = true;
        }

        age = calm = 0f;
        nextTry = 0f;

        rb.isKinematic = false;
        rb.constraints = RigidbodyConstraints.None;
        rb.interpolation = RigidbodyInterpolation.Interpolate;      // sinon le vol saccade
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.linearDamping = 0.15f;
        rb.angularDamping = 0.6f;
        rb.maxAngularVelocity = 9f;
        if (fruit.Collider != null)
            fruit.Collider.sharedMaterial = Bouncy();

        velocity = Vector3.ClampMagnitude(velocity, MaxSpeed);
        rb.linearVelocity = velocity;
        incoming = velocity;

        // Il part la tête en avant, avec un peu de vrille.
        Vector3 flat = Vector3.ProjectOnPlane(velocity, Vector3.up);
        Vector3 axis = Vector3.Cross(Vector3.up, flat.normalized);
        rb.angularVelocity = axis * Mathf.Clamp(flat.magnitude * 0.3f, 1.5f, 6.5f) + Vector3.up * Random.Range(-2.5f, 2.5f);
    }

    /// <summary>Fin du vol : le corps redevient celui d'un fruit qui marche.</summary>
    public void End()
    {
        if (!Active)
            return;

        Active = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.interpolation = RigidbodyInterpolation.None;
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
        rb.linearDamping = 0f;
        rb.angularDamping = 0.05f;
        if (fruit.Collider != null)
            fruit.Collider.sharedMaterial = usualMaterial;
    }

    void FixedUpdate()
    {
        if (!Active || !fruit.IsAlive)
            return;

        float dt = Time.fixedDeltaTime;
        age += dt;

        rb.AddForce(Vector3.down * FruitTuning.Instance.extraGravity, ForceMode.Acceleration);
        incoming = rb.linearVelocity;

        bool slow = incoming.sqrMagnitude < 2.2f && rb.angularVelocity.sqrMagnitude < 2.2f;
        calm = slow ? calm + dt : 0f;

        // Calmé, ou il roule depuis trop longtemps : debout. S'il n'y a pas la place, on réessaie un peu plus loin.
        bool tooLong = age > 3.5f && Mathf.Abs(incoming.y) < 1.5f;
        if ((calm < 0.25f && !tooLong) || age < nextTry)
            return;

        if (fruit.TryStandUp(age > 7f))
            return;

        nextTry = age + 0.4f;
        rb.linearVelocity += Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * 3f + Vector3.up * 4f;
    }

    // ---------- Chocs ----------

    void OnCollisionEnter(Collision collision)
    {
        if (!Active || !fruit.IsAlive || collision.contactCount == 0)
            return;

        ContactPoint contact = collision.GetContact(0);
        FruitEnemy other = collision.rigidbody != null ? collision.rigidbody.GetComponent<FruitEnemy>() : null;

        if (other != null)
            HitFruit(other, contact.point);
        else
            HitWorld(contact.point, contact.normal);
    }

    // Deux fruits déjà collés au départ ne redéclenchent pas OnCollisionEnter : on regarde aussi au début du vol.
    void OnCollisionStay(Collision collision)
    {
        if (!Active || age > 0.4f || !fruit.IsAlive || collision.rigidbody == null || collision.contactCount == 0)
            return;

        FruitEnemy other = collision.rigidbody.GetComponent<FruitEnemy>();
        if (other != null)
            HitFruit(other, collision.GetContact(0).point);
    }

    void HitFruit(FruitEnemy other, Vector3 point)
    {
        if (!other.IsAlive)
            return;

        FruitBounce otherBounce = other.GetComponent<FruitBounce>();
        bool bothFlying = otherBounce != null && otherBounce.Active;

        // Deux fruits en vol reçoivent tous les deux le choc : un seul le traite.
        if (bothFlying && fruit.Number > other.Number)
            return;

        // Direction du choc : d'un centre à l'autre, à plat. Couchés ou debout, ça se lit toujours comme du billard.
        Vector3 normal = Vector3.ProjectOnPlane(other.Center - fruit.Center, Vector3.up);
        if (normal.sqrMagnitude < 0.01f)
            normal = Vector3.ProjectOnPlane(incoming, Vector3.up);
        if (normal.sqrMagnitude < 0.01f)
            return;
        normal.Normalize();

        Vector3 otherVelocity = bothFlying ? otherBounce.incoming : Vector3.zero;
        float shock = Vector3.Dot(incoming - otherVelocity, normal);
        if (shock < SoftHit)
            return;

        FruitTuning tuning = FruitTuning.Instance;
        ShockEffect(point, -normal, shock, false);

        // Il rend son élan, garde le reste, et décolle un peu.
        float given = shock * tuning.momentumTransfer;
        Vector3 lift = Vector3.up * Mathf.Clamp(shock * 0.3f, 1.5f, 5.5f);
        Vector3 mine = incoming - normal * given + lift * 0.5f;

        if (shock >= BreakSpeed(other) && other.IsExplosive)
            other.Kill(normal, KillCause.Bounce);
        else
            other.Knock(otherVelocity + normal * given + lift);

        if (shock >= BreakSpeed(fruit))
            fruit.Kill(-normal, KillCause.Bounce);
        else
            SetVelocity(mine);
    }

    void HitWorld(Vector3 point, Vector3 normal)
    {
        float shock = -Vector3.Dot(incoming, normal);
        if (shock < SoftHit)
            return;

        bool wall = Mathf.Abs(normal.y) < 0.6f;
        ShockEffect(point, normal, shock, !wall);

        // Le sol ne tue pas, sinon toute projection serait mortelle.
        if (!wall)
            return;

        if (shock >= BreakSpeed(fruit))
        {
            JuiceFx.Splat(point, normal, fruit.Juice, 4f);
            fruit.Kill(normal, KillCause.Bounce);
            return;
        }

        SetVelocity(incoming + normal * (shock * (1f + FruitTuning.Instance.bounciness)) + Vector3.up * 1.5f);
    }

    void SetVelocity(Vector3 velocity)
    {
        rb.linearVelocity = velocity;
        incoming = velocity;
    }

    static float BreakSpeed(FruitEnemy target)
    {
        return target.IsExplosive ? FruitTuning.Instance.explosiveBreakSpeed : FruitTuning.Instance.breakSpeed;
    }

    // Plus le choc est fort, plus il est grave, bruyant et lumineux.
    void ShockEffect(Vector3 point, Vector3 normal, float shock, bool floor)
    {
        if (Time.time < nextEffect)
            return;
        nextEffect = Time.time + 0.09f;

        float force = Mathf.Clamp01(shock / 18f);
        Sfx.PlayAt(SoundId.Bounce, point, Mathf.Lerp(0.3f, 1f, force) * (floor ? 0.6f : 1f), Mathf.Lerp(1.2f, 0.85f, force));
        Fx.Sparks(point, normal, fruit.GlowTint, Mathf.RoundToInt(Mathf.Lerp(4f, 22f, force)), Mathf.Lerp(4f, 12f, force));

        if (shock > 6f)
            JuiceFx.Splat(point, normal, fruit.Juice, Mathf.Lerp(0.8f, 2f, force));
        if (shock > 8f && !floor)
            Fx.Ring(point, normal, fruit.GlowTint, 0.4f, Mathf.Lerp(1.5f, 3.5f, force), 0.25f);
    }

    static PhysicsMaterial Bouncy()
    {
        if (bouncy == null)
        {
            bouncy = new PhysicsMaterial("Fruit projeté")
            {
                bounciness = 0.5f,
                dynamicFriction = 0.35f,
                staticFriction = 0.35f,
                bounceCombine = PhysicsMaterialCombine.Maximum,
                frictionCombine = PhysicsMaterialCombine.Average
            };
        }

        return bouncy;
    }
}
