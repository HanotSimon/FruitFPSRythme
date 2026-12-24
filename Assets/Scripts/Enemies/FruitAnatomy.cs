using UnityEngine;

/// <summary>
/// Mesures prises sur les modèles : où planter la mèche, où passe la lame.
/// Tous les fruits partagent le même squelette, mais pas la même silhouette.
/// </summary>
public class FruitAnatomy
{
    /// <summary>Os qui porte la mèche, et position de la mèche par rapport à lui (mètres, repère du fruit).</summary>
    public string fuseBone = "UpperSpine";
    public Vector3 fuseOffset;

    /// <summary>La lame passe à la hauteur de cet os.</summary>
    public string cutBone = "LowMidSpine";
    /// <summary>Rayon de la tranche de chair.</summary>
    public float cutRadius = 0.65f;
    /// <summary>Couleur de la tranche si ce n'est pas celle de la chair.</summary>
    public Color? cutColor;

    static readonly FruitAnatomy Aubergine = new FruitAnatomy { fuseOffset = new Vector3(0f, 1.32f, 0f), cutRadius = 0.7f };
    static readonly FruitAnatomy Avocado = new FruitAnatomy { fuseBone = "LowSpine", fuseOffset = new Vector3(0f, 0.9f, 0f), cutBone = "LowSpine", cutRadius = 0.72f };
    static readonly FruitAnatomy Banana = new FruitAnatomy { fuseBone = "UpperMidSpine", fuseOffset = new Vector3(-0.05f, 0.92f, -0.5f), cutBone = "LowSpine", cutRadius = 0.5f };
    static readonly FruitAnatomy Cactus = new FruitAnatomy { fuseOffset = new Vector3(0f, 0.8f, 0.05f), cutRadius = 0.7f };
    static readonly FruitAnatomy Carrot = new FruitAnatomy { fuseOffset = new Vector3(0f, 1.42f, 0f), cutRadius = 0.62f };
    static readonly FruitAnatomy Chilli = new FruitAnatomy { fuseOffset = new Vector3(0.2f, 1.6f, -0.88f), cutRadius = 0.58f };
    static readonly FruitAnatomy Lemon = new FruitAnatomy { fuseBone = "LowMidSpine", fuseOffset = new Vector3(0f, 1.2f, 0f), cutBone = "LowSpine", cutRadius = 0.58f };
    static readonly FruitAnatomy Melon = new FruitAnatomy { fuseBone = "UpperMidSpine", fuseOffset = new Vector3(0f, 1.15f, 0.12f), cutRadius = 0.68f, cutColor = new Color(0.86f, 0.13f, 0.14f) };
    static readonly FruitAnatomy Unknown = new FruitAnatomy { fuseOffset = new Vector3(0f, 1f, 0f) };

    /// <summary>D'après le nom du prefab.</summary>
    public static FruitAnatomy Of(string fruitName)
    {
        string n = fruitName.ToLowerInvariant();
        if (n.Contains("aubergine")) return Aubergine;
        if (n.Contains("avocado")) return Avocado;
        if (n.Contains("banana")) return Banana;
        if (n.Contains("cactus")) return Cactus;
        if (n.Contains("carrot")) return Carrot;
        if (n.Contains("chil")) return Chilli;
        if (n.Contains("lemon")) return Lemon;
        if (n.Contains("melon")) return Melon;
        return Unknown;
    }

    /// <summary>Cherche un os par son nom dans tout le squelette.</summary>
    public static Transform FindBone(Transform root, string boneName)
    {
        if (root.name == boneName)
            return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindBone(root.GetChild(i), boneName);
            if (found != null)
                return found;
        }

        return null;
    }
}
