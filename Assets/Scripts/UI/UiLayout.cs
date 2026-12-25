using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mise en page en une ligne : chaque aide renvoie l'élément, on peut donc les enchaîner.
/// <code>NeonUI.Button(ligne, "Jouer", Play).Width(300).Height(72).Tip("Lance la map");</code>
/// Toutes les tailles sont en px d'un écran 1920×1080.
/// </summary>
public static class UiLayout
{
    public static RectTransform Rect(this Component element)
    {
        return (RectTransform)element.transform;
    }

    // ---------- Placement libre (hors d'une colonne ou d'une ligne) ----------

    /// <summary>Remplit le parent, avec des marges.</summary>
    public static T Stretch<T>(this T element, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f) where T : Component
    {
        RectTransform rect = element.Rect();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
        return element;
    }

    /// <summary>
    /// Accroche l'élément à un coin, un bord ou au centre du parent. x et y sont la distance à ce bord, vers
    /// l'intérieur (au centre : x vers la droite, y vers le haut).
    /// </summary>
    public static T Place<T>(this T element, TextAnchor corner, float x, float y, float width, float height) where T : Component
    {
        Vector2 anchor = AnchorOf(corner);
        RectTransform rect = element.Rect();
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(anchor.x > 0.9f ? -x : x, anchor.y > 0.9f ? -y : y);
        return element;
    }

    /// <summary>Bande collée en haut du parent.</summary>
    public static T DockTop<T>(this T element, float height, float left = 0f, float top = 0f, float right = 0f) where T : Component
    {
        return element.Dock(new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(left, -top - height), new Vector2(-right, -top));
    }

    /// <summary>Bande collée en bas du parent.</summary>
    public static T DockBottom<T>(this T element, float height, float left = 0f, float bottom = 0f, float right = 0f) where T : Component
    {
        return element.Dock(new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(left, bottom), new Vector2(-right, bottom + height));
    }

    /// <summary>Bande collée à gauche du parent.</summary>
    public static T DockLeft<T>(this T element, float width, float top = 0f, float bottom = 0f, float left = 0f) where T : Component
    {
        return element.Dock(new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(left, bottom), new Vector2(left + width, -top));
    }

    /// <summary>Bande collée à droite du parent.</summary>
    public static T DockRight<T>(this T element, float width, float top = 0f, float bottom = 0f, float right = 0f) where T : Component
    {
        return element.Dock(new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-right - width, bottom), new Vector2(-right, -top));
    }

    static T Dock<T>(this T element, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax) where T : Component
    {
        RectTransform rect = element.Rect();
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return element;
    }

    static Vector2 AnchorOf(TextAnchor corner)
    {
        int index = (int)corner;    // de haut en bas, puis de gauche à droite
        return new Vector2(index % 3 * 0.5f, 1f - index / 3 * 0.5f);
    }

    // ---------- Taille dans une colonne, une ligne ou une liste ----------

    /// <summary>Largeur fixe.</summary>
    public static T Width<T>(this T element, float width) where T : Component
    {
        LayoutElement layout = Element(element);
        layout.minWidth = layout.preferredWidth = width;
        layout.flexibleWidth = 0f;
        if (element.TryGetComponent(out NeonButton button))
            button.AutoWidth = false;

        element.Rect().SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        return element;
    }

    /// <summary>Hauteur fixe.</summary>
    public static T Height<T>(this T element, float height) where T : Component
    {
        LayoutElement layout = Element(element);
        layout.minHeight = layout.preferredHeight = height;
        layout.flexibleHeight = 0f;
        element.Rect().SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        return element;
    }

    /// <summary>Prend la largeur qui reste (à partager selon le poids si plusieurs éléments la demandent).</summary>
    public static T FillWidth<T>(this T element, float weight = 1f) where T : Component
    {
        LayoutElement layout = Element(element);
        layout.minWidth = 0f;
        layout.preferredWidth = 0f;
        layout.flexibleWidth = weight;
        if (element.TryGetComponent(out NeonButton button))
            button.AutoWidth = false;
        return element;
    }

    /// <summary>Prend la hauteur qui reste.</summary>
    public static T FillHeight<T>(this T element, float weight = 1f) where T : Component
    {
        LayoutElement layout = Element(element);
        layout.minHeight = 0f;
        layout.preferredHeight = 0f;
        layout.flexibleHeight = weight;
        return element;
    }

    /// <summary>Ajuste la hauteur de l'élément à son contenu (hors d'une colonne : fenêtre, bulle...).</summary>
    public static T FitHeight<T>(this T element) where T : Component
    {
        if (!element.TryGetComponent(out ContentSizeFitter fitter))
            fitter = element.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Accroché en haut, il grandit vers le bas (sinon il dépasserait autant au-dessus).
        RectTransform rect = element.Rect();
        if (rect.anchorMin.y >= 1f)
            rect.pivot = new Vector2(rect.pivot.x, 1f);
        return element;
    }

    /// <summary>L'élément reste dans la colonne ou la ligne, mais n'y prend plus de place : à poser avec Place ou Stretch.</summary>
    public static T Free<T>(this T element) where T : Component
    {
        Element(element).ignoreLayout = true;
        return element;
    }

    /// <summary>
    /// Pour les panneaux étroits : dans ce groupe, les réglages ajoutés ensuite mettent leur nom au-dessus de leur
    /// commande plutôt qu'à côté.
    /// </summary>
    public static T StackedRows<T>(this T group) where T : Component
    {
        if (!group.TryGetComponent(out UiStackedRows _))
            group.gameObject.AddComponent<UiStackedRows>();
        return group;
    }

    static LayoutElement Element(Component element)
    {
        return element.TryGetComponent(out LayoutElement layout) ? layout : element.gameObject.AddComponent<LayoutElement>();
    }

    // ---------- Divers ----------

    /// <summary>Info-bulle au survol (null ou vide : aucune).</summary>
    public static T Tip<T>(this T element, string text) where T : Component
    {
        if (!element.TryGetComponent(out NeonTooltip tooltip))
        {
            if (string.IsNullOrEmpty(text))
                return element;
            tooltip = element.gameObject.AddComponent<NeonTooltip>();

            // Un texte ou une image ne sent pas la souris d'habitude.
            if (element.TryGetComponent(out Graphic graphic))
                graphic.raycastTarget = true;
        }

        tooltip.Text = text;
        return element;
    }

    /// <summary>Montre ou cache l'élément (caché, il ne prend plus de place).</summary>
    public static T Show<T>(this T element, bool visible) where T : Component
    {
        if (element.gameObject.activeSelf != visible)
            element.gameObject.SetActive(visible);
        return element;
    }

    /// <summary>Lueur néon autour d'un texte.</summary>
    public static T Glow<T>(this T text, Color color, float strength = 0.6f) where T : TMP_Text
    {
        NeonStyle.SetTextGlow(text, color, strength);
        return text;
    }

    /// <summary>Supprime tout le contenu d'un groupe, pour le remplir à nouveau.</summary>
    public static T Clear<T>(this T group) where T : Component
    {
        Transform parent = group.transform;
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            GameObject child = parent.GetChild(i).gameObject;
            // Détaché tout de suite : sinon il compterait encore dans la mise en page jusqu'à la fin de l'image.
            child.SetActive(false);
            child.transform.SetParent(null, false);
            Object.Destroy(child);
        }

        return group;
    }
}
