using UnityEngine;

/// <summary>
/// Jauge de vitesse : des graduations en arc sous le viseur, qui s'allument avec le multiplicateur,
/// du blanc (×1) au rose (×2) puis à l'or (×3).
/// </summary>
public class SpeedGauge : NeonGraphic
{
    const int Ticks = 21;
    const float From = -142f;
    const float To = -38f;

    /// <summary>Distance au viseur : juste à l'extérieur des zones de tolérance.</summary>
    public float radius = 118f;
    /// <summary>De 0 (à l'arrêt) à 1 (à fond).</summary>
    public float level;
    /// <summary>1 juste après un palier, puis retombe.</summary>
    public float flash;

    float drawnLevel = -1f;
    float drawnFlash;
    float drawnRadius;

    void LateUpdate()
    {
        SpeedMeter speed = SpeedMeter.Instance;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        level = HudKit.Ease(level, speed != null ? speed.Level : 0f, 18f, dt);
        flash = Mathf.MoveTowards(flash, 0f, dt * 2.5f);

        BeatUI circles = GameHud.Instance != null ? GameHud.Instance.Circles : null;
        if (circles != null)
            radius = Mathf.Clamp(circles.goodOuter + 15f, 112f, 170f);

        // Rien n'a bougé à l'œil : rien à redessiner.
        if (Mathf.Abs(level - drawnLevel) < 0.002f && Mathf.Approximately(flash, drawnFlash)
            && Mathf.Approximately(radius, drawnRadius))
            return;

        drawnLevel = level;
        drawnFlash = flash;
        drawnRadius = radius;
        Redraw();
    }

    /// <summary>Couleur de la vitesse : elle chauffe du blanc au rose, puis à l'or.</summary>
    public static Color Heat(float level)
    {
        return level < 0.5f
            ? Color.Lerp(NeonStyle.Text, NeonStyle.Pink, level * 2f)
            : Color.Lerp(NeonStyle.Pink, NeonStyle.Gold, level * 2f - 1f);
    }

    protected override void Draw(NeonPen pen)
    {
        float lit = level * (Ticks - 1);

        for (int i = 0; i < Ticks; i++)
        {
            bool major = i % 10 == 0;                               // ×1, ×2, ×3
            float on = Mathf.Clamp01(lit - i + 1f);
            if (level < 0.01f)
                on = 0f;

            Color color = Color.Lerp(NeonStyle.Text, Heat(i / (Ticks - 1f)), on);
            float length = (major ? 13f : 7f) + 5f * flash * on;

            pen.Place(Vector2.zero, Mathf.Lerp(From, To, i / (Ticks - 1f)));
            pen.Alpha = Mathf.Lerp(major ? 0.38f : 0.24f, 0.9f, on);
            pen.Shadow(0.8f, 3f);
            pen.Glow(6f + 6f * flash, on * (0.35f + 0.5f * flash));
            pen.Line(new Vector2(radius, 0f), new Vector2(radius + length, 0f), major ? 3f : 2.2f, color);
        }
    }
}
