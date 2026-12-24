using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Projectile lent et bien visible lancé par les fruits. Le joueur peut l'esquiver OU le détruire d'un tir
/// (il est sur le layer Fruit, donc le viseur devient rouge dessus).
/// </summary>
public class EnemyProjectile : MonoBehaviour, IShootable
{
    const float MaxLife = 7f;

    static readonly List<EnemyProjectile> flying = new List<EnemyProjectile>();

    FruitEnemy owner;
    Vector3 direction;
    float speed;
    float diameter;
    Color color;
    Vector3 baseScale;
    float age;
    bool done;

    public static EnemyProjectile Spawn(FruitEnemy owner, Vector3 position, Vector3 direction,
                                        float speed, float diameter, Color color)
    {
        GameObject go = JuiceFx.CreateVisual(JuiceFx.Shape.Sphere, color, Vector3.one * diameter);
        go.name = "EnemyProjectile";
        go.transform.position = position;

        if (JuiceFx.FruitLayer >= 0)
            go.layer = JuiceFx.FruitLayer;

        // Trigger généreux : facile à viser, ne pousse rien.
        SphereCollider col = go.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.6f;

        EnemyProjectile p = go.AddComponent<EnemyProjectile>();
        p.owner = owner;
        p.direction = direction.normalized;
        p.speed = speed;
        p.diameter = diameter;
        p.color = color;
        p.baseScale = go.transform.localScale;
        return p;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        flying.Clear();
    }

    void OnEnable()
    {
        flying.Add(this);
    }

    void OnDisable()
    {
        flying.Remove(this);
    }

    /// <summary>Fait éclater en vol tous les projectiles d'une sphère (explosions, ondes).</summary>
    public static void BurstInSphere(Vector3 center, float radius)
    {
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            EnemyProjectile projectile = flying[i];
            Vector3 away = projectile.transform.position - center;
            if (away.sqrMagnitude <= radius * radius)
                projectile.Burst(projectile.transform.position, away, 0.5f);
        }
    }

    /// <summary>Même chose dans un cône (flammes, tronçonneuse).</summary>
    public static void BurstInCone(Vector3 origin, Vector3 direction, float range, float halfAngle)
    {
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            EnemyProjectile projectile = flying[i];
            Vector3 to = projectile.transform.position - origin;
            if (to.magnitude <= range && (to.sqrMagnitude < 1f || Vector3.Angle(direction, to) <= halfAngle))
                projectile.Burst(projectile.transform.position, direction, 0.5f);
        }
    }

    void Update()
    {
        if (done)
            return;

        float dt = Time.deltaTime;
        age += dt;

        if (age >= MaxLife)
        {
            Burst(transform.position, -direction, 0.4f);
            return;
        }

        Vector3 prev = transform.position;
        Vector3 step = direction * speed * dt;
        float dist = step.magnitude;

        // Petit côté "gélatine" : le projectile palpite et tourne.
        float wobble = 1f + 0.12f * Mathf.Sin(age * 22f);
        transform.localScale = baseScale * wobble;
        transform.Rotate(0f, 240f * dt, 0f, Space.World);

        // 1) Le joueur ?
        PlayerSplat player = PlayerSplat.Get();
        if (player != null && player.Character != null)
        {
            Bounds bounds = player.Character.bounds;
            bounds.Expand(diameter * 0.8f);

            bool hitPlayer = bounds.Contains(prev) ||
                             (bounds.IntersectRay(new Ray(prev, direction), out float d) && d <= dist);

            if (hitPlayer)
            {
                if (player.TrySplat(prev, color) && owner != null)
                    owner.Taunt();

                Burst(prev, direction, 0.6f);
                return;
            }
        }

        // 2) Le décor ?
        if (Physics.SphereCast(prev, diameter * 0.4f, direction, out RaycastHit hit, dist,
                               JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore)
            && !(hit.collider is CharacterController))
        {
            JuiceFx.Splat(hit.point, hit.normal, color, diameter * 3.2f);
            Burst(hit.point + hit.normal * 0.1f, hit.normal, 0.5f);
            return;
        }

        transform.position = prev + step;
    }

    void Burst(Vector3 point, Vector3 dir, float size)
    {
        if (done)
            return;

        done = true;
        JuiceFx.Burst(point, dir, color, Color.Lerp(color, Color.white, 0.4f), size);
        Destroy(gameObject);
    }

    public void OnShot(Vector3 point, Vector3 shotDirection)
    {
        Burst(transform.position, shotDirection, 0.55f);
    }
}
