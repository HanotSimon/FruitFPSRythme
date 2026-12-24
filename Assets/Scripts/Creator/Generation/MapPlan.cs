using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Un ensemble d'objets préparé autour de l'origine (une tour, une scène...), puis tamponné où l'on veut dans la map.
/// Convention du catalogue : l'avant est vers -Z.
/// </summary>
public class Stamp
{
    public readonly List<MapObject> objects = new List<MapObject>();

    public MapObject Add(string type, float x, float y, float z, float yaw, Vector3 scale, Color? color = null)
    {
        MapObject o = new MapObject { type = type, position = new Vector3(x, y, z), rotation = new Vector3(0f, yaw, 0f), scale = scale, color = color };
        objects.Add(o);
        return o;
    }

    public MapObject Add(string type, float x, float y, float z, float yaw = 0f, float size = 1f, Color? color = null)
    {
        return Add(type, x, y, z, yaw, Vector3.one * size, color);
    }
}

/// <summary>
/// La map en construction. On y pose des ensembles d'objets ; un ensemble qui ne tient pas est refusé en entier.
/// </summary>
public class MapPlan
{
    /// <summary>Largeur minimum d'un passage entre deux gros obstacles.</summary>
    public const float Corridor = 3f;
    /// <summary>En dessous, on ne passe pas : les deux obstacles n'en font qu'un.</summary>
    public const float Closed = 0.9f;

    class Item
    {
        public MapObject data;
        public int group;
        public readonly List<PlanBox> boxes = new List<PlanBox>();
        public bool hasZone;
        public PlanBox zone;
    }

    public readonly MapData map;
    readonly List<Item> items = new List<Item>();
    readonly List<PlanBox> reserved = new List<PlanBox>();
    int groups;

    public int Count => items.Count;

    public MapPlan(MapData map)
    {
        this.map = map;
    }

    /// <summary>Interdit un endroit aux objets solides (départ du joueur, pont, point d'apparition...).</summary>
    public void Reserve(PlanBox zone)
    {
        reserved.Add(zone);
    }

    /// <summary>
    /// Pose un ensemble. Rend son numéro, ou 0 s'il ne tient pas là (rien n'est alors posé).
    /// </summary>
    /// <param name="mirror">Retourne l'ensemble de gauche à droite, pour les maps symétriques.</param>
    /// <param name="gap">Passage à garder avec les autres gros obstacles.</param>
    public int Place(Stamp stamp, float x, float z, float yaw = 0f, bool mirror = false, float gap = Corridor)
    {
        if (stamp == null || stamp.objects.Count == 0)
            return 0;

        PlanBox frame = new PlanBox { x = x, z = z, yaw = yaw };
        List<Item> added = new List<Item>();
        foreach (MapObject o in stamp.objects)
        {
            Vector2 place = frame.Point(mirror ? -o.position.x : o.position.x, o.position.z);
            Item item = new Item
            {
                data = new MapObject
                {
                    type = o.type,
                    position = new Vector3(Cm(place.x), Cm(o.position.y), Cm(place.y)),
                    rotation = new Vector3(o.rotation.x, Mathf.Repeat(Mathf.Round((yaw + (mirror ? -o.rotation.y : o.rotation.y)) * 10f) * 0.1f, 360f), o.rotation.z),
                    scale = o.scale,
                    color = o.color,
                    settings = o.settings == null ? null : new Dictionary<string, float>(o.settings)
                }
            };
            PieceShapes.AddBoxes(item.data, item.boxes);
            item.hasZone = PieceShapes.FreeZone(item.data, map.rules.gravity, out item.zone);
            if (!Fits(item, gap))
                return 0;
            added.Add(item);
        }

        groups++;
        foreach (Item item in added)
        {
            item.group = groups;
            items.Add(item);
        }

        return groups;
    }

    /// <summary>Pose un seul objet.</summary>
    public int Place(string type, float x, float y, float z, float yaw, Vector3 scale, Color? color = null, float gap = Corridor)
    {
        Stamp stamp = new Stamp();
        stamp.Add(type, 0f, y, 0f, 0f, scale, color);
        return Place(stamp, x, z, yaw, false, gap);
    }

    public void Remove(int group)
    {
        items.RemoveAll(i => i.group == group);
    }

    /// <summary>Retire tout l'ensemble auquel appartient cet objet. Faux si l'objet n'est pas dans le plan.</summary>
    public bool RemoveGroupOf(MapObject o)
    {
        Item item = items.Find(i => i.data == o);
        if (item == null)
            return false;
        Remove(item.group);
        return true;
    }

    /// <summary>Retire le dernier gros obstacle posé : le dernier recours quand une map reste bouchée.</summary>
    public void RemoveLastObstacle()
    {
        Item last = items.FindLast(i => i.boxes.Exists(b => b.IsBig));
        if (last != null)
            Remove(last.group);
    }

    /// <summary>Écrit les objets posés dans la map.</summary>
    public void Write()
    {
        map.objects.Clear();
        foreach (Item item in items)
            map.objects.Add(item.data);
    }

    /// <summary>Vrai si rien de solide ne se trouve dans cette zone.</summary>
    public bool IsFree(PlanBox zone)
    {
        foreach (Item item in items)
        {
            foreach (PlanBox box in item.boxes)
            {
                if (box.solid && zone.Overlaps(box))
                    return false;
            }
        }

        return true;
    }

    bool Fits(Item item, float gap)
    {
        foreach (PlanBox box in item.boxes)
        {
            if (box.solid && !MapChecker.IsInside(map.arena, box, 0.3f))
                return false;

            foreach (PlanBox zone in reserved)
            {
                if (box.solid && box.Overlaps(zone))
                    return false;
            }
        }

        // Le décor souple (herbe, fleurs) n'a pas de boîte solide : au moins au-dessus du sol.
        if (!ArenaShapes.Contains(map.arena, item.data.position, 0.6f))
            return false;

        foreach (Item other in items)
        {
            if (item.hasZone && MapChecker.IsHampered(item.data, item.zone, other.data, other.boxes))
                return false;
            if (other.hasZone && MapChecker.IsHampered(other.data, other.zone, item.data, item.boxes))
                return false;

            foreach (PlanBox a in item.boxes)
            {
                foreach (PlanBox b in other.boxes)
                {
                    float reach = a.Radius + b.Radius + gap;
                    float dx = a.x - b.x, dz = a.z - b.z;
                    if (dx * dx + dz * dz > reach * reach)
                        continue;
                    if (a.Overlaps(b, 0.15f) || TooLow(a, b) || TooLow(b, a) || (gap > 0f && a.IsBig && b.IsBig && a.DistanceTo(b) < gap))
                        return false;
                }
            }
        }

        return true;
    }

    // Une dalle au-dessus d'une autre structure doit laisser passer la tête du joueur.
    static bool TooLow(PlanBox under, PlanBox over)
    {
        if (!under.solid || !over.solid || under.top < 0.3f || over.bottom < under.top)
            return false;
        under.top += 2.4f;
        return under.Overlaps(over);
    }

    // Au centimètre : le fichier de la map reste agréable à lire.
    static float Cm(float value)
    {
        return Mathf.Round(value * 100f) * 0.01f;
    }
}
