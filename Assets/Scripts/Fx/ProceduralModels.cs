using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Petits modèles générés par code (couteau...). Chaque maillage est fabriqué une seule fois, puis partagé.
/// Axes : +Z vers l'avant, +Y vers le haut.
/// </summary>
public static class ProceduralModels
{
    static Mesh sphere;
    static Mesh knifeBlade;
    static Mesh knifeDark;
    static Mesh knifeEdges;
    static MaterialPropertyBlock look;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        sphere = knifeBlade = knifeDark = knifeEdges = null;
        look = null;
    }

    /// <summary>Boule lisse de rayon 1.</summary>
    public static Mesh Sphere => sphere != null ? sphere : sphere = MeshSketch.Sphere(3);

    // ---------- Pièces ----------

    /// <summary>Une pièce pleine, éclairée par le décor.</summary>
    public static MeshRenderer AddSolid(Transform parent, string name, Mesh mesh, Color color)
    {
        MeshRenderer renderer = AddPart(parent, name, mesh, GameAssets.Instance != null ? GameAssets.Instance.solidMaterial : null);
        Paint(renderer, color);
        return renderer;
    }

    /// <summary>Une pièce de néon : lumière pure, qui déborde en halo.</summary>
    public static MeshRenderer AddNeon(Transform parent, string name, Mesh mesh, Color color, float intensity)
    {
        MeshRenderer renderer = AddPart(parent, name, mesh, GlowMaterials.Get(GlowShape.Full));
        Paint(renderer, NeonStyle.Glow(color, intensity));
        return renderer;
    }

    /// <summary>Change la couleur d'une pièce, sans créer de matériau.</summary>
    public static void Paint(Renderer renderer, Color color)
    {
        look ??= new MaterialPropertyBlock();
        look.SetColor(GlowMaterials.BaseColor, color);
        renderer.SetPropertyBlock(look);
    }

    static MeshRenderer AddPart(Transform parent, string name, Mesh mesh, Material material)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.layer = parent.gameObject.layer;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;

        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.enabled = material != null;        // sans matériau, Unity dessinerait la pièce en rose vif
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return renderer;
    }

    // ---------- Couteau ----------

    /// <summary>Couteau de lancer, lame vers l'avant (+Z), environ 0,6 m de long, sans collider.</summary>
    public static GameObject CreateKnife()
    {
        return CreateKnife(NeonStyle.Pink);
    }

    /// <summary>Le même couteau, avec des arêtes lumineuses de la couleur voulue.</summary>
    public static GameObject CreateKnife(Color edges)
    {
        if (knifeBlade == null)
            BuildKnife();

        GameObject knife = new GameObject("Knife");
        AddSolid(knife.transform, "Lame", knifeBlade, new Color(0.78f, 0.8f, 0.9f));
        AddSolid(knife.transform, "Manche", knifeDark, new Color(0.1f, 0.07f, 0.16f));
        AddNeon(knife.transform, "Arêtes", knifeEdges, edges, 2.6f);
        return knife;
    }

    // Le couteau tourne en vol autour de l'origine : elle est placée près de la garde, là où il s'équilibre.
    static void BuildKnife()
    {
        // Lame à dos cassé (« clip point ») : une vraie silhouette, même en noir sur blanc.
        Vector2[] blade =
        {
            new Vector2(0f, -0.034f), new Vector2(0.05f, -0.046f), new Vector2(0.2f, -0.046f), new Vector2(0.29f, -0.024f),
            new Vector2(0.35f, 0.02f), new Vector2(0.21f, 0.034f), new Vector2(0.17f, 0.045f), new Vector2(0f, 0.038f)
        };
        MeshSketch steel = new MeshSketch();
        steel.Extrude(blade, 0.02f, 0.019f);
        knifeBlade = steel.ToMesh("Couteau : lame");

        // Garde en pointes, manche cranté, pommeau taillé.
        MeshSketch dark = new MeshSketch();
        dark.Extrude(new[]
        {
            new Vector2(0.03f, -0.092f), new Vector2(0.01f, -0.03f), new Vector2(0.012f, 0.03f), new Vector2(0.035f, 0.085f),
            new Vector2(-0.012f, 0.05f), new Vector2(-0.024f, 0f), new Vector2(-0.012f, -0.055f)
        }, 0.042f, 0.008f);
        dark.Extrude(new[]
        {
            new Vector2(-0.015f, -0.026f), new Vector2(-0.015f, 0.028f), new Vector2(-0.12f, 0.022f), new Vector2(-0.2f, 0.03f),
            new Vector2(-0.215f, 0.01f), new Vector2(-0.215f, -0.022f), new Vector2(-0.2f, -0.036f), new Vector2(-0.12f, -0.026f)
        }, 0.034f, 0.009f);
        dark.Extrude(new[]
        {
            new Vector2(-0.21f, 0.03f), new Vector2(-0.235f, 0.036f), new Vector2(-0.262f, 0f), new Vector2(-0.235f, -0.036f), new Vector2(-0.21f, -0.03f)
        }, 0.044f, 0.01f);
        knifeDark = dark.ToMesh("Couteau : manche");

        // Un fil de néon sur tout le tour de la lame, et trois bagues sur le manche.
        MeshSketch neon = new MeshSketch();
        Vector3[] outline = new Vector3[blade.Length];
        for (int i = 0; i < blade.Length; i++)
            outline[i] = new Vector3(0f, blade[i].y * 1.06f, blade[i].x);
        neon.Tube(outline, 0.0045f, 5);
        for (int i = 0; i < 3; i++)
            neon.Box(new Vector3(0f, 0f, -0.06f - i * 0.045f), new Vector3(0.037f, 0.056f, 0.007f));
        knifeEdges = neon.ToMesh("Couteau : arêtes");
    }
}
