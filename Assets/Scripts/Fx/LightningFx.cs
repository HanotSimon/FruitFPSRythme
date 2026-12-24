using UnityEngine;

/// <summary>
/// Un éclair : une ligne cassée en zigzag, un à trois embranchements, cœur blanc et halo coloré.
/// Il change deux fois de forme pendant sa courte vie, et c'est ce qui le rend électrique.
/// </summary>
public class LightningFx : FxItem
{
    const int MaxSegments = 64;
    const int BranchSegments = 8;
    const int MaxBranches = 3;
    const float MaxAngle = 0.07f;       // largeur maximum rapportée à la distance : un trait, pas un tuyau
    const float NearFade = 1.8f;        // m : un éclair qui part du joueur ne doit pas l'aveugler

    // Moments (0 à 1) où l'éclair prend une nouvelle forme, et force de chaque forme.
    static readonly float[] ShapeTimes = { 0f, 0.28f, 0.58f, 2f };
    static readonly float[] ShapeForces = { 1f, 0.7f, 0.42f };

    readonly Vector3[] trunk = new Vector3[MaxSegments + 1];
    readonly Vector3[] calm = new Vector3[MaxSegments / 2 + 1];
    readonly Vector3[][] branches = new Vector3[MaxBranches][];
    readonly float[] branchWidths = new float[MaxBranches];

    Vector3 from;
    Vector3 to;
    Color color;
    float width;
    int segments;
    int branchCount;
    int shape;

    public LightningFx()
    {
        for (int i = 0; i < MaxBranches; i++)
            branches[i] = new Vector3[BranchSegments + 1];
    }

    public void Set(Vector3 from, Vector3 to, Color color, float width)
    {
        this.from = from;
        this.to = to;
        this.color = color;
        this.width = width;

        float length = Vector3.Distance(from, to);
        segments = length < 5f ? 8 : length < 16f ? 16 : length < 45f ? 32 : MaxSegments;
        shape = 0;
        BreakAll();
    }

    public override void Draw(GlowBrush brush)
    {
        float progress = Progress;
        if (shape < ShapeForces.Length - 1 && progress >= ShapeTimes[shape + 1])
        {
            shape++;
            BreakAll();
        }

        // Chaque nouvelle forme claque, puis faiblit jusqu'à la suivante.
        float sinceShape = Mathf.InverseLerp(ShapeTimes[shape], Mathf.Min(1f, ShapeTimes[shape + 1]), progress);
        float force = ShapeForces[shape] * Mathf.Lerp(1f, 0.55f, sinceShape);
        if (shape == ShapeForces.Length - 1)
            force *= 1f - sinceShape * 0.6f;
        float thin = Mathf.Lerp(1f, 0.45f, progress);

        Color halo = GlowBrush.Light(color, 1.5f * force);
        Color bolt = GlowBrush.Light(color, 5.5f * force);

        // Un voile large et calme autour, puis l'éclair lui-même, fin et très brisé.
        // Le halo suit un tracé deux fois moins brisé : aussi large, il se replierait sur lui-même dans les coudes.
        brush.Style(0f, 0.55f * force, 0f, NearFade);
        float haloWidth = Mathf.Min(width * 5f + 0.3f, Vector3.Distance(from, to) / segments * 2.5f);
        brush.Ribbon(calm, segments / 2 + 1, haloWidth, haloWidth, halo, halo, 0.22f);

        brush.Style(0.4f, 0.85f, 0f, NearFade);
        float boltWidth = (width * 2.3f + 0.03f) * thin;
        brush.Ribbon(trunk, segments + 1, boltWidth, boltWidth, bolt, bolt, MaxAngle);

        for (int i = 0; i < branchCount; i++)
        {
            float branchWidth = boltWidth * branchWidths[i];
            brush.Ribbon(branches[i], BranchSegments + 1, branchWidth, branchWidth * 0.15f, bolt, GlowBrush.Fade(bolt, 0.35f), MaxAngle);
        }

        // Là où il frappe, l'éclair crève en étoile.
        float impact = (0.35f + width * 2.6f) * Mathf.Lerp(1f, 0.6f, progress);
        brush.Style(0.32f, 0.5f, 0.3f, NearFade);
        brush.Disc(to, brush.Limit(to, impact, 0.2f), GlowBrush.Light(color, 4f * force));
        brush.Disc(from, brush.Limit(from, impact * 0.5f, 0.1f), GlowBrush.Light(color, 2.5f * force));
    }

    // Une nouvelle forme, entre les mêmes extrémités.
    void BreakAll()
    {
        float length = Vector3.Distance(from, to);
        trunk[0] = from;
        trunk[segments] = to;
        Break(trunk, segments, Mathf.Min(length * 0.1f, 2f) + 0.05f);
        for (int i = 0; i <= segments / 2; i++)
        {
            Vector3 before = trunk[Mathf.Max(0, i * 2 - 1)], after = trunk[Mathf.Min(segments, i * 2 + 1)];
            calm[i] = trunk[i * 2] * 0.5f + (before + after) * 0.25f;
        }

        branchCount = length < 2.5f ? 1 : Random.Range(1, MaxBranches + 1);
        Vector3 axis = (to - from) / Mathf.Max(0.01f, length);

        for (int i = 0; i < branchCount; i++)
        {
            // Les embranchements partent d'un coude, vers l'avant, comme une fourche.
            Vector3 start = trunk[Mathf.Clamp(Mathf.RoundToInt(segments * Random.Range(0.15f, 0.72f)), 1, segments - 1)];
            Vector3 aside = Vector3.Cross(axis, Random.onUnitSphere).normalized;
            Vector3 direction = (axis + aside * Random.Range(0.55f, 1.25f)).normalized;
            float reach = Mathf.Min(length * Random.Range(0.16f, 0.34f), 9f);

            branches[i][0] = start;
            branches[i][BranchSegments] = start + direction * reach;
            branchWidths[i] = Random.Range(0.4f, 0.65f);
            Break(branches[i], BranchSegments, reach * 0.12f);
        }
    }

    // Casse une ligne droite : on écarte son milieu, puis le milieu de chaque moitié, et ainsi de suite.
    public static void Break(Vector3[] points, int segments, float amplitude)
    {
        Vector3 axis = (points[segments] - points[0]).normalized;
        Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        Vector3 other = Vector3.Cross(axis, side);

        for (int step = segments; step > 1; step /= 2)
        {
            int half = step / 2;
            for (int i = half; i < segments; i += step)
            {
                // Le long de l'axe aussi, un peu : des morceaux de longueurs inégales font moins « ressort ».
                Vector3 before = points[i - half], after = points[i + half];
                Vector3 middle = Vector3.LerpUnclamped(before, after, Random.Range(0.36f, 0.64f));
                float angle = Random.value * Mathf.PI * 2f;
                points[i] = middle + (side * Mathf.Cos(angle) + other * Mathf.Sin(angle)) * (amplitude * Random.Range(0.4f, 1f));
            }

            amplitude *= 0.54f;
        }
    }
}
