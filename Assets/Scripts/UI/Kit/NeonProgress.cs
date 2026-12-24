using UnityEngine;

/// <summary>Jauge néon, avec un repère d'objectif en option. À créer avec NeonUI.ProgressBar.</summary>
public class NeonProgress : NeonGraphic
{
    [Tooltip("Vitesse à laquelle la barre rejoint sa valeur (0 = tout de suite).")]
    public float Smoothing = 10f;

    Color neon = NeonStyle.Pink;
    float value, shown;
    float marker = -1f;

    /// <summary>De 0 à 1.</summary>
    public float Value
    {
        get => value;
        set => this.value = Mathf.Clamp01(value);
    }

    /// <summary>Position de l'objectif, de 0 à 1 (négatif : pas de repère).</summary>
    public float Marker
    {
        get => marker;
        set
        {
            marker = value;
            Redraw();
        }
    }

    public Color Neon
    {
        get => neon;
        set
        {
            neon = value;
            Redraw();
        }
    }

    /// <summary>Va à cette valeur sans animation.</summary>
    public void Jump(float newValue)
    {
        Value = newValue;
        shown = value;
        Redraw();
    }

    void Update()
    {
        if (shown == value)
            return;

        float t = Smoothing > 0f ? 1f - Mathf.Exp(-Smoothing * Time.unscaledDeltaTime) : 1f;
        shown = Mathf.Lerp(shown, value, t);
        if (Mathf.Abs(shown - value) < 0.0005f)
            shown = value;
        Redraw();
    }

    protected override void Draw(NeonPen pen)
    {
        Rect r = rectTransform.rect;
        float lean = r.height * 0.6f;
        float full = r.width - lean;
        if (full <= 0f)
            return;

        pen.Alpha = color.a;
        pen.Slant(r.xMin, r.yMin, full, r.height, lean);
        pen.Fill(NeonStyle.Background);

        if (shown > 0.001f)
        {
            pen.Slant(r.xMin, r.yMin, full * shown, r.height, lean);
            pen.Fill(Color.Lerp(neon, NeonStyle.Background, 0.25f), Color.Lerp(neon, Color.white, 0.25f));
            // Le bout de la barre brille.
            Vector2 tip = new Vector2(r.xMin + full * shown, r.yMin);
            pen.Glow(18f, 0.7f);
            pen.Line(tip, tip + new Vector2(lean, r.height), 3f, Color.Lerp(neon, Color.white, 0.6f));
        }

        pen.Glow(12f, 0.2f);
        pen.Slant(r.xMin, r.yMin, full, r.height, lean);
        pen.Stroke(1.5f, NeonStyle.Fade(neon, 0.7f), true);

        if (marker >= 0f && marker <= 1f)
        {
            Vector2 foot = new Vector2(r.xMin + full * marker, r.yMin);
            Vector2 slope = new Vector2(lean, r.height).normalized;
            pen.Glow(10f, 0.6f);
            pen.Line(foot - slope * 7f, foot + new Vector2(lean, r.height) + slope * 7f, 3f, Color.white);
        }
    }
}
