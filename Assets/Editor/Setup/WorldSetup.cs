using UnityEditor;
using UnityEngine;

/// <summary>
/// Prépare le décor : matériaux, objets à poser, catalogue de la palette, fruits et niveaux.
/// Relançable sans risque : rien n'est dupliqué, et ce qui a été réglé à la main est gardé.
/// </summary>
public static class WorldSetup
{
    const string CatalogPath = "Assets/Resources/Catalogue.asset";

    public static void Run(GameAssets assets)
    {
        Run(assets, false);
    }

    /// <param name="overwritePrefabs">
    /// Vrai : refait aussi les prefabs de Assets/Prefabs/Pulp déjà là, après un changement de modèle dans le code.
    /// Les réglages faits à la main sur ces prefabs sont alors perdus (pas ceux du catalogue).
    /// </param>
    public static void Run(GameAssets assets, bool overwritePrefabs)
    {
        WorldMaterials.Run(assets);

        if (assets.catalog == null)
            assets.catalog = ProjectSetup.LoadOrCreate<ObjectCatalog>(CatalogPath);
        ObjectCatalog catalog = assets.catalog;

        PropWriter writer = new PropWriter(assets, overwritePrefabs);
        try
        {
            foreach (PropEntry item in PropList.All())
            {
                EditorUtility.DisplayProgressBar("Pulp Riff", "Décor : " + item.id, 0.5f);
                Prop prop = item.model();
                CatalogSetup.AddProp(catalog, item, prop, writer.Write(item.id, prop, item.wire));
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        CatalogSetup.AddNature(catalog);
        CatalogSetup.AddFruits(assets);
        CatalogSetup.AddLevels(assets);

        EditorUtility.SetDirty(catalog);
        EditorUtility.SetDirty(assets);
        AssetDatabase.SaveAssets();
        Debug.Log("Décor prêt : " + catalog.entries.Count + " objets dans le catalogue, " + assets.fruits.Length + " fruits, " + assets.levels.Length + " niveaux.");
    }

    [MenuItem("Pulp Riff/Refaire les prefabs du décor")]
    static void Rebuild()
    {
        if (EditorUtility.DisplayDialog("Refaire les prefabs du décor",
            "Les prefabs de Assets/Prefabs/Pulp vont être refaits. Les réglages faits à la main dessus seront perdus. Le catalogue garde les siens.", "Refaire", "Annuler"))
            Run(ProjectSetup.LoadAssets(), true);
    }
}
