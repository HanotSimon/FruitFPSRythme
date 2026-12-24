using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Prépare tout ce que le jeu génère : matériaux, prefabs, catalogue, sons, scènes.
/// On peut le relancer quand on veut (menu « Pulp Riff ») : il met à jour, il ne duplique rien,
/// et il ne touche pas à ce qui a été réglé à la main dans la banque de sons ou le catalogue.
/// </summary>
public static class ProjectSetup
{
    public const string AssetsPath = "Assets/Resources/GameAssets.asset";

    [MenuItem("Pulp Riff/Tout préparer", priority = 0)]
    public static void RunAll()
    {
        GameAssets assets = LoadAssets();
        FxSetup.Run(assets);        // en premier : ses matériaux servent aux autres
        WorldSetup.Run(assets);
        EnemiesSetup.Run(assets);
        UiSetup.Run(assets);
        AudioSetup.Run(assets);
        MusicSetup.Run(assets);

        EditorUtility.SetDirty(assets);
        AssetDatabase.SaveAssets();
        Debug.Log("Pulp Riff : tout est prêt.");
    }

    /// <summary>Le fichier de références, créé au besoin.</summary>
    public static GameAssets LoadAssets()
    {
        GameAssets assets = AssetDatabase.LoadAssetAtPath<GameAssets>(AssetsPath);
        if (assets == null)
        {
            Directory.CreateDirectory("Assets/Resources");
            assets = ScriptableObject.CreateInstance<GameAssets>();
            AssetDatabase.CreateAsset(assets, AssetsPath);
        }

        return assets;
    }

    /// <summary>Charge un asset ou le crée à cet emplacement.</summary>
    public static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }

        return asset;
    }

    /// <summary>Charge un matériau ou le crée avec ce shader.</summary>
    public static Material LoadOrCreateMaterial(string path, string shaderName)
    {
        Shader shader = Shader.Find(shaderName);
        if (shader == null)
        {
            Debug.LogError("Shader introuvable : " + shaderName);
            return null;
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }

        return material;
    }
}
