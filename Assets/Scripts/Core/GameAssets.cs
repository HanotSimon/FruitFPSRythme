using System;
using UnityEngine;

/// <summary>Un fruit que les maps peuvent faire apparaître.</summary>
[Serializable]
public class FruitEntry
{
    [Tooltip("Identifiant écrit dans les fichiers de maps.")]
    public string id;
    public string displayName;
    public GameObject prefab;
    [Tooltip("Couleur de sa pastille dans le créateur.")]
    public Color color = Color.white;
}

/// <summary>
/// Toutes les références dont le jeu a besoin, réunies au même endroit (Assets/Resources/GameAssets.asset).
/// Comme ce fichier est dans Resources, tout ce qu'il cite est inclus dans le build.
/// </summary>
[CreateAssetMenu(menuName = "Pulp Riff/Références du jeu")]
public class GameAssets : ScriptableObject
{
    static GameAssets instance;

    public static GameAssets Instance
    {
        get
        {
            if (instance == null)
                instance = Resources.Load<GameAssets>("GameAssets");
            return instance;
        }
    }

    [Header("Niveaux fournis avec le jeu")]
    public LevelData[] levels = Array.Empty<LevelData>();

    [Header("Contenu")]
    public ObjectCatalog catalog;
    public SoundBank sounds;
    public FruitEntry[] fruits = Array.Empty<FruitEntry>();
    [Tooltip("Boucle jouée dans les menus.")]
    public AudioClip menuMusic;

    [Header("Matériaux du décor")]
    [Tooltip("Sol des arènes générées (grille néon).")]
    public Material floorMaterial;
    [Tooltip("Murs et plateformes (arêtes néon).")]
    public Material blockMaterial;
    [Tooltip("Ciel dégradé.")]
    public Material skyMaterial;

    [Header("Matériaux des effets")]
    [Tooltip("Formes pleines éclairées : jus, morceaux, couteau, tronçonneuse.")]
    public Material solidMaterial;
    [Tooltip("Lumière pure, additive : éclairs, ondes, traînées, flammes.")]
    public Material glowMaterial;

    public FruitEntry FindFruit(string id)
    {
        foreach (FruitEntry fruit in fruits)
        {
            if (fruit.id == id)
                return fruit;
        }

        return null;
    }

    public GameObject FindArena(string prefabName)
    {
        foreach (LevelData level in levels)
        {
            if (level != null && level.arenaPrefab != null && level.arenaPrefab.name == prefabName)
                return level.arenaPrefab;
        }

        return null;
    }
}
