using UnityEngine;

/// <summary>Posé sur chaque objet créé à partir d'une map : fait le lien avec ses données et le catalogue.</summary>
public class MapObjectInstance : MonoBehaviour
{
    public MapObject data;
    public CatalogEntry entry;
}
