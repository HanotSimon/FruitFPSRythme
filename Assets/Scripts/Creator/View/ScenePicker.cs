using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Ce que la souris vise dans la scène du créateur : un objet posé, ou une surface où poser.</summary>
public static class ScenePicker
{
    const float Reach = 2000f;

    static readonly IComparer<RaycastHit> byDistance = Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));
    static readonly RaycastHit[] hits = new RaycastHit[128];
    static readonly Dictionary<CatalogEntry, Bounds> boxes = new Dictionary<CatalogEntry, Bounds>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        boxes.Clear();
    }

    static int Cast(Ray ray, QueryTriggerInteraction triggers)
    {
        // La scène vient peut-être de changer pendant cette image.
        Physics.SyncTransforms();
        int count = Physics.RaycastNonAlloc(ray, hits, Reach, ~0, triggers);
        Array.Sort(hits, 0, count, byDistance);
        return count;
    }

    /// <summary>L'objet posé sous ce rayon (null si on vise le sol ou le vide).</summary>
    public static MapObjectInstance ObjectAt(Ray ray)
    {
        int count = Cast(ray, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            MapObjectInstance instance = hits[i].collider.GetComponentInParent<MapObjectInstance>();
            if (instance == null)
            {
                if (hits[i].collider.isTrigger)
                    continue;
                return null;        // le sol ou un mur de l'arène
            }

            // Les zones invisibles (au-dessus d'un sol accélérateur...) ne comptent pas : il faut viser ce qu'on voit.
            if (!hits[i].collider.isTrigger || HitsBox(instance, ray))
                return instance;
        }

        return null;
    }

    /// <summary>La surface visée : sol, plateforme, mur. Les herbes, les repères et l'objet « ignored » ne comptent pas.</summary>
    public static bool Surface(Ray ray, MapObjectInstance ignored, out RaycastHit hit)
    {
        int count = Cast(ray, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            MapObjectInstance instance = hits[i].collider.GetComponentInParent<MapObjectInstance>();
            if (instance != null && (instance == ignored || instance.GetComponentInChildren<MapMarker>(true) != null))
                continue;

            hit = hits[i];
            return true;
        }

        hit = default;
        return false;
    }

    static bool HitsBox(MapObjectInstance instance, Ray ray)
    {
        Matrix4x4 toLocal = instance.transform.worldToLocalMatrix;
        Bounds box = BoxOf(instance.entry);
        // Un peu de marge : une herbe ou une dalle fine doit rester facile à attraper.
        box.Expand(box.size.magnitude * 0.06f);
        return box.IntersectRay(new Ray(toLocal.MultiplyPoint3x4(ray.origin), toLocal.MultiplyVector(ray.direction)));
    }

    /// <summary>Boîte qui entoure un objet du catalogue, dans son propre repère (mesurée une seule fois).</summary>
    public static Bounds BoxOf(CatalogEntry entry)
    {
        if (!boxes.TryGetValue(entry, out Bounds box))
        {
            box = entry.prefab != null ? MapBuilder.LocalBounds(entry.prefab.transform) : new Bounds(Vector3.up * 0.5f, Vector3.one);
            boxes[entry] = box;
        }

        return box;
    }

    /// <summary>Largeur, hauteur et profondeur en mètres d'un objet posé avec cette taille.</summary>
    public static Vector3 SizeOf(CatalogEntry entry, Vector3 scale)
    {
        return Vector3.Scale(BoxOf(entry).size, Vector3.Scale(entry.prefab.transform.localScale, scale));
    }

    /// <summary>Boîte droite qui entoure un objet posé, dans le monde.</summary>
    public static Bounds WorldBox(MapObjectInstance instance)
    {
        Bounds local = BoxOf(instance.entry);
        Matrix4x4 matrix = instance.transform.localToWorldMatrix;
        Vector3 center = matrix.MultiplyPoint3x4(local.center), extents = Vector3.zero;
        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 3; column++)
                extents[row] += Mathf.Abs(matrix[row, column]) * local.extents[column];
        }

        return new Bounds(center, extents * 2f);
    }

    /// <summary>Boîte autour de plusieurs objets. Faux s'il n'y en a aucun dans la scène.</summary>
    public static bool WorldBox(List<MapObject> objects, out Bounds box)
    {
        box = new Bounds();
        bool found = false;
        foreach (MapObject o in objects)
        {
            MapObjectInstance instance = CreatorSession.InstanceOf(o);
            if (instance == null)
                continue;

            if (found)
                box.Encapsulate(WorldBox(instance));
            else
                box = WorldBox(instance);
            found = true;
        }

        return found;
    }
}
