using UnityEngine;

/// <summary>Un couteau en vol : file droit, tourne sur lui-même, puis explose, tue ou se plante.</summary>
public class ThrownKnife : MonoBehaviour
{
    const float MaxFlight = 1.6f;       // secondes avant d'exploser en l'air (ou de retomber)
    const float BladeRadius = 0.35f;    // tolérance pour toucher un fruit
    const float StuckTime = 4f;

    Vector3 velocity;
    float blastRadius;
    BeatResult result;
    float age;
    bool stuck;
    Transform model;
    TrailRenderer trail;

    /// <param name="blastRadius">Rayon de l'explosion à l'impact, 0 = couteau simple.</param>
    public static void Launch(Vector3 from, Vector3 direction, float speed, float blastRadius, BeatResult result)
    {
        GameObject go = new GameObject("Couteau");
        go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(direction));

        ThrownKnife knife = go.AddComponent<ThrownKnife>();
        knife.velocity = direction * speed;
        knife.blastRadius = blastRadius;
        knife.result = result;
        knife.Build();
    }

    Color MainColor => result == BeatResult.Perfect ? NeonStyle.Perfect : result == BeatResult.Good ? NeonStyle.Pink : new Color(0.7f, 0.7f, 0.85f);

    void Build()
    {
        model = ProceduralModels.CreateKnife(MainColor).transform;
        model.SetParent(transform, false);

        Material glow = GameAssets.Instance != null ? GameAssets.Instance.glowMaterial : null;
        if (glow == null)
            return;

        trail = gameObject.AddComponent<TrailRenderer>();
        trail.sharedMaterial = glow;
        trail.time = blastRadius > 0f ? 0.28f : 0.12f;
        trail.widthCurve = AnimationCurve.Linear(0f, blastRadius > 0f ? 0.3f : 0.12f, 1f, 0f);
        trail.minVertexDistance = 0.3f;
        trail.numCapVertices = 2;
        Color start = NeonStyle.Glow(MainColor, blastRadius > 0f ? 3f : 1f);
        trail.startColor = start;
        trail.endColor = NeonStyle.Fade(start, 0f);
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        age += dt;

        if (stuck)
        {
            // Planté dans le décor : il vibre, puis disparaît.
            model.localRotation = Quaternion.Euler(Mathf.Sin(age * 90f) * 9f * Mathf.Exp(-age * 7f), 0f, 0f);
            if (age > StuckTime)
                Destroy(gameObject);
            return;
        }

        if (age > MaxFlight)
        {
            if (blastRadius > 0f)
                Explode(transform.position);
            Destroy(gameObject);
            return;
        }

        velocity += Vector3.down * (4f * dt);
        Vector3 step = velocity * dt;
        float distance = step.magnitude;
        Vector3 direction = step / Mathf.Max(0.0001f, distance);

        // Un fruit ou un projectile sur le trajet ?
        bool hitFruit = Physics.SphereCast(transform.position - direction * BladeRadius, BladeRadius, direction, out RaycastHit fruitHit,
            distance + BladeRadius, ~JuiceFx.EnvironmentMask, QueryTriggerInteraction.Collide);
        bool hitWall = Physics.Raycast(transform.position, direction, out RaycastHit wallHit, distance, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore)
            && !(wallHit.collider is CharacterController);

        if (hitFruit && (!hitWall || fruitHit.distance <= wallHit.distance + BladeRadius))
        {
            // Départ de la sphère déjà dans le fruit : Unity renvoie un point nul.
            Vector3 point = fruitHit.distance > 0f ? fruitHit.point : transform.position;
            HitFruit(fruitHit.collider, point, direction);
            return;
        }

        if (hitWall)
        {
            HitWall(wallHit, direction);
            return;
        }

        transform.position += step;
        transform.rotation = Quaternion.LookRotation(direction);
        model.localRotation = Quaternion.Euler(age * 1500f, 0f, 0f);
    }

    void HitFruit(Collider hitCollider, Vector3 point, Vector3 direction)
    {
        FruitEnemy fruit = hitCollider.GetComponentInParent<FruitEnemy>();

        if (blastRadius > 0f)
        {
            Explode(point);
        }
        else
        {
            if (fruit != null)
                fruit.Kill(direction, KillCause.Knife);
            else
                hitCollider.GetComponentInParent<IShootable>()?.OnShot(point, direction);

            Sfx.PlayAt(SoundId.KnifeHit, point);
            Fx.Sparks(point, -direction, MainColor, 10, 7f);
        }

        Destroy(gameObject);
    }

    void HitWall(RaycastHit hit, Vector3 direction)
    {
        if (blastRadius > 0f)
        {
            Explode(hit.point + hit.normal * 0.3f);
            Destroy(gameObject);
            return;
        }

        stuck = true;
        age = 0f;
        transform.SetPositionAndRotation(hit.point - direction * 0.22f, Quaternion.LookRotation(direction));
        model.localRotation = Quaternion.identity;
        Sfx.PlayAt(SoundId.KnifeStick, hit.point);
        Fx.Sparks(hit.point, hit.normal, MainColor, 8, 6f);
    }

    void Explode(Vector3 center)
    {
        bool perfect = result == BeatResult.Perfect;

        Fx.Explosion(center, blastRadius, MainColor);
        Fx.Shake(perfect ? 0.8f : 0.55f, 0.3f);
        Sfx.PlayAt(perfect ? SoundId.KnifeExplodePerfect : SoundId.KnifeExplodeGood, center);

        int kills = FruitQuery.KillInSphere(center, blastRadius, KillCause.KnifeExplosion);
        FruitQuery.KnockInSphere(center, blastRadius * 1.7f, 13f);

        if (kills >= 1)
            Fx.HitStop(perfect ? 0.08f : 0.05f);
        if (kills >= 2 && ScoreManager.Instance != null)
            ScoreManager.Instance.AddBonus(25 * (kills - 1), "SALADE DE FRUITS ×" + kills);
    }
}
