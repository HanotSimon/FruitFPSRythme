using UnityEngine;

/// <summary>
/// Le petit spectacle derrière un mot qui claque : un trait qui le souligne d'un coup, des éclairs aux deux bouts.
/// Sert aux « PERFECT » et au compte à rebours.
/// </summary>
public class WordSparks : NeonGraphic
{
    const float Duration = 0.42f;

    // Place et taille du mot
    public Vector2 center;
    public Vector2 half;
    public Color tint;
    /// <summary>1 = normal ; plus grand, les éclairs vont plus loin.</summary>
    public float power = 1f;
    public float age = 9f;
    public int seed;

    public void Play(Vector2 wordCenter, Vector2 wordHalfSize, Color wordColor, float strength = 1f)
    {
        center = wordCenter;
        half = wordHalfSize;
        tint = wordColor;
        power = strength;
        age = 0f;
        seed += 131;
        Redraw();
    }

    void LateUpdate()
    {
        if (age > Duration)
            return;

        age += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        Redraw();
    }

    protected override void Draw(NeonPen pen)
    {
        if (age >= Duration)
            return;

        float k = age / Duration;
        float grown = HudKit.EaseOut(k * 1.6f);
        Color bright = Color.Lerp(tint, Color.white, 0.5f);

        // Lueur derrière les lettres
        pen.Alpha = 1f - k;
        pen.Halo(center, half.x * 1.25f, NeonStyle.Fade(tint, 0.22f));

        // Le soulignement, penché comme les lettres
        pen.Alpha = 1f - k * k;
        pen.Shadow(0.6f, 5f);
        pen.Glow(12f * power, 0.7f);
        Vector2 middle = center + new Vector2(0f, -half.y - 6f);
        Vector2 reach = new Vector2(half.x * 1.15f * grown, 0f);
        pen.Line(middle - reach, middle + reach + new Vector2(14f, 4f), Mathf.Lerp(6f, 1.5f, k) * power, bright, 1f);

        // Les éclairs changent de forme plusieurs fois avant de s'éteindre.
        pen.Glow(11f, 0.7f);
        int shape = seed + Mathf.FloorToInt(age / 0.06f) * 17;
        pen.Alpha = 1f - k;
        for (int i = 0; i < 4; i++)
        {
            float side = i < 2 ? -1f : 1f;
            float up = i % 2 == 0 ? 1f : -1f;
            Vector2 from = center + new Vector2(side * (half.x + 8f), up * half.y * 0.35f);
            float length = Mathf.Lerp(45f, 95f, NeonPen.Noise(shape + i * 5)) * power;
            Vector2 to = from + new Vector2(side * length, up * length * Mathf.Lerp(0.15f, 0.6f, NeonPen.Noise(shape + i * 9)));
            pen.Bolt(from, to, 9f * power, shape + i * 31, 4f * power, bright);
        }
    }
}
