using System.Collections.Generic;
using UnityEngine;

/// <summary>Couleur d'un morceau de décor. Chaque valeur correspond à un matériau partagé (voir PropWriter).</summary>
public enum Finish
{
    Ambience,   // néons de la couleur de l'ambiance (matériau blockMaterial)
    Pink,
    Cyan,
    Gold,
    Orange,
    Green,
    Violet,
    Bone,       // os clair, yeux de braise
    Marble,     // blanc cassé (peau de tambour)
    Screen      // écran géant : barres d'égaliseur à pleine force
}

/// <summary>Un morceau d'objet : un mesh, un matériau, une place. Séparé seulement s'il bouge ou change de couleur.</summary>
public class PropPart
{
    public string name;
    public Finish finish;
    public Vector3 position;
    public Vector3 euler;
    /// <summary>Morceau auquel il est accroché (null = l'objet lui-même).</summary>
    public PropPart parent;
    public readonly MeshBuilder mesh = new MeshBuilder();
}

/// <summary>Une forme de collision simple.</summary>
public struct PropSolid
{
    public Vector3 center;
    public Vector3 size;
    public Vector3 euler;
    /// <summary>Collision qui suit un mesh (rampe, pavillon...) au lieu d'une boîte.</summary>
    public MeshBuilder shape;
    public bool convex;
}

/// <summary>
/// Plan d'un objet du décor : ses morceaux et ses collisions, sans rien d'Unity à créer.
/// <see cref="PropWriter"/> en fait un prefab.
/// Conventions : 1 unité = 1 m, posé sur y = 0, face avant vers -Z.
/// </summary>
public class Prop
{
    public readonly string name;
    public readonly List<PropPart> parts = new List<PropPart>();
    public readonly List<PropSolid> solids = new List<PropSolid>();

    /// <summary>Taille donnée à la pose. Les objets étirables sont construits dans un cube d'un mètre.</summary>
    public Vector3 scale = Vector3.one;
    public bool stretchable;

    /// <summary>Zone qui réagit au passage (jump pad, wall boost...), posée sur la racine. Taille nulle = pas de zone.</summary>
    public Vector3 triggerCenter;
    public Vector3 triggerSize;

    /// <summary>Le morceau principal : son mesh est posé directement sur la racine du prefab.</summary>
    public PropPart Body => parts[0];

    public Prop(string name, Finish finish = Finish.Ambience)
    {
        this.name = name;
        parts.Add(new PropPart { name = name, finish = finish });
    }

    public PropPart Add(string partName, Finish finish, Vector3 position = default, Vector3 euler = default, PropPart parent = null)
    {
        PropPart part = new PropPart { name = partName, finish = finish, position = position, euler = euler, parent = parent };
        parts.Add(part);
        return part;
    }

    /// <summary>Objet étirable : tout tient dans un cube d'un mètre, agrandi à cette taille.</summary>
    public Prop Stretch(float width, float height, float depth)
    {
        stretchable = true;
        scale = new Vector3(width, height, depth);
        return this;
    }

    /// <summary>Boîte de collision.</summary>
    public void Solid(Vector3 center, Vector3 size, Vector3 euler = default)
    {
        solids.Add(new PropSolid { center = center, size = size, euler = euler });
    }

    /// <summary>Collision qui épouse un mesh. Convexe : plus rapide et sans trou, mais sans creux.</summary>
    public void SolidShape(MeshBuilder shape, bool convex = true)
    {
        solids.Add(new PropSolid { shape = shape, convex = convex });
    }
}
