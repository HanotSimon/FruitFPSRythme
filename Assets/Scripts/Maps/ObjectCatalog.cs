using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Comment donner un collider à un objet dont le prefab n'en a pas.</summary>
public enum CatalogCollider
{
    Auto,   // garde ceux du prefab, sinon une boîte autour de l'objet
    None,   // on passe à travers
    Box,    // une boîte autour de l'objet
    Trunk   // un tronc : colonne fine au centre (arbres)
}

/// <summary>Un objet que l'on peut poser dans une map.</summary>
[Serializable]
public class CatalogEntry
{
    [Tooltip("Identifiant écrit dans les fichiers de maps. Ne plus le changer une fois que des maps l'utilisent.")]
    public string id;
    [Tooltip("Nom affiché dans la palette.")]
    public string displayName;
    [Tooltip("Onglet de la palette. Un nouveau nom crée un nouvel onglet.")]
    public string category = "Décors";
    public GameObject prefab;

    [Header("À la pose (facultatif)")]
    public Vector3 defaultScale = Vector3.one;
    public Vector3 defaultRotation;
    [Tooltip("Hauteur ajoutée à la pose, en mètres.")]
    public float defaultHeight;
    public CatalogCollider collider = CatalogCollider.Auto;

    [Header("Ce qu'on peut changer dans le créateur (facultatif)")]
    [Tooltip("Coché : largeur, hauteur et profondeur séparées (plateformes, murs). Décoché : une seule taille.")]
    public bool stretchable;
    [Tooltip("Coché : on ne peut pas changer sa taille.")]
    public bool fixedSize;
    [Tooltip("Coché : on peut choisir sa couleur.")]
    public bool tintable;
    [Tooltip("Nombre maximum dans une map (0 = sans limite). 1 pour le départ du joueur.")]
    public int maxCount;
    [Tooltip("Petite phrase d'aide affichée dans le créateur.")]
    public string help;

    public string Label => string.IsNullOrEmpty(displayName) ? (prefab != null ? prefab.name : id) : displayName;
}

/// <summary>
/// La liste de tous les objets de la palette du créateur de maps.
/// Pour en ajouter un : ajouter une entrée ici (un identifiant, un prefab), c'est tout.
/// </summary>
[CreateAssetMenu(menuName = "Pulp Riff/Catalogue d'objets")]
public class ObjectCatalog : ScriptableObject
{
    // Identifiants connus du code : le jeu a besoin de les retrouver.
    public const string PlayerStart = "depart_joueur";
    public const string FruitSpawn = "apparition_fruits";
    public const string JumpPad = "jump_pad";
    public const string WallBoost = "wall_boost";
    public const string SpeedFloor = "sol_accelerateur";
    public const string Platform = "plateforme";
    public const string Wall = "mur";
    public const string Ramp = "rampe";

    public List<CatalogEntry> entries = new List<CatalogEntry>();

#if UNITY_EDITOR
    // Le « + » de l'inspecteur recopie la dernière fiche, identifiant compris, ou met tout à zéro : on répare.
    void OnValidate()
    {
        HashSet<string> used = new HashSet<string>();
        foreach (CatalogEntry entry in entries)
        {
            if (entry.defaultScale == Vector3.zero)
                entry.defaultScale = Vector3.one;
            if (string.IsNullOrWhiteSpace(entry.category))
                entry.category = "Décors";
            if (entry.prefab == null)
                continue;

            if (string.IsNullOrWhiteSpace(entry.id) || used.Contains(entry.id))
            {
                string name = entry.prefab.name.ToLowerInvariant().Replace(' ', '_');
                string id = name;
                for (int i = 2; used.Contains(id) || entries.Exists(e => e != entry && e.id == id); i++)
                    id = name + "_" + i;

                entry.id = id;
                entry.displayName = "";
            }

            used.Add(entry.id);
        }
    }
#endif

    public CatalogEntry Find(string id)
    {
        foreach (CatalogEntry entry in entries)
        {
            if (entry.id == id)
                return entry;
        }

        return null;
    }

    /// <summary>Les onglets de la palette, dans l'ordre où ils apparaissent dans la liste.</summary>
    public List<string> Categories()
    {
        List<string> names = new List<string>();
        foreach (CatalogEntry entry in entries)
        {
            if (!names.Contains(entry.category))
                names.Add(entry.category);
        }

        return names;
    }
}

/// <summary>Description d'un réglage d'objet : un curseur dans le créateur de maps.</summary>
public class ObjectSetting
{
    public string key;      // nom écrit dans le fichier de la map
    public string label;    // nom affiché
    public float min;
    public float max;
    public float step = 1f; // 0 = continu
    public string unit = "";

    public ObjectSetting(string key, string label, float min, float max, float step = 1f, string unit = "")
    {
        this.key = key;
        this.label = label;
        this.min = min;
        this.max = max;
        this.step = step;
        this.unit = unit;
    }
}

/// <summary>
/// À mettre sur un composant dont les réglages doivent apparaître dans le créateur de maps
/// (jump pad, wall boost, point d'apparition...). Le créateur affiche les curseurs tout seul.
/// </summary>
public interface IMapConfigurable
{
    IEnumerable<ObjectSetting> Settings { get; }
    float GetSetting(string key);
    void SetSetting(string key, float value);
}
