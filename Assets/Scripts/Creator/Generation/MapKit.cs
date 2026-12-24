using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Un dé qui donne toujours les mêmes tirages pour une même graine.</summary>
public class Dice
{
    readonly System.Random random;

    public Dice(int seed)
    {
        random = new System.Random(seed);
    }

    public float Range(float min, float max)
    {
        return min + (max - min) * (float)random.NextDouble();
    }

    /// <summary>Entier entre min et max compris.</summary>
    public int Int(int min, int max)
    {
        return random.Next(min, max + 1);
    }

    public bool Chance(float share)
    {
        return random.NextDouble() < share;
    }

    public T Pick<T>(IReadOnlyList<T> list)
    {
        return list[random.Next(list.Count)];
    }

    public List<T> Shuffle<T>(IEnumerable<T> source)
    {
        List<T> list = new List<T>(source);
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }

        return list;
    }

    /// <summary>Une nouvelle graine, pour refaire plusieurs fois exactement la même chose.</summary>
    public int Seed()
    {
        return random.Next();
    }
}

/// <summary>
/// La boîte à outils des structures : le dé, les couleurs du thème, les règles de la map, et les gestes courants
/// (un bloc, une rampe, un jump pad qui monte pile à la bonne hauteur).
/// </summary>
public class MapKit
{
    public readonly Dice dice;
    public readonly MapData map;
    /// <summary>Couleurs des grandes pièces, en plus de celle de l'ambiance.</summary>
    public readonly Color accent, second;
    public readonly Stamp stamp = new Stamp();
    /// <summary>Largeur que la structure peut prendre, en mètres.</summary>
    public readonly float room;

    public MapKit(int seed, MapData map, Color accent, Color second, float room = 30f)
    {
        dice = new Dice(seed);
        this.map = map;
        this.accent = accent;
        this.second = second;
        this.room = room;
    }

    /// <summary>Hauteur d'une marche que l'on monte d'un saut, sans y penser.</summary>
    public float Step => Mathf.Clamp(map.rules.jumpHeight - 0.4f, 1f, 2.2f);

    /// <summary>Un bloc dont on donne le dessus : on peut monter dessus.</summary>
    public MapObject Block(float x, float z, float width, float depth, float top, float bottom = 0f, Color? color = null, string type = ObjectCatalog.Platform, float yaw = 0f)
    {
        return stamp.Add(type, x, bottom, z, yaw, new Vector3(width, top - bottom, depth), color);
    }

    /// <summary>Une dalle en l'air portée par un pilier.</summary>
    public void Table(float x, float z, float width, float depth, float top, Color? color = null, string type = ObjectCatalog.Platform, float leg = 1.8f)
    {
        Block(x, z, width, depth, top, top - 0.8f, color, type);
        Pillar(x, z, leg, top - 0.8f);
    }

    public void Pillar(float x, float z, float width, float height, Color? color = null)
    {
        stamp.Add("pilier", x, 0f, z, 0f, new Vector3(width, height, width), color);
    }

    /// <summary>Une pente dont on donne le pied : elle monte dans la direction de « yaw ».</summary>
    public MapObject Slope(float footX, float footZ, float yaw, float width, float height, float length, float y = 0f, string type = ObjectCatalog.Ramp, Color? color = null)
    {
        Vector2 center = new PlanBox { x = footX, z = footZ, yaw = yaw }.Point(0f, length * 0.5f);
        return stamp.Add(type, center.x, y, center.y, yaw, new Vector3(width, height, length), color);
    }

    /// <summary>Un jump pad réglé pour arriver un peu plus haut que « rise » mètres, avec la gravité de la map.</summary>
    public MapObject Pad(float x, float z, float rise, float y = 0f, string type = ObjectCatalog.JumpPad)
    {
        MapObject pad = stamp.Add(type, x, y, z);
        pad.settings = new Dictionary<string, float> { { "force", Mathf.Ceil(JumpPad.ForceFor(rise + 2.2f, map.rules.gravity)) } };
        return pad;
    }

    public MapObject Wall(float x, float z, float width, float height, float thickness, float yaw, Color? color = null)
    {
        return stamp.Add(ObjectCatalog.Wall, x, 0f, z, yaw, new Vector3(width, height, thickness), color);
    }

    /// <summary>Un panneau collé à un mur : x et z sont sur la face du mur, « yaw » est la direction de la poussée.</summary>
    public MapObject Boost(float x, float z, float yaw, float force = 70f)
    {
        MapObject boost = stamp.Add(ObjectCatalog.WallBoost, x, 2.8f, z, yaw);
        boost.rotation = new Vector3(90f, yaw, 0f);
        boost.settings = new Dictionary<string, float> { { "force", force } };
        return boost;
    }

    public MapObject SpeedFloor(float x, float z, float yaw, float length, float speed, float width = 4f, float y = 0f)
    {
        MapObject floor = stamp.Add(ObjectCatalog.SpeedFloor, x, y, z, yaw, new Vector3(width, 0.15f, length));
        floor.settings = new Dictionary<string, float> { { "vitesse", speed } };
        return floor;
    }

    public MapObject Prop(string type, float x, float z, float yaw = 0f, float size = 1f, float y = 0f, Color? color = null)
    {
        return stamp.Add(type, x, y, z, yaw, size, color);
    }
}
