using UnityEngine;

/// <summary>
/// Le cadre de toute l'interface : fond en dégradé, coins coupés à 45°, liseré néon et halo.
/// Modifier ses réglages puis appeler <see cref="NeonGraphic.Redraw"/>.
/// </summary>
public class NeonFrame : NeonGraphic
{
    [Header("Fond")]
    public Color FillTop = NeonStyle.PanelLight;
    public Color FillBottom = NeonStyle.Panel;

    [Header("Liseré")]
    public Color Border = NeonStyle.Violet;
    public float BorderWidth = 2f;
    [Tooltip("Largeur du halo.")]
    public float GlowSize = 18f;
    [Tooltip("Force du halo, de 0 à 1.")]
    public float GlowStrength = 0.3f;

    [Header("Forme")]
    [Tooltip("Taille des coins coupés (0 = rectangle).")]
    public float Cut = 12f;
    [Tooltip("Penche les côtés vers la droite, à la place des coins coupés.")]
    public float Lean;

    [Header("Décorations")]
    [Tooltip("Coin supérieur gauche souligné d'un trait épais.")]
    public bool Corner;
    [Tooltip("Petites barres penchées en haut à droite.")]
    public int Slashes;
    [Tooltip("Reflet qui traverse le cadre, de 0 à 1 (0 ou 1 = invisible).")]
    public float Shine;

    /// <summary>Change le fond d'un coup.</summary>
    public void SetFill(Color top, Color bottom)
    {
        FillTop = top;
        FillBottom = bottom;
        Redraw();
    }

    public void SetBorder(Color border, float glow)
    {
        Border = border;
        GlowStrength = glow;
        Redraw();
    }

    protected override void Draw(NeonPen pen)
    {
        Rect r = rectTransform.rect;
        if (r.width < 2f || r.height < 2f)
            return;

        pen.Alpha = color.a;

        Outline(pen, r, 0f);
        pen.Fill(FillBottom, FillTop);

        DrawShine(pen, r);

        if (BorderWidth > 0f && Border.a > 0f)
        {
            pen.Glow(GlowSize, GlowStrength);
            Outline(pen, r, BorderWidth * 0.5f);
            pen.Stroke(BorderWidth, Border, true);
        }

        float cut = CutFor(r);
        if (Corner)
        {
            float long1 = Mathf.Min(70f, r.height * 0.3f);
            float long2 = Mathf.Min(150f, r.width * 0.3f);
            pen.From(r.xMin, r.yMax - cut - long1);
            pen.To(r.xMin, r.yMax - cut);
            pen.To(r.xMin + cut, r.yMax);
            pen.To(r.xMin + cut + long2, r.yMax);
            pen.Stroke(BorderWidth * 2.4f, Border);
        }

        if (Slashes > 0)
        {
            pen.Glow(GlowSize * 0.6f, GlowStrength);
            for (int i = 0; i < Slashes; i++)
            {
                pen.Slant(r.xMax - 34f - i * 15f, r.yMax - 5f, 7f, 10f, 10f);
                pen.Fill(NeonStyle.Fade(Border, Border.a * (1f - i / (Slashes + 1f))));
            }
        }
    }

    float CutFor(Rect r)
    {
        return Mathf.Min(Cut, r.width * 0.5f - 1f, r.height * 0.5f - 1f);
    }

    void Outline(NeonPen pen, Rect r, float inset)
    {
        float x = r.xMin + inset, y = r.yMin + inset;
        float width = r.width - inset * 2f, height = r.height - inset * 2f;
        float cut = CutFor(r);

        if (Lean != 0f)
            pen.Slant(x, y, width - Lean, height, Lean);
        else if (cut > 0.5f)
            pen.CutRect(x, y, width, height, cut);
        else
            pen.Slant(x, y, width, height, 0f);
    }

    // Le reflet garde sa largeur dans le cadre et s'éteint aux deux bouts : rien ne dépasse.
    void DrawShine(NeonPen pen, Rect r)
    {
        if (Shine <= 0f || Shine >= 1f)
            return;

        float lean = r.height * 0.6f;
        float band = Mathf.Min(r.width * 0.16f, 90f);
        float travel = r.width - lean - band - CutFor(r) * 2f;
        if (travel <= 0f)
            return;

        float x = r.xMin + CutFor(r) + travel * Shine;
        Color light = NeonStyle.Fade(Color.white, 0.22f * Mathf.Sin(Shine * Mathf.PI));
        pen.Slant(x, r.yMin + 1f, band, r.height - 2f, lean);
        pen.Fill(light);
        pen.Slant(x + band * 1.25f, r.yMin + 1f, band * 0.18f, r.height - 2f, lean);
        pen.Fill(light);
    }
}
