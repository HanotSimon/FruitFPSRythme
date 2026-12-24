using TMPro;
using UnityEngine;

/// <summary>
/// Base des réglages : un nom, et sa commande à droite (ou dessous, dans un groupe étroit marqué StackedRows).
/// Sans nom, la commande prend toute la place.
/// </summary>
public abstract class NeonRow : NeonWidget
{
    /// <summary>Part de la largeur laissée au nom quand la commande est à côté.</summary>
    const float LabelShare = 0.42f;
    const float StackedLabelHeight = 30f;

    public TextMeshProUGUI Label { get; private set; }

    /// <summary>La place de la commande.</summary>
    protected RectTransform Field { get; private set; }

    NeonFrame background;

    /// <param name="fieldWidth">Largeur d'une petite commande qui reste toujours à droite du nom (0 = commande large).</param>
    protected static T CreateRow<T>(Component parent, string label, string kind, float fieldWidth = 0f) where T : NeonRow
    {
        bool hasLabel = !string.IsNullOrEmpty(label);
        bool stacked = hasLabel && fieldWidth <= 0f && IsNarrow(parent);

        T row = CreateWidget<T>(parent, kind + " " + label, stacked ? NeonUI.RowHeight + StackedLabelHeight - 4f : NeonUI.RowHeight);

        row.background = NeonGraphic.Create<NeonFrame>("Survol", row.Body).Stretch(-10f, 0f, -10f, 0f);
        row.background.Cut = 8f;
        row.background.GlowStrength = 0f;
        row.background.BorderWidth = 0f;

        row.Field = NeonUI.NewRect("Commande", row.Body);
        if (hasLabel)
        {
            row.Label = NeonUI.Label(row.Body, label, stacked ? 22f : 24f);
            if (fieldWidth > 0f)
            {
                row.Label.Stretch(0f, 0f, fieldWidth + 12f, 0f);
                row.Field.DockRight(fieldWidth);
            }
            else if (stacked)
            {
                row.Label.DockTop(StackedLabelHeight);
                row.Field.Stretch(0f, StackedLabelHeight - 2f, 0f, 2f);
            }
            else
            {
                row.Label.Stretch();
                row.Label.rectTransform.anchorMax = new Vector2(LabelShare, 1f);
                row.Label.rectTransform.offsetMax = new Vector2(-12f, 0f);
                row.Field.anchorMin = new Vector2(LabelShare, 0f);
            }
        }

        return row;
    }

    protected static bool IsNarrow(Component parent)
    {
        return parent.GetComponentInParent<UiStackedRows>(true) != null;
    }

    protected override void Refresh()
    {
        float on = EaseOut(Hover);
        Color light = NeonStyle.Fade(NeonStyle.Violet, 0.16f * on);
        background.SetFill(light, light);
        if (Label != null)
            Label.color = Color.Lerp(NeonStyle.Text, Color.white, on);
    }

    /// <summary>La souris est-elle sur cette partie de la commande ?</summary>
    protected static bool Over(RectTransform area, Vector2 screenPoint, float margin = 0f)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screenPoint, null, out Vector2 local))
            return false;

        Rect r = area.rect;
        return local.x >= r.xMin - margin && local.x <= r.xMax + margin && local.y >= r.yMin - margin && local.y <= r.yMax + margin;
    }
}
