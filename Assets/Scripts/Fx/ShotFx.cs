using UnityEngine;

/// <summary>
/// Un point du monde, qui suit la caméra s'il en est tout près : la flamme d'un tir ne doit pas rester sur place
/// quand le joueur dashe.
/// </summary>
public struct FxAnchor
{
    const float HandDistance = 3f;

    Transform follow;
    Vector3 point;

    public FxAnchor(Vector3 world, Transform camera)
    {
        bool close = camera != null && (world - camera.position).sqrMagnitude < HandDistance * HandDistance;
        follow = close ? camera : null;
        point = close ? camera.InverseTransformPoint(world) : world;
    }

    public Vector3 Position => follow != null ? follow.TransformPoint(point) : point;
}

/// <summary>Traînée d'une balle : un trait plein, dont la queue rattrape aussitôt la cible.</summary>
public class TracerFx : FxItem
{
    FxAnchor from;
    Vector3 to;
    Color color;
    float width;

    public void Set(FxAnchor from, Vector3 to, Color color, float width)
    {
        this.from = from;
        this.to = to;
        this.color = color;
        this.width = width;
    }

    public override void Draw(GlowBrush brush)
    {
        float progress = Progress;
        Vector3 start = from.Position;
        // Le trait entier reste une ou deux images, le temps d'être vu, puis sa queue file vers la cible.
        Vector3 tail = Vector3.Lerp(start, to, FxEase.OutCubic((progress - 0.25f) * 1.2f));
        float force = 1f - progress * 0.7f;

        brush.Style(0f, 0.4f, 0f, 0.8f);
        brush.Line(tail, to, width * 3f, width * 9f, GlowBrush.Fade(GlowBrush.Light(color, 0.8f * force), 0.4f), GlowBrush.Light(color, 1.1f * force));

        brush.Style(0.42f, 0.8f, 0f, 0.5f);
        brush.Line(tail, to, width * 0.8f, width * 2.6f, GlowBrush.Fade(GlowBrush.Light(color, 3f * force), 0.6f), GlowBrush.Light(color, 5f * force));
    }
}

/// <summary>Flamme au bout du canon : une étoile courte et irrégulière, différente à chaque tir.</summary>
public class MuzzleFx : FxItem
{
    const int MaxRays = 7;

    readonly float[] angles = new float[MaxRays];
    readonly float[] lengths = new float[MaxRays];

    FxAnchor anchor;
    Vector3 direction;
    Color color;
    float size;
    int rays;

    public void Set(FxAnchor anchor, Vector3 direction, Color color, float size)
    {
        this.anchor = anchor;
        this.direction = direction.normalized;
        this.color = color;
        this.size = size;

        rays = Random.Range(5, MaxRays + 1);
        float first = Random.value * Mathf.PI * 2f;
        for (int i = 0; i < rays; i++)
        {
            angles[i] = first + (i + Random.Range(-0.28f, 0.28f)) / rays * Mathf.PI * 2f;
            // Une pointe sur deux est nettement plus longue : une étoile, pas une fleur.
            lengths[i] = i % 2 == 0 ? Random.Range(0.8f, 1.15f) : Random.Range(0.35f, 0.6f);
        }
    }

    public override void Draw(GlowBrush brush)
    {
        float progress = Progress;
        Vector3 center = anchor.Position;
        Vector3 toEye = (brush.Eye - center).normalized;
        Vector3 x = Vector3.Cross(Vector3.up, toEye).normalized;
        Vector3 y = Vector3.Cross(toEye, x);

        float force = 1f - progress * progress;
        float open = Mathf.Lerp(0.75f, 1.1f, FxEase.OutCubic(progress * 2f));
        float reach = 0.24f * size * open;

        // Pas de fondu devant la caméra : le canon est toujours à portée de main.
        brush.Style(0.3f, 0.45f, 0f, 0f);
        brush.Disc(center, reach * 0.85f, GlowBrush.Light(color, 3f * force));

        brush.Style(0.5f, 0.6f, 0f, 0f);
        Color ray = GlowBrush.Light(color, 6f * force);
        for (int i = 0; i < rays; i++)
        {
            Vector3 outward = x * Mathf.Cos(angles[i]) + y * Mathf.Sin(angles[i]);
            brush.Spike(center, center + outward * (reach * lengths[i]), reach * 0.24f, ray, 0.2f);
        }

        // Le jet part aussi vers l'avant, dans l'axe du tir.
        brush.Spike(center, center + direction * (reach * 2.6f), reach * 0.42f, ray, 0.2f);
    }
}
