using System.Collections.Generic;
using UnityEngine;

/// <summary>Photos des objets du catalogue et des fruits, prises par le jeu lui-même : rien à préparer quand on ajoute un objet.</summary>
public static class Thumbnails
{
    /// <summary>Côté des images, en pixels.</summary>
    public const int Size = 192;

    static readonly Dictionary<GameObject, Texture2D> images = new Dictionary<GameObject, Texture2D>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        images.Clear();
    }

    /// <summary>Image de l'objet (peut arriver quelques images plus tard : la texture se remplit toute seule).</summary>
    public static Texture Of(CatalogEntry entry)
    {
        return entry == null ? Texture2D.blackTexture : Of(entry.prefab, holder => ThumbnailStudio.Pose(entry, holder));
    }

    public static Texture Of(FruitEntry fruit)
    {
        return fruit == null ? Texture2D.blackTexture : Of(fruit.prefab, holder => ThumbnailStudio.Pose(fruit, holder));
    }

    static Texture Of(GameObject prefab, System.Action<Transform> pose)
    {
        if (prefab == null)
            return Texture2D.blackTexture;
        if (images.TryGetValue(prefab, out Texture2D image) && image != null)
            return image;

        image = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
        {
            name = "Vignette " + prefab.name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            hideFlags = HideFlags.DontSave
        };
        image.SetPixels32(new Color32[Size * Size]);        // transparente en attendant la photo
        image.Apply(true);
        images[prefab] = image;
        ThumbnailStudio.Request(image, pose);
        return image;
    }
}
