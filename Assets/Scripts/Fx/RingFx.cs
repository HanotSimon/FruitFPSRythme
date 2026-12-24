using UnityEngine;

/// <summary>Un anneau de néon qui s'ouvre d'un coup, avec une traîne de lumière à l'intérieur.</summary>
public class RingFx : FxItem
{
    Vector3 center;
    Vector3 normal;
    Color color;
    float startRadius;
    float endRadius;

    public void Set(Vector3 center, Vector3 normal, Color color, float startRadius, float endRadius)
    {
        this.center = center;
        this.normal = normal;
        this.color = color;
        this.startRadius = startRadius;
        this.endRadius = endRadius;
    }

    public override void Draw(GlowBrush brush)
    {
        float progress = Progress;
        float opened = FxEase.OutCubic(progress);
        float radius = Mathf.Lerp(startRadius, endRadius, opened);
        float big = Mathf.Max(startRadius, endRadius);
        float left = 1f - progress;

        brush.Style(0.28f, 0.75f, 0f, 0.6f);
        float width = (0.1f + big * 0.055f) * Mathf.Lerp(1f, 0.25f, progress);
        brush.Ring(center, normal, radius, width, GlowBrush.Light(color, 4.5f * left + 0.6f), 56);

        // La traîne reste derrière le bord, du côté d'où vient l'anneau.
        brush.Style(0f, 0.75f, 0.25f, 0.6f);
        float wake = Mathf.Lerp(0.75f, 0.35f, progress) * radius;
        brush.Wash(center, normal, radius - wake, radius, GlowBrush.Fade(GlowBrush.Light(color, 1.4f), left * left * 0.7f), 56);
    }
}
