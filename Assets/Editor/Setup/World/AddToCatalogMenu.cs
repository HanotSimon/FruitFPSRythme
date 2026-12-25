using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Clic droit sur un ou plusieurs prefabs du projet, « Pulp Riff - Ajouter au catalogue » : ils sont dans la palette.</summary>
public static class AddToCatalogMenu
{
    const string Path = "Assets/Pulp Riff - Ajouter au catalogue";

    [MenuItem(Path, false, 20)]
    static void AddSelected()
    {
        ObjectCatalog catalog = Catalog();
        if (catalog == null)
        {
            Debug.LogError("Pas de catalogue : lancer d'abord la préparation du projet (menu Pulp Riff).");
            return;
        }

        Undo.RecordObject(catalog, "Ajouter au catalogue");
        foreach (GameObject prefab in SelectedPrefabs())
        {
            if (catalog.entries.Any(e => e.prefab == prefab))
            {
                Debug.LogWarning("« " + prefab.name + " » est déjà dans le catalogue.");
                continue;
            }

            string id = prefab.name.ToLowerInvariant().Replace(' ', '_');
            string free = id;
            for (int i = 2; catalog.Find(free) != null; i++)
                free = id + "_" + i;

            CatalogSetup.Complete(catalog, new CatalogEntry { id = free, displayName = prefab.name, prefab = prefab, defaultHeight = HeightOf(prefab) });
            Debug.Log("Ajouté au catalogue : « " + prefab.name + " », onglet « Décors ».", catalog);
        }

        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssetIfDirty(catalog);
    }

    // Un modèle dont le pivot est au centre (cube Unity, fichier importé) serait à moitié enterré : on le remonte.
    // Des racines ou un socle un peu enfoncés sont voulus, on n'y touche pas.
    static float HeightOf(GameObject prefab)
    {
        Bounds box = MapBuilder.LocalBounds(prefab.transform);
        Matrix4x4 pose = Matrix4x4.TRS(Vector3.zero, prefab.transform.localRotation, prefab.transform.localScale);
        float low = float.MaxValue, high = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) * 0.5f - 1f);
            float y = pose.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents, corner)).y;
            low = Mathf.Min(low, y);
            high = Mathf.Max(high, y);
        }

        return low < -0.25f * (high - low) ? -low : 0f;
    }

    [MenuItem(Path, true)]
    static bool CanAdd()
    {
        return SelectedPrefabs().Length > 0;
    }

    static GameObject[] SelectedPrefabs()
    {
        return Selection.objects.OfType<GameObject>().Where(PrefabUtility.IsPartOfPrefabAsset).ToArray();
    }

    static ObjectCatalog Catalog()
    {
        GameAssets assets = AssetDatabase.LoadAssetAtPath<GameAssets>(ProjectSetup.AssetsPath);
        return assets != null ? assets.catalog : null;
    }
}
