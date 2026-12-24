using System.Collections.Generic;
using UnityEngine;

/// <summary>Donne à un objet posé les matériaux de sa map, et les rend quand il disparaît.</summary>
public class ObjectPaint : MonoBehaviour
{
    class Part
    {
        public Renderer renderer;
        public Material[] originals;
    }

    readonly List<Part> parts = new List<Part>();
    readonly List<Material> taken = new List<Material>();
    MapLook look;
    Color? color;

    /// <summary>Retient les matériaux d'origine. À appeler une fois, juste après la création de l'objet.</summary>
    public void Setup(MapLook mapLook, Color? wanted)
    {
        look = mapLook;
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            parts.Add(new Part { renderer = r, originals = r.sharedMaterials });

        color = wanted;
        Paint();
    }

    public void SetColor(Color? wanted)
    {
        if (color == wanted)
            return;

        color = wanted;
        Paint();
    }

    void Paint()
    {
        List<Material> before = new List<Material>(taken);
        taken.Clear();

        foreach (Part part in parts)
        {
            if (part.renderer == null)
                continue;

            Material[] materials = new Material[part.originals.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = look.Take(part.originals[i], color);
                taken.Add(materials[i]);
            }

            part.renderer.sharedMaterials = materials;
        }

        // Rendus après coup : si la couleur n'a pas changé, la même copie sert encore.
        foreach (Material material in before)
            look.Release(material);
    }

    void OnDestroy()
    {
        if (look == null)
            return;

        foreach (Material material in taken)
            look.Release(material);
    }
}
