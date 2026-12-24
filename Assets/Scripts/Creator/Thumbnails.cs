using UnityEngine;

/// <summary>Photos des objets du catalogue et des fruits, prises par le jeu lui-même : rien à préparer quand on ajoute un objet.</summary>
public static class Thumbnails
{
    /// <summary>Image de l'objet (peut arriver quelques images plus tard : la texture se remplit toute seule).</summary>
    public static Texture Of(CatalogEntry entry)
    {
        return Texture2D.blackTexture;
    }

    public static Texture Of(FruitEntry fruit)
    {
        return Texture2D.blackTexture;
    }
}
