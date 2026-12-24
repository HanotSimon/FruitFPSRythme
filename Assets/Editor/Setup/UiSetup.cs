using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Prépare le seul asset de l'interface : le matériau des textes lumineux. Un build ne garde que les variantes
/// de shader citées par un asset, d'où ce fichier avec la lueur déjà allumée.
/// </summary>
public static class UiSetup
{
    const string GlowPath = "Assets/Resources/" + NeonStyle.GlowTemplateName + ".mat";

    public static void Run(GameAssets assets)
    {
        Material glow = ProjectSetup.LoadOrCreateMaterial(GlowPath, "TextMeshPro/Distance Field");
        if (glow == null)
            return;

        ShaderUtilities.GetShaderPropertyIDs();
        if (!glow.IsKeywordEnabled(ShaderUtilities.Keyword_Glow))
        {
            glow.EnableKeyword(ShaderUtilities.Keyword_Glow);
            EditorUtility.SetDirty(glow);
        }
    }
}
