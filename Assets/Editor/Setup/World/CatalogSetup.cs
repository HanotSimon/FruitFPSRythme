using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Remplit le catalogue, les fruits et les niveaux. Ne fait que compléter :
/// une fiche déjà là n'est jamais modifiée, sauf si elle a perdu son prefab.
/// </summary>
public static class CatalogSetup
{
    const string NatureFolder = "Assets/Low Poly Trees & Nature Pack (70 Props)/Prefabs/Models/";
    const string FruitFolder = "Assets/DLS_Party_Characters/Prefab/";
    const string LevelFolder = "Assets/ScriptableObjects/Levels/";

    // ---------- Fiches ----------

    /// <summary>Fiche d'un objet fabriqué par le code.</summary>
    public static void AddProp(ObjectCatalog catalog, PropEntry item, Prop prop, GameObject prefab)
    {
        CatalogEntry entry = new CatalogEntry
        {
            id = item.id,
            displayName = prop.name,
            category = item.category,
            prefab = prefab,
            defaultScale = prop.scale,
            stretchable = prop.stretchable,
            tintable = true,
            help = item.help
        };
        item.tune?.Invoke(entry);
        Complete(catalog, entry);
    }

    /// <summary>Ajoute la fiche si son identifiant est nouveau, à la fin de son onglet.</summary>
    public static void Complete(ObjectCatalog catalog, CatalogEntry entry)
    {
        CatalogEntry existing = catalog.Find(entry.id);
        if (existing != null)
        {
            if (existing.prefab == null)
                existing.prefab = entry.prefab;
            return;
        }

        catalog.entries.Insert(PlaceFor(catalog, entry.category), entry);
    }

    // Après la dernière fiche du même onglet, sinon après l'onglet précédent : l'ordre des onglets reste le bon.
    static int PlaceFor(ObjectCatalog catalog, string category)
    {
        int rank = Array.IndexOf(PropList.Categories, category);
        for (int i = catalog.entries.Count - 1; i >= 0; i--)
        {
            string other = catalog.entries[i].category;
            if (other == category)
                return i + 1;
            int otherRank = Array.IndexOf(PropList.Categories, other);
            if (rank >= 0 && otherRank >= 0 && otherRank < rank)
                return i + 1;
        }

        return rank < 0 ? catalog.entries.Count : 0;
    }

    // ---------- Nature ----------

    /// <summary>Une sélection du pack nature, agrandie à l'échelle des fruits.</summary>
    public static void AddNature(ObjectCatalog catalog)
    {
        const CatalogCollider trunk = CatalogCollider.Trunk, none = CatalogCollider.None;

        Nature("arbre_rond", "Arbre rond", "Tree_01", 3f, trunk);
        Nature("arbre_touffu", "Arbre touffu", "Tree_02", 3.2f, trunk);
        Nature("arbre_petit", "Petit arbre", "Tree_03", 3f, trunk);
        Nature("grand_arbre", "Grand arbre", "Tree_04", 3.6f, trunk);
        Nature("arbre_fin", "Arbre élancé", "Tree_04.3", 3.4f, trunk);
        Nature("sapin", "Sapin", "Tree_05", 3.6f, trunk);
        Nature("grand_arbre_neige", "Grand arbre enneigé", "Tree_04_snow", 3.6f, trunk);
        Nature("sapin_neige", "Sapin enneigé", "Tree_05_snow", 3.6f, trunk);
        Nature("buisson", "Buisson", "Bush_01", 2f, none, "On passe au travers.");
        Nature("buisson_neige", "Buisson enneigé", "Bush_01_snow", 2f, none, "On passe au travers.");
        Nature("rocher", "Rocher", "Stone_01", 2.4f, CatalogCollider.Box, "On peut grimper dessus.");
        Nature("rocher_plat", "Rocher plat", "Stone_02", 2.4f, CatalogCollider.Box, "On peut grimper dessus.");
        Nature("gros_rocher", "Gros rocher", "Stone_03", 4f, CatalogCollider.Box, "On peut grimper dessus.");
        Nature("champignon", "Champignon géant", "Mushroom_01", 5f, trunk);
        Nature("champignon_plat", "Champignon plat", "Mushroom_02", 5f, trunk);
        Nature("champignons", "Groupe de champignons", "Mushroom_03_1", 4f, none);
        Nature("fleur", "Grande fleur", "Flover_01", 4f, none);
        Nature("fleur_2", "Fleur", "Flover_02", 4f, none);
        Nature("fleur_3", "Petite fleur", "Flover_03", 4f, none);
        Nature("herbe", "Touffe d'herbe", "Grass_01", 2.5f, none);
        Nature("herbe_rase", "Herbe rase", "Grass_02", 3f, none);

        void Nature(string id, string label, string file, float size, CatalogCollider collider, string help = "")
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NatureFolder + "New Folder/" + file + ".prefab");
            if (prefab == null)
            {
                Debug.LogWarning("Pack nature : prefab introuvable, fiche « " + label + " » non créée (" + file + ").");
                return;
            }

            Complete(catalog, new CatalogEntry
            {
                id = id,
                displayName = label,
                category = PropList.Nature,
                prefab = prefab,
                defaultScale = Vector3.one * size,
                collider = collider,
                help = help
            });
        }
    }

    // ---------- Fruits ----------

    public static void AddFruits(GameAssets assets)
    {
        List<FruitEntry> list = new List<FruitEntry>(assets.fruits ?? Array.Empty<FruitEntry>());
        Fruit("aubergine", "Aubergine", "Aubergine", new Color32(122, 62, 178, 255));
        Fruit("avocat", "Avocat", "Avocado", new Color32(118, 168, 62, 255));
        Fruit("banane", "Banane", "Banana", new Color32(255, 214, 51, 255));
        Fruit("cactus", "Cactus", "Cactus", new Color32(46, 158, 84, 255));
        Fruit("carotte", "Carotte", "Carrot", new Color32(255, 132, 36, 255));
        Fruit("piment", "Piment", "Chilli", new Color32(230, 40, 40, 255));
        Fruit("citron", "Citron", "Lemon", new Color32(240, 240, 70, 255));
        Fruit("melon", "Melon", "Melon", new Color32(92, 205, 96, 255));
        assets.fruits = list.ToArray();

        void Fruit(string id, string label, string file, Color color)
        {
            FruitEntry entry = list.Find(f => f.id == id);
            if (entry == null)
            {
                entry = new FruitEntry { id = id, displayName = label, color = color };
                list.Add(entry);
            }

            if (entry.prefab == null)
                entry.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FruitFolder + file + ".prefab");
            if (entry.prefab == null)
                Debug.LogError("Fruit introuvable : " + FruitFolder + file + ".prefab");
        }
    }

    // ---------- Niveaux ----------

    public static void AddLevels(GameAssets assets)
    {
        List<LevelData> list = new List<LevelData>(assets.levels ?? Array.Empty<LevelData>());
        list.RemoveAll(level => level == null);
        foreach (string name in new[] { "Level_1", "Level_2" })
        {
            LevelData level = AssetDatabase.LoadAssetAtPath<LevelData>(LevelFolder + name + ".asset");
            if (level == null)
                Debug.LogError("Niveau introuvable : " + LevelFolder + name + ".asset");
            else if (!list.Contains(level))
                list.Add(level);
        }

        assets.levels = list.ToArray();
    }
}
