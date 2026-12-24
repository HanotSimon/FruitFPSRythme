using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Petits outils pour construire l'affichage en jeu par code : zones de l'écran, textes, nombres.</summary>
public static class HudKit
{
    static readonly Color OutlineColor = new Color32(12, 5, 22, 255);

    // Un matériau « contour sombre » par police, partagé par tous les textes simples.
    static Material titleMaterial;
    static Material labelMaterial;

    static readonly char[] Buffer = new char[160];
    static int start;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        titleMaterial = null;
        labelMaterial = null;
    }

    // ---------- Zones ----------

    /// <summary>Une zone vide, accrochée à un point de l'écran (0,0 = en bas à gauche ; 1,1 = en haut à droite).</summary>
    public static RectTransform Area(string name, Transform parent, Vector2 anchor, Vector2 position)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = position;
        return rect;
    }

    /// <summary>Une couche plein écran avec son propre Canvas : ce qui bouge dedans ne fait pas recalculer les autres.</summary>
    public static CanvasGroup Layer(string name, Transform parent)
    {
        // Le Canvas vient après le parent : créé à la racine, il imposerait sa propre taille à la zone.
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>());
        go.AddComponent<Canvas>();

        CanvasGroup group = go.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        return group;
    }

    /// <summary>Étire un élément sur tout son parent.</summary>
    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    // ---------- Textes ----------

    /// <summary>Titre ou gros chiffre : Impact penché, contour sombre.</summary>
    public static TextMeshProUGUI Title(string name, Transform parent, float size, Color color,
                                        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        TextMeshProUGUI text = CreateText(name, parent);
        StyleTitle(text, size, color, alignment);
        return text;
    }

    /// <summary>Petit texte courant, contour sombre.</summary>
    public static TextMeshProUGUI Label(string name, Transform parent, float size, Color color,
                                        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        TextMeshProUGUI text = CreateText(name, parent);
        Style(text, NeonStyle.TextFont, ref labelMaterial, size, color, alignment);
        return text;
    }

    /// <summary>Donne le style des titres à un texte qui existe déjà.</summary>
    public static void StyleTitle(TextMeshProUGUI text, float size, Color color, TextAlignmentOptions alignment)
    {
        Style(text, NeonStyle.TitleFont, ref titleMaterial, size, color, alignment);
        text.fontStyle = FontStyles.Italic;
    }

    static TextMeshProUGUI CreateText(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);

        // Une boîte de taille nulle : le texte s'étale à partir de son point d'accroche.
        go.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
        return go.AddComponent<TextMeshProUGUI>();
    }

    static void Style(TextMeshProUGUI text, TMP_FontAsset font, ref Material shared, float size, Color color,
                      TextAlignmentOptions alignment)
    {
        text.font = font;
        text.fontSharedMaterial = OutlineMaterial(font, ref shared);
        text.enableAutoSizing = false;
        text.fontSize = size;
        text.fontStyle = FontStyles.Normal;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        text.canvasRenderer.cullTransparentMesh = true;
    }

    // Contour et ombre toujours activés ensemble : c'est la variante du shader présente dans le build
    // (celle du matériau « LiberationSans SDF - Drop Shadow » de TextMeshPro).
    static Material OutlineMaterial(TMP_FontAsset font, ref Material shared)
    {
        if (shared != null && shared.mainTexture == font.material.mainTexture)
            return shared;

        shared = new Material(font.material) { name = font.name + " (contour)" };
        shared.EnableKeyword(ShaderUtilities.Keyword_Outline);
        shared.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        shared.SetFloat(ShaderUtilities.ID_FaceDilate, 0.1f);
        shared.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.2f);
        shared.SetColor(ShaderUtilities.ID_OutlineColor, OutlineColor);
        shared.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.02f, 0f, 0.05f, 0.8f));
        shared.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
        shared.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
        shared.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.35f);
        shared.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.6f);
        return shared;
    }

    /// <summary>Change l'opacité d'un texte sans le recalculer.</summary>
    public static void SetAlpha(TextMeshProUGUI text, float alpha)
    {
        text.canvasRenderer.SetAlpha(alpha);
    }

    // ---------- Nombres ----------

    /// <summary>
    /// Écrit « 12 450 » sans rien allouer : les compteurs changent à chaque image.
    /// Tous les chiffres prennent la même place, sinon le nombre tremblerait en défilant.
    /// </summary>
    public static void SetNumber(TextMeshProUGUI text, int value, string before = "", string after = "")
    {
        // Le tampon se remplit en partant de la fin.
        start = Buffer.Length;
        Prepend(after);

        long rest = Mathf.Abs(value);
        int digits = 0;
        Prepend("</mspace>");
        do
        {
            if (digits > 0 && digits % 3 == 0)
            {
                Prepend("<mspace=0.54em>");
                Prepend("\u00A0");
                Prepend("</mspace>");
            }

            Buffer[--start] = (char)('0' + rest % 10);
            rest /= 10;
            digits++;
        }
        while (rest > 0);
        Prepend("<mspace=0.54em>");

        if (value < 0)
            Prepend("-");
        Prepend(before);

        text.SetCharArray(Buffer, start, Buffer.Length - start);
    }

    static void Prepend(string part)
    {
        for (int i = part.Length - 1; i >= 0 && start > 0; i--)
            Buffer[--start] = part[i];
    }

    // ---------- Mouvement ----------

    /// <summary>Glisse vers une valeur, vite au début puis doucement, quel que soit le nombre d'images par seconde.</summary>
    public static float Ease(float current, float target, float speed, float dt)
    {
        return Mathf.Lerp(current, target, 1f - Mathf.Exp(-speed * dt));
    }

    /// <summary>De 0 à 1 : part vite, arrive en douceur.</summary>
    public static float EaseOut(float t)
    {
        t = 1f - Mathf.Clamp01(t);
        return 1f - t * t * t;
    }
}

/// <summary>Un ressort : la valeur dépasse un peu sa cible avant de s'y caler.</summary>
public struct Spring
{
    public float value;
    float speed;

    public void Tick(float target, float stiffness, float damping, float dt)
    {
        speed += ((target - value) * stiffness - speed * damping) * dt;
        value += speed * dt;
    }

    public void Kick(float impulse)
    {
        speed += impulse;
    }
}
