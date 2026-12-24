using UnityEngine;

/// <summary>
/// Éclair animé pour l'interface : séparateurs, transitions, survols importants. Il va du bord gauche au bord droit
/// de son rectangle (voir <see cref="From"/> et <see cref="To"/> pour un autre trajet).
/// </summary>
public class NeonBolt : NeonGraphic
{
    public Color Neon = NeonStyle.Cyan;
    [Tooltip("Épaisseur du trait, en px.")]
    public float Thickness = 2.5f;
    [Tooltip("Amplitude des cassures, en px.")]
    public float Jag = 14f;
    [Tooltip("Changements de forme par seconde (0 = figé).")]
    public float Changes = 14f;
    [Tooltip("Lumière permanente, de 0 à 1. À 0, on ne le voit que pendant un Strike.")]
    public float Rest = 1f;

    /// <summary>Départ et arrivée, en part du rectangle (0,0 en bas à gauche, 1,1 en haut à droite).</summary>
    public Vector2 From = new Vector2(0f, 0.5f);
    public Vector2 To = new Vector2(1f, 0.5f);

    int seed;
    float timer;
    float strike;
    float strikeSpeed = 4f;

    /// <summary>Coup d'éclair : très lumineux, puis il s'éteint.</summary>
    public void Strike(float seconds = 0.3f)
    {
        strike = 1f;
        strikeSpeed = 1f / Mathf.Max(0.03f, seconds);
        seed += 31;
        Redraw();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        seed = GetHashCode() & 0xFFFF;
    }

    void Update()
    {
        bool striking = strike > 0f;
        if (striking)
        {
            strike = Mathf.Max(0f, strike - Time.unscaledDeltaTime * strikeSpeed);
            Redraw();
        }
        else if (Rest <= 0f)
        {
            return;
        }

        float rate = striking ? Mathf.Max(Changes, 24f) : Changes;
        if (rate <= 0f)
            return;

        timer += Time.unscaledDeltaTime;
        if (timer < 1f / rate)
            return;

        timer = 0f;
        seed += 17;
        Redraw();
    }

    protected override void Draw(NeonPen pen)
    {
        float light = Mathf.Max(Rest, strike);
        if (light <= 0f)
            return;

        Rect r = rectTransform.rect;
        Vector2 a = new Vector2(Mathf.LerpUnclamped(r.xMin, r.xMax, From.x), Mathf.LerpUnclamped(r.yMin, r.yMax, From.y));
        Vector2 b = new Vector2(Mathf.LerpUnclamped(r.xMin, r.xMax, To.x), Mathf.LerpUnclamped(r.yMin, r.yMax, To.y));

        pen.Alpha = color.a * light;
        DrawBolt(pen, a, b, Jag * (1f + strike), seed, Thickness * (1f + strike * 1.5f), Neon, strike);
    }

    /// <summary>Un éclair au crayon : halo de couleur, cœur presque blanc et une petite branche.</summary>
    public static void DrawBolt(NeonPen pen, Vector2 a, Vector2 b, float jag, int seed, float width, Color neon, float heat)
    {
        pen.Glow(8f + width * 5f, 0.45f + 0.4f * heat);
        pen.Bolt(a, b, jag, seed, width * 1.8f, neon, width * 0.8f);

        Vector2 along = b - a;
        Vector2 across = new Vector2(-along.y, along.x).normalized;
        float where = 0.3f + 0.4f * NeonPen.Noise(seed + 3);
        Vector2 root = a + along * where;
        Vector2 end = root + along * 0.14f + across * (jag * (NeonPen.Noise(seed + 5) > 0.5f ? 3f : -3f));
        Vector2 bend = new Vector2(-(end - root).y, (end - root).x) * 0.12f;
        pen.From(root);
        pen.To(Vector2.Lerp(root, end, 0.4f) + bend);
        pen.To(Vector2.Lerp(root, end, 0.6f) - bend);
        pen.To(end);
        pen.Stroke(width, NeonStyle.Fade(neon, 0.7f), false, 0.3f);

        pen.Glow(0f, 0f);
        pen.Bolt(a, b, jag, seed, width * 0.7f, Color.Lerp(neon, Color.white, 0.8f), width * 0.3f);
    }
}
