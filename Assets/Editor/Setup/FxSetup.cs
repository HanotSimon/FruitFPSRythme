using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Crée les matériaux des effets et les range dans GameAssets. Relançable : les réglages faits à la main sont gardés.
/// </summary>
public static class FxSetup
{
    const string Folder = "Assets/Materials/Pulp/";
    const int NoiseSize = 256;

    public static void Run(GameAssets assets)
    {
        Directory.CreateDirectory(Folder);

        Material glow = GlowMaterial();
        if (assets.glowMaterial == null)
            assets.glowMaterial = glow;

        Material solid = SolidMaterial();
        if (assets.solidMaterial == null)
            assets.solidMaterial = solid;

        EditorUtility.SetDirty(assets);
        AssetDatabase.SaveAssets();
    }

    static Material GlowMaterial()
    {
        string path = Folder + "Glow.mat";
        bool isNew = AssetDatabase.LoadAssetAtPath<Material>(path) == null;
        Material material = ProjectSetup.LoadOrCreateMaterial(path, "PulpRiff/Glow");
        if (material == null)
            return null;

        // Utilisé tel quel par les traînées, dont les couleurs ne dépassent jamais 1 : c'est lui qui les fait luire.
        if (isNew)
            material.SetFloat("_Intensity", 2f);

        // Sans ce bruit, les flammes et les boules de feu seraient lisses.
        if (material.GetTexture("_NoiseMap") == null)
            material.SetTexture("_NoiseMap", Noise());

        EditorUtility.SetDirty(material);
        return material;
    }

    static Material SolidMaterial()
    {
        string path = Folder + "Solid.mat";
        bool isNew = AssetDatabase.LoadAssetAtPath<Material>(path) == null;
        Material material = ProjectSetup.LoadOrCreateMaterial(path, "Universal Render Pipeline/Lit");
        if (material == null || !isNew)
            return material;

        // Trop de brillance refléterait le ciel et délaverait les couleurs.
        material.SetFloat("_Smoothness", 0.25f);
        material.SetFloat("_Metallic", 0f);
        material.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(material);
        return material;
    }

    // ---------- Bruit ----------

    /// <summary>Texture de nuages qui se répète sans couture, avec autant de zones sombres que de zones claires.</summary>
    static Texture2D Noise()
    {
        string path = Folder + "BruitEffets.asset";
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture != null)
            return texture;

        float[] values = new float[NoiseSize * NoiseSize];
        for (int y = 0; y < NoiseSize; y++)
            for (int x = 0; x < NoiseSize; x++)
                values[y * NoiseSize + x] = Clouds((float)x / NoiseSize, (float)y / NoiseSize);

        // On remplace chaque valeur par son rang : le shader « brûle » la boule de feu en montant un seuil de 0 à 1,
        // et elle se consume ainsi à vitesse régulière.
        int[] order = new int[values.Length];
        for (int i = 0; i < order.Length; i++)
            order[i] = i;
        System.Array.Sort((float[])values.Clone(), order);

        Color32[] pixels = new Color32[values.Length];
        for (int rank = 0; rank < order.Length; rank++)
        {
            byte level = (byte)(rank * 255L / (order.Length - 1));
            pixels[order[rank]] = new Color32(level, level, level, 255);
        }

        texture = new Texture2D(NoiseSize, NoiseSize, TextureFormat.R8, true, true)
        {
            name = "BruitEffets",
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear
        };
        texture.SetPixels32(pixels);
        texture.Apply(true, false);
        AssetDatabase.CreateAsset(texture, path);
        return texture;
    }

    // Quatre couches de bruit, de plus en plus fines et discrètes.
    static float Clouds(float u, float v)
    {
        float total = 0f, strength = 1f;
        int cells = 4;
        for (int octave = 0; octave < 4; octave++)
        {
            total += strength * TileNoise(u * cells, v * cells, cells, octave * 31);
            strength *= 0.5f;
            cells *= 2;
        }
        return total;
    }

    static float TileNoise(float x, float y, int cells, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        float sx = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
        float sy = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);

        float bottom = Mathf.Lerp(Slope(x0, y0, fx, fy), Slope(x0 + 1, y0, fx - 1f, fy), sx);
        float top = Mathf.Lerp(Slope(x0, y0 + 1, fx, fy - 1f), Slope(x0 + 1, y0 + 1, fx - 1f, fy - 1f), sx);
        return Mathf.Lerp(bottom, top, sy);

        // Pente au hasard à chaque coin de la grille, la même d'un bord à l'autre de la texture.
        float Slope(int cx, int cy, float dx, float dy)
        {
            uint hash = (uint)(cx % cells) * 374761393u + (uint)(cy % cells) * 668265263u + (uint)seed * 2246822519u;
            hash = (hash ^ (hash >> 13)) * 1274126177u;
            float angle = ((hash ^ (hash >> 16)) & 0xffff) / 65535f * Mathf.PI * 2f;
            return Mathf.Cos(angle) * dx + Mathf.Sin(angle) * dy;
        }
    }
}
