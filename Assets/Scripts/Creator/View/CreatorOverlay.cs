using TMPro;
using UnityEngine;

/// <summary>Ce qui s'écrit par-dessus la scène du créateur : la valeur près de la souris, le rectangle de sélection, une étiquette dans le décor.</summary>
public class CreatorOverlay
{
    readonly RectTransform root;
    readonly NeonFrame valueFrame;
    readonly TextMeshProUGUI value;
    readonly NeonFrame marquee;
    readonly TextMeshProUGUI tag;
    string shownValue;
    string shownTag;

    public CreatorOverlay()
    {
        root = NeonUI.CreateCanvas("Repères du créateur", NeonUI.HudOrder - 1, false);

        marquee = NeonUI.Panel(root, NeonStyle.Cyan);
        marquee.Cut = 0f;
        marquee.Corner = false;
        marquee.GlowSize = 10f;
        marquee.BorderWidth = 1.5f;
        marquee.SetFill(NeonStyle.Fade(NeonStyle.Cyan, 0.14f), NeonStyle.Fade(NeonStyle.Cyan, 0.07f));
        marquee.raycastTarget = false;
        marquee.Show(false);

        tag = NeonUI.Label(root, "", 24f, NeonStyle.Green);
        tag.alignment = TextAlignmentOptions.Center;
        tag.overflowMode = TextOverflowModes.Overflow;
        tag.Glow(NeonStyle.Background, 1f);
        tag.Show(false);

        valueFrame = NeonUI.Panel(root, NeonStyle.Gold);
        valueFrame.Cut = 8f;
        valueFrame.Corner = false;
        valueFrame.GlowSize = 14f;
        valueFrame.raycastTarget = false;
        value = NeonUI.Label(valueFrame, "", 26f);
        value.alignment = TextAlignmentOptions.Center;
        value.overflowMode = TextOverflowModes.Overflow;
        valueFrame.Show(false);
    }

    public void Destroy()
    {
        if (root != null)
            Object.Destroy(root.gameObject);
    }

    /// <summary>Valeur à côté de la souris (null = rien).</summary>
    public void ShowValue(string text)
    {
        bool visible = !string.IsNullOrEmpty(text);
        if (valueFrame.gameObject.activeSelf != visible)
            valueFrame.Show(visible);
        if (!visible)
            return;

        if (shownValue != text)
        {
            shownValue = text;
            value.text = text;
        }

        float width = value.GetPreferredValues(text).x + 36f;
        Vector2 screen = NeonUI.ScreenSize;
        Vector2 at = CreatorInput.Pointer / NeonUI.ScreenScale + new Vector2(28f, 26f);
        at.x = Mathf.Min(at.x, screen.x - width - 8f);
        at.y = Mathf.Min(at.y, screen.y - 54f);
        valueFrame.Place(TextAnchor.LowerLeft, at.x, at.y, width, 46f);
    }

    /// <summary>Rectangle de sélection, en pixels de l'écran.</summary>
    public void ShowMarquee(Rect? pixels)
    {
        if (marquee.gameObject.activeSelf != pixels.HasValue)
            marquee.Show(pixels.HasValue);
        if (!pixels.HasValue)
            return;

        float scale = NeonUI.ScreenScale;
        Rect rect = pixels.Value;
        marquee.Place(TextAnchor.LowerLeft, rect.x / scale, rect.y / scale, Mathf.Max(2f, rect.width / scale), Mathf.Max(2f, rect.height / scale));
    }

    /// <summary>Étiquette accrochée à un point du décor (null = rien).</summary>
    public void ShowTag(Camera view, Vector3 point, string text)
    {
        Vector3 screen = string.IsNullOrEmpty(text) ? Vector3.back : view.WorldToScreenPoint(point);
        bool visible = screen.z > 0f;
        if (tag.gameObject.activeSelf != visible)
            tag.Show(visible);
        if (!visible)
            return;

        if (shownTag != text)
        {
            shownTag = text;
            tag.text = text;
        }

        float scale = NeonUI.ScreenScale;
        tag.Place(TextAnchor.LowerLeft, screen.x / scale - 250f, screen.y / scale + 8f, 500f, 34f);
    }
}
