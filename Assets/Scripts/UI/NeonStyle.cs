using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Le style « néon metal » du jeu : une seule palette et deux polices, partagées par les menus,
/// l'affichage en jeu, les effets et le créateur de maps.
/// </summary>
public static class NeonStyle
{
    // ---------- Couleurs ----------

    public static readonly Color Background = new Color32(10, 6, 18, 255);
    public static readonly Color Panel = new Color32(21, 13, 36, 255);
    public static readonly Color PanelLight = new Color32(38, 24, 60, 255);

    public static readonly Color Pink = new Color32(255, 45, 130, 255);     // accent principal
    public static readonly Color Cyan = new Color32(45, 205, 255, 255);
    public static readonly Color Gold = new Color32(255, 205, 60, 255);
    public static readonly Color Orange = new Color32(255, 120, 30, 255);
    public static readonly Color Green = new Color32(150, 255, 70, 255);
    public static readonly Color Violet = new Color32(138, 77, 255, 255);

    public static readonly Color Text = new Color32(255, 244, 232, 255);
    public static readonly Color TextDim = new Color32(169, 155, 194, 255);
    public static readonly Color Danger = new Color32(255, 59, 78, 255);
    public static readonly Color Success = new Color32(124, 255, 107, 255);

    // Résultats du rythme
    public static readonly Color Perfect = Gold;
    public static readonly Color Good = new Color32(110, 235, 200, 255);
    public static readonly Color Miss = Danger;

    // ---------- Polices ----------

    // Polices livrées avec Windows : rien à ajouter au projet. Si l'une manque, celle du projet la remplace.
    static TMP_FontAsset titleFont;
    static TMP_FontAsset textFont;

    /// <summary>Titres et gros chiffres (Impact).</summary>
    public static TMP_FontAsset TitleFont => titleFont != null ? titleFont : titleFont = LoadWindowsFont("impact.ttf", 90, 16);

    /// <summary>Tout le reste (Bahnschrift).</summary>
    public static TMP_FontAsset TextFont => textFont != null ? textFont : textFont = LoadWindowsFont("bahnschrift.ttf", 72, 8);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        titleFont = null;
        textFont = null;
        fallbacks = null;
        GlowMaterials.Clear();
        glowTemplate = null;
    }

    // Caractère absent de la police : on le cherche dans celle du projet, puis dans celles de Windows
    // (japonais, coréen, chinois, symboles) pour les noms de musiques et de maps.
    static List<TMP_FontAsset> Fallbacks(TMP_FontAsset project)
    {
        if (fallbacks != null)
            return fallbacks;

        fallbacks = new List<TMP_FontAsset>();
        if (project != null)
            fallbacks.Add(project);

        foreach (string file in new[] { "msgothic.ttc", "malgun.ttf", "msyh.ttc", "seguisym.ttf" })
        {
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), file);
            TMP_FontAsset font = File.Exists(path) ? TMP_FontAsset.CreateFontAsset(path, 0, 48, 6, GlyphRenderMode.SDFAA, 512, 512) : null;
            if (font == null)
                continue;
            font.name = Path.GetFileNameWithoutExtension(file);
            fallbacks.Add(font);
        }

        return fallbacks;
    }

    static List<TMP_FontAsset> fallbacks;

    static TMP_FontAsset LoadWindowsFont(string fileName, int size, int padding)
    {
        TMP_FontAsset fallback = TMP_Settings.defaultFontAsset;

        try
        {
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), fileName);
            if (File.Exists(path))
            {
                TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(path, 0, size, padding, GlyphRenderMode.SDFAA, 1024, 1024);
                if (font != null)
                {
                    font.name = Path.GetFileNameWithoutExtension(fileName);
                    font.fallbackFontAssetTable = Fallbacks(fallback);
                    return font;
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Police " + fileName + " non chargée : " + e.Message);
        }

        return fallback;
    }

    // ---------- Texte lumineux ----------

    /// <summary>Matériau modèle des textes à lueur (dans Resources, créé par UiSetup) : il garde la lueur dans le build.</summary>
    public const string GlowTemplateName = "NeonTexteLueur";

    static readonly Dictionary<(TMP_FontAsset font, Color32 color, int strength), Material> GlowMaterials =
        new Dictionary<(TMP_FontAsset font, Color32 color, int strength), Material>();
    static Material glowTemplate;

    /// <summary>Entoure un texte d'une lueur néon.</summary>
    /// <param name="strength">De 0 (aucune) à 1 (forte).</param>
    public static void SetTextGlow(TMP_Text text, Color color, float strength = 0.6f)
    {
        if (text == null || text.font == null)
            return;

        text.fontSharedMaterial = strength > 0f ? GlowMaterial(text.font, color, strength) : text.font.material;
    }

    // Un matériau par couleur et par force, partagé par tous les textes qui l'utilisent.
    static Material GlowMaterial(TMP_FontAsset font, Color color, float strength)
    {
        var key = (font, (Color32)color, Mathf.RoundToInt(Mathf.Clamp01(strength) * 20f));
        if (GlowMaterials.TryGetValue(key, out Material found) && found != null)
            return found;

        if (glowTemplate == null)
            glowTemplate = Resources.Load<Material>(GlowTemplateName);

        // Le modèle manque (UiSetup jamais lancé) : le texte s'affiche quand même, sans lueur.
        if (glowTemplate == null || font.atlasTexture == null)
            return font.material;

        Material source = font.material;
        Material material = new Material(glowTemplate) { name = font.name + " lueur", hideFlags = HideFlags.DontSave };
        material.EnableKeyword(ShaderUtilities.Keyword_Glow);
        material.SetTexture(ShaderUtilities.ID_MainTex, font.atlasTexture);
        foreach (string property in FontProperties)
            material.SetFloat(property, source.GetFloat(property));

        strength = key.Item3 / 20f;
        material.SetColor(ShaderUtilities.ID_GlowColor, Fade(color, Mathf.Lerp(0.25f, 0.75f, strength)));
        material.SetFloat(ShaderUtilities.ID_GlowOffset, 0f);
        material.SetFloat(ShaderUtilities.ID_GlowInner, 0.08f);
        material.SetFloat(ShaderUtilities.ID_GlowOuter, Mathf.Lerp(0.5f, 1f, strength));
        material.SetFloat(ShaderUtilities.ID_GlowPower, 0.6f);
        ShaderUtilities.UpdateShaderRatios(material);

        GlowMaterials[key] = material;
        return material;
    }

    // Ces valeurs dépendent de la police : elles viennent de son propre matériau.
    static readonly string[] FontProperties =
        { "_GradientScale", "_TextureWidth", "_TextureHeight", "_WeightNormal", "_WeightBold" };

    // ---------- Aides ----------

    /// <summary>La même couleur, avec une autre opacité.</summary>
    public static Color Fade(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    /// <summary>Couleur « plus lumineuse que blanche » : elle bave grâce au bloom de la caméra (effets 3D seulement).</summary>
    public static Color Glow(Color color, float intensity = 3f)
    {
        return new Color(color.r * intensity, color.g * intensity, color.b * intensity, color.a);
    }
}
