using UnityEngine;

/// <summary>
/// Une explosion en couches : éclat blanc, boule de feu qui gonfle puis se troue, onde de choc projetée sur le décor
/// jusqu'au rayon exact de la zone touchée, anneau, éclats, petits arcs électriques, étincelles et fumée sombre.
/// Quand il y en a beaucoup d'un coup, les suivantes se simplifient : la boule et l'onde restent toujours.
/// </summary>
public class ExplosionFx : FxItem
{
    const int MaxShards = 13;
    const int MaxArcs = 3;
    const int ArcSegments = 8;
    const int MaxPuffs = 5;

    // Durée de chaque couche, en secondes.
    const float FlashTime = 0.09f;
    const float BallTime = 0.44f;
    const float WaveOpenTime = 0.22f;
    const float WaveHoldTime = 0.34f;
    const float WaveTime = 0.62f;
    const float RingTime = 0.3f;
    const float ShardTime = 0.3f;
    const float ArcTime = 0.3f;

    readonly Vector3[] shards = new Vector3[MaxShards];
    readonly float[] shardReach = new float[MaxShards];
    readonly Vector3[][] arcs = new Vector3[MaxArcs][];
    readonly Vector3[] puffs = new Vector3[MaxPuffs];
    readonly float[] puffSizes = new float[MaxPuffs];

    FxRunner runner;
    Vector3 center;
    Vector3 waveCenter;
    float radius;
    Color color;
    float seed;
    int shardCount;
    int arcCount;
    int puffCount;
    int arcShape;

    public ExplosionFx()
    {
        for (int i = 0; i < MaxArcs; i++)
            arcs[i] = new Vector3[ArcSegments + 1];
    }

    /// <summary>Durée totale selon le niveau de détail (la fumée traîne un peu).</summary>
    public static float TimeFor(int detail)
    {
        return detail == 0 ? WaveTime : 0.95f;
    }

    /// <param name="detail">2 = complète, 1 = allégée, 0 = l'essentiel.</param>
    public void Set(FxRunner runner, Vector3 center, float radius, Color color, int detail)
    {
        this.runner = runner;
        this.center = center;
        this.radius = radius;
        this.color = color;
        seed = Random.value * 10f;

        // L'onde part du sol : l'anneau y mesure alors exactement le rayon de la zone touchée.
        waveCenter = center;
        if (Physics.Raycast(center + Vector3.up * 0.3f, Vector3.down, out RaycastHit ground, radius, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore))
            waveCenter = ground.point;

        shardCount = detail == 2 ? MaxShards : detail == 1 ? 7 : 0;
        arcCount = detail == 2 ? MaxArcs : 0;
        puffCount = detail == 2 ? MaxPuffs : detail == 1 ? 2 : 0;
        arcShape = -1;

        for (int i = 0; i < shardCount; i++)
        {
            Vector3 direction = Random.onUnitSphere;
            direction.y = Mathf.Abs(direction.y) * 0.8f + direction.y * 0.2f;       // plutôt vers le haut : le bas est dans le sol
            shards[i] = direction.normalized;
            shardReach[i] = Random.Range(0.75f, 1.25f);
        }

        for (int i = 0; i < puffCount; i++)
        {
            puffs[i] = (Random.onUnitSphere + Vector3.up * 0.4f) * Random.Range(0.3f, 0.6f);
            puffSizes[i] = Random.Range(0.75f, 1.2f);
        }
    }

    public override void Draw(GlowBrush brush)
    {
        Smoke(brush);
        Shapes();
        Flash(brush);
        Ring(brush);
        Shards(brush);
        Arcs(brush);
    }

    // Boule et onde : des sphères, dessinées à part (voir les formes « Boule » et « Onde » du shader).
    void Shapes()
    {
        if (Age < BallTime)
        {
            float size = radius * (0.2f + 0.42f * FxEase.OutExpo(Age / (BallTime * 0.8f)));
            runner.DrawSphere(GlowShape.Ball, center, size, color, 3.2f, Age / BallTime, 1f);
        }

        if (Age < WaveTime)
        {
            float front = FxEase.OutCubic(Age / WaveOpenTime);
            float visible = 1f - FxEase.Smooth((Age - WaveHoldTime) / (WaveTime - WaveHoldTime));
            runner.DrawSphere(GlowShape.Wave, waveCenter, radius, color, 2.6f, front, visible);
        }
    }

    void Flash(GlowBrush brush)
    {
        if (Age >= FlashTime)
            return;

        float left = 1f - Age / FlashTime;
        brush.Style(0.4f, 0.35f, 1.5f, 1f);
        brush.Disc(center, radius * Mathf.Lerp(1.25f, 0.8f, left), GlowBrush.Light(color, 5f * left));
    }

    void Ring(GlowBrush brush)
    {
        if (Age >= RingTime)
            return;

        // Face à la caméra : l'explosion garde sa silhouette ronde d'où qu'on la regarde.
        float progress = Age / RingTime;
        float left = 1f - progress;
        brush.Style(0.26f, 0.6f, 0.5f, 1f);
        brush.Ring(center, brush.Eye - center, radius * (0.3f + 0.88f * FxEase.OutExpo(progress)), radius * 0.13f * left + 0.03f,
            GlowBrush.Light(color, 3.5f * left), 40);
    }

    void Shards(GlowBrush brush)
    {
        if (Age >= ShardTime)
            return;

        float progress = Age / ShardTime;
        float left = 1f - progress;
        float tail = radius * (0.18f + 0.8f * FxEase.OutCubic(progress));
        float head = radius * (0.5f + 0.75f * FxEase.OutExpo(progress));
        Color light = GlowBrush.Light(color, 5f * left + 0.5f);

        brush.Style(0.34f, 0.75f, 0f, 1f);
        for (int i = 0; i < shardCount; i++)
            brush.Spike(center + shards[i] * (tail * shardReach[i]), center + shards[i] * (head * shardReach[i]), radius * 0.075f * left + 0.02f, light, 0.6f);
    }

    void Arcs(GlowBrush brush)
    {
        if (arcCount == 0 || Age >= ArcTime)
            return;

        // Trois formes d'affilée : ça crépite.
        int shape = (int)(Age / ArcTime * 3f);
        if (shape != arcShape)
        {
            arcShape = shape;
            for (int i = 0; i < arcCount; i++)
            {
                Vector3 direction = shards[Random.Range(0, shardCount)];
                arcs[i][0] = center + direction * (radius * 0.35f);
                arcs[i][ArcSegments] = center + direction * (radius * Random.Range(0.85f, 1.15f)) + Random.insideUnitSphere * (radius * 0.2f);
                LightningFx.Break(arcs[i], ArcSegments, radius * 0.1f);
            }
        }

        float left = 1f - Age / ArcTime;
        Color light = GlowBrush.Light(Color.Lerp(color, Color.white, 0.4f), 4f * left + 1f);
        brush.Style(0.4f, 0.7f, 0f, 1.2f);
        for (int i = 0; i < arcCount; i++)
            brush.Ribbon(arcs[i], ArcSegments + 1, 0.16f, 0.04f, light, GlowBrush.Fade(light, 0.3f));
    }

    // Une fumée violette, presque noire : elle détache l'explosion d'un mur clair, puis s'envole.
    void Smoke(GlowBrush brush)
    {
        if (puffCount == 0)
            return;

        float progress = Progress;
        float visible = FxEase.Bump(progress, 0.22f) * 0.62f;
        Color light = GlowBrush.Light(Color.Lerp(NeonStyle.Background, color, 0.16f), 0.8f);

        for (int i = 0; i < puffCount; i++)
        {
            Vector3 position = center + puffs[i] * (radius * (0.55f + 0.7f * FxEase.OutCubic(progress))) + Vector3.up * (radius * 0.35f * progress);
            brush.Style(0f, 0.9f, 1.2f, 2f);
            brush.Grain(0.75f, seed + i * 0.37f);
            brush.Disc(position, radius * puffSizes[i] * (0.3f + 0.34f * progress), GlowBrush.Fade(light, visible), i * 1.3f + progress * 0.6f);
        }
    }
}
