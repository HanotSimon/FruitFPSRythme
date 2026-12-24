using UnityEngine;

/// <summary>Les formes que sait dessiner le shader « PulpRiff/Glow » (même ordre que dans le shader).</summary>
public enum GlowShape
{
    Auto,       // traits et disques, bords doux
    Full,       // toute la surface éclaire
    Shell,      // coque autour d'un modèle : surtout les contours
    Ball,       // boule de feu
    Wave        // onde de choc projetée sur le décor
}

/// <summary>Un matériau lumineux par forme, copié une seule fois depuis celui de GameAssets.</summary>
public static class GlowMaterials
{
    public static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    public static readonly int Intensity = Shader.PropertyToID("_Intensity");
    public static readonly int Occlusion = Shader.PropertyToID("_Occlusion");
    public static readonly int Progress = Shader.PropertyToID("_Progress");

    // L'onde passe sous la boule, et la boule sous les traits dessinés au pinceau.
    const int WaveQueue = 3040;
    const int BallQueue = 3045;
    public const int BrushQueue = 3050;

    static readonly Material[] cache = new Material[5];
    static bool warned;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        System.Array.Clear(cache, 0, cache.Length);
        warned = false;
    }

    /// <summary>Le matériau partagé de cette forme (null si GameAssets n'est pas rempli). Ne pas le modifier : le copier.</summary>
    public static Material Get(GlowShape shape)
    {
        int index = (int)shape;
        if (cache[index] != null)
            return cache[index];

        Material source = GameAssets.Instance != null ? GameAssets.Instance.glowMaterial : null;
        if (source == null)
        {
            if (!warned)
                Debug.LogWarning("Effets : pas de matériau lumineux dans GameAssets (glowMaterial). Les éclairs et explosions seront invisibles.");
            warned = true;
            return null;
        }

        Material material = new Material(source) { name = "Glow " + shape };
        material.SetFloat("_Shape", index);
        material.SetColor(BaseColor, Color.white);
        material.SetFloat(Intensity, 1f);

        switch (shape)
        {
            case GlowShape.Shell:
                material.SetFloat("_Inflate", 0.04f);
                material.SetFloat(Occlusion, 0.35f);
                break;
            case GlowShape.Ball:
                material.SetFloat("_CoreWhite", 0.9f);
                material.SetFloat("_NearFade", 1.5f);
                material.SetFloat(Occlusion, 0.92f);
                material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Back);
                material.renderQueue = BallQueue;
                break;
            case GlowShape.Wave:
                // On dessine l'intérieur de la sphère, par-dessus tout : l'onde se voit aussi quand on est dedans.
                material.SetFloat("_CoreWhite", 0.5f);
                material.SetFloat(Occlusion, 0.8f);
                material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Front);
                material.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
                material.renderQueue = WaveQueue;
                break;
        }

        cache[index] = material;
        return material;
    }
}
