using UnityEngine;

/// <summary>Toutes les étincelles du jeu, dans un seul système de particules : des traits de lumière qui retombent.</summary>
public class SparkFx
{
    const int MaxSparks = 900;

    readonly ParticleSystem system;
    ParticleSystem.EmitParams spark;

    public SparkFx(Transform parent, Material glow)
    {
        // Éteint pendant les réglages : un système de particules démarre dès qu'il est ajouté.
        GameObject go = new GameObject("Étincelles");
        go.SetActive(false);
        go.transform.SetParent(parent, false);
        system = go.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = system.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = MaxSparks;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;    // hors champ, elles doivent continuer de vieillir
        main.gravityModifier = 1.1f;

        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = system.shape;
        shape.enabled = false;

        // L'air les freine : elles jaillissent, puis tombent.
        ParticleSystem.LimitVelocityOverLifetimeModule air = system.limitVelocityOverLifetime;
        air.enabled = true;
        air.limit = 1000f;
        air.dampen = 0f;
        air.drag = 2.6f;
        air.multiplyDragByParticleSize = false;
        air.multiplyDragByParticleVelocity = false;

        ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule colors = system.colorOverLifetime;
        colors.enabled = true;
        colors.color = fade;

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.032f;
        renderer.lengthScale = 1.6f;
        renderer.cameraVelocityScale = 0f;
        renderer.maxParticleSize = 0.6f;
        renderer.applyActiveColorSpace = true;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        // Une particule ne garde que des couleurs de 0 à 1 : c'est le matériau qui les fait déborder en halo.
        if (glow != null)
        {
            Material material = new Material(glow) { name = "Étincelles" };
            material.SetFloat("_Intensity", 6f);
            material.SetFloat("_CoreSize", 0.6f);
            material.SetFloat("_HaloPower", 1.4f);
            material.SetFloat("_Occlusion", 0.75f);
            renderer.sharedMaterial = material;
        }
        else
        {
            renderer.enabled = false;
        }

        go.SetActive(true);
    }

    /// <summary>Gerbe d'étincelles.</summary>
    /// <param name="direction">Zéro = dans tous les sens.</param>
    /// <param name="spread">Ouverture de la gerbe : 0 = droit devant, 1 = très large.</param>
    /// <param name="size">Taille des étincelles (1 = normale).</param>
    public void Burst(Vector3 point, Vector3 direction, Color color, int count, float speed, float spread = 0.75f, float size = 1f)
    {
        direction = direction.normalized;
        bool everywhere = direction == Vector3.zero;

        for (int i = 0; i < count; i++)
        {
            Vector3 aim = everywhere ? Random.onUnitSphere : (direction + Random.insideUnitSphere * spread).normalized;
            float force = Random.Range(0.3f, 1.3f);

            spark.position = point + aim * 0.05f;
            spark.velocity = aim * (speed * force);
            // Les plus rapides meurent plus tôt : la gerbe reste nerveuse.
            spark.startLifetime = Random.Range(0.3f, 0.75f) / (0.6f + 0.5f * force);
            spark.startSize = Random.Range(0.045f, 0.1f) * size;
            // Quelques-unes presque blanches, comme du métal en fusion.
            spark.startColor = Color.Lerp(color, Color.white, Random.value * Random.value * 0.7f);
            system.Emit(spark, 1);
        }
    }
}
