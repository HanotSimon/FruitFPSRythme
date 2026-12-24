using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Une boîte posée dans la map, tournée seulement autour de la verticale.</summary>
public struct PlanBox
{
    public float x, z;              // centre, vu de dessus
    public float halfX, halfZ;
    public float bottom, top;
    /// <summary>Vrai : on se cogne dedans. Faux : c'est seulement de la place occupée à l'œil (feuillage, lueurs).</summary>
    public bool solid;

    float angle, sin, tilted;       // « tilted » = 1 - cosinus : une boîte toute neuve regarde vers +Z

    public float yaw
    {
        get => angle;
        set
        {
            // Calculés une fois pour toutes : le générateur compare ces boîtes des centaines de milliers de fois.
            angle = value;
            sin = Mathf.Sin(value * Mathf.Deg2Rad);
            tilted = 1f - Mathf.Cos(value * Mathf.Deg2Rad);
        }
    }

    public static PlanBox At(float x, float z, float width, float depth, float bottom, float top, float yaw = 0f, bool solid = true)
    {
        return new PlanBox { x = x, z = z, halfX = width * 0.5f, halfZ = depth * 0.5f, bottom = bottom, top = top, yaw = yaw, solid = solid };
    }

    public float Radius => Mathf.Sqrt(halfX * halfX + halfZ * halfZ);

    /// <summary>Gêne la marche au sol.</summary>
    public bool Blocks => solid && bottom < 2.2f && top > 0.5f;

    /// <summary>
    /// Un gros obstacle posé au sol : il lui faut un vrai couloir autour. Un poteau se contourne sans y penser,
    /// et ce qui est sur une estrade ne gêne pas ceux qui passent en bas.
    /// </summary>
    public bool IsBig => Blocks && bottom < 1f && Mathf.Max(halfX, halfZ) >= 1f && Mathf.Min(halfX, halfZ) >= 0.3f;

    public Vector2 Right => new Vector2(1f - tilted, -sin);
    public Vector2 Forward => new Vector2(sin, 1f - tilted);

    public Vector2 Point(float localX, float localZ)
    {
        return new Vector2(x, z) + Right * localX + Forward * localZ;
    }

    public Vector2 Corner(int i)
    {
        return Point(i == 0 || i == 3 ? -halfX : halfX, i < 2 ? -halfZ : halfZ);
    }

    /// <summary>Vrai si les deux boîtes se traversent. « margin » agrandit la première ; négatif, il tolère un contact.</summary>
    public bool Overlaps(PlanBox other, float margin = 0f)
    {
        if (bottom - margin >= other.top || top + margin <= other.bottom)
            return false;
        return FlatOverlap(this, other, margin) && FlatOverlap(other, this, margin);
    }

    // Test des axes séparateurs : les axes de « a » suffisent, on l'appelle dans les deux sens.
    static bool FlatOverlap(PlanBox a, PlanBox b, float margin)
    {
        Vector2 d = new Vector2(b.x - a.x, b.z - a.z), bx = b.Right, bz = b.Forward, ax = a.Right, az = a.Forward;
        float reachX = Mathf.Abs(Vector2.Dot(bx, ax)) * b.halfX + Mathf.Abs(Vector2.Dot(bz, ax)) * b.halfZ;
        float reachZ = Mathf.Abs(Vector2.Dot(bx, az)) * b.halfX + Mathf.Abs(Vector2.Dot(bz, az)) * b.halfZ;
        return Mathf.Abs(Vector2.Dot(d, ax)) < a.halfX + reachX + margin && Mathf.Abs(Vector2.Dot(d, az)) < a.halfZ + reachZ + margin;
    }

    /// <summary>Distance à plat entre un point et la boîte (0 = dedans).</summary>
    public float DistanceTo(Vector2 point)
    {
        Vector2 d = point - new Vector2(x, z);
        float dx = Mathf.Max(0f, Mathf.Abs(Vector2.Dot(d, Right)) - halfX), dz = Mathf.Max(0f, Mathf.Abs(Vector2.Dot(d, Forward)) - halfZ);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>Distance à plat entre deux boîtes (0 = elles se touchent ou l'une est au-dessus de l'autre).</summary>
    public float DistanceTo(PlanBox other)
    {
        if (FlatOverlap(this, other, 0f) && FlatOverlap(other, this, 0f))
            return 0f;

        // Entre deux rectangles séparés, le plus court chemin part toujours d'un coin.
        float best = float.MaxValue;
        for (int i = 0; i < 4; i++)
            best = Mathf.Min(best, Mathf.Min(DistanceTo(other.Corner(i)), other.DistanceTo(Corner(i))));
        return best;
    }
}

/// <summary>
/// L'encombrement de chaque objet du catalogue, en mètres, pour que le générateur sache ce qui tient où
/// sans charger un seul prefab. Un objet ajouté au catalogue n'a besoin d'être ici que si le générateur l'utilise.
/// </summary>
public static class PieceShapes
{
    public const string Round = "plateforme_ronde", Hex = "plateforme_hexagone", Kicker = "tremplin", Stairs = "escalier",
        Bridge = "pont", Drum = "jump_pad_batterie";

    const float DefaultPadForce = 22f, DefaultDrumForce = 28f;

    // Boîtes à la taille 1 : centre x, bas, centre z, largeur, hauteur, profondeur.
    static readonly Dictionary<string, PlanBox[]> Boxes = new Dictionary<string, PlanBox[]>();

    static PieceShapes()
    {
        // Étirables : tout tient dans un cube d'un mètre.
        PlanBox cube = Solid(0f, 0f, 0f, 1f, 1f, 1f);
        foreach (string id in new[] { ObjectCatalog.Platform, ObjectCatalog.Ramp, Kicker, ObjectCatalog.Wall, "muret", "mur_incline", "pilier", ObjectCatalog.SpeedFloor })
            Boxes[id] = new[] { cube };
        Boxes[Round] = new[] { Solid(0f, 0f, 0f, 0.94f, 1f, 0.94f) };
        Boxes[Hex] = new[] { Solid(0f, 0f, 0f, 0.98f, 1f, 0.866f) };
        Boxes[Stairs] = new[] { Solid(0f, 0f, -0.0625f, 1f, 1f, 1.125f) };
        Boxes[Bridge] = new[] { Solid(0f, 0f, 0f, 1f, 0.4f, 1f), Solid(-0.475f, 0.4f, 0f, 0.05f, 0.6f, 1f), Solid(0.475f, 0.4f, 0f, 0.05f, 0.6f, 1f) };
        Boxes["mur_perce"] = new[] { Solid(-0.35f, 0f, 0f, 0.3f, 1f, 1f), Solid(0.35f, 0f, 0f, 0.3f, 1f, 1f), Solid(0f, 0.7f, 0f, 0.4f, 0.3f, 1f) };

        // Interactifs
        Boxes[ObjectCatalog.JumpPad] = new[] { Solid(0f, 0f, 0f, 3.3f, 0.2f, 3.3f), Seen(0f, 0f, 0f, 3.6f, 1.1f, 3.6f) };
        Boxes[Drum] = new[] { Solid(0f, 0f, 0f, 4.8f, 1.35f, 4.8f) };

        // Scène metal
        Boxes["ampli"] = new[] { Solid(0f, 0f, -0.1f, 4.5f, 5.9f, 2.4f) };
        Boxes["mur_amplis"] = new[] { Solid(0f, 0f, -0.2f, 13.5f, 10.1f, 2.7f) };
        Boxes["caisson"] = new[] { Solid(0f, 0f, -0.1f, 3.7f, 3.65f, 2.8f) };
        Boxes["projecteur"] = new[] { Solid(0f, 0f, 0f, 2f, 2.9f, 1.8f) };
        Boxes["portique"] = new[] { Solid(-9f, 0f, 0f, 1.1f, 10.5f, 1.1f), Solid(9f, 0f, 0f, 1.1f, 10.5f, 1.1f), Solid(0f, 9f, 0f, 20.2f, 1.5f, 2.2f) };
        Boxes["arche"] = new[]
        {
            Solid(-5.6f, 0f, 0f, 1.5f, 6.4f, 1.6f), Solid(5.6f, 0f, 0f, 1.5f, 6.4f, 1.6f),
            Solid(-4.7f, 6.4f, 0f, 3.4f, 3.1f, 1.6f), Solid(4.7f, 6.4f, 0f, 3.4f, 3.1f, 1.6f), Solid(0f, 8f, 0f, 7f, 1.5f, 1.6f)
        };
        Boxes["tube_neon"] = new[] { Solid(0f, 0f, 0f, 0.5f, 6f, 0.5f), Seen(0f, 0f, 0f, 1f, 6.05f, 1f) };
        Boxes["eclair"] = new[] { Solid(-0.9f, 0f, 0f, 2.4f, 0.6f, 1.7f), Solid(0f, 0.6f, 0f, 4.2f, 6.7f, 0.8f) };
        Boxes["ecran"] = new[] { Solid(0f, 0f, 0.1f, 12f, 8f, 2.6f) };
        Boxes["lance_flammes"] = new[] { Solid(0f, 0f, 0.3f, 1.9f, 1.4f, 2.5f) };
        Boxes["crane"] = new[] { Solid(0f, 0f, 0.4f, 4.4f, 8.2f, 5.5f) };
        Boxes["guitare"] = new[] { Solid(-0.1f, 0f, 0.3f, 7.2f, 5.6f, 2f), Solid(0.8f, 5.6f, 1.2f, 2.6f, 7.4f, 2.2f) };
        Boxes["cymbale"] = new[] { Solid(0f, 0f, 0f, 1f, 4.6f, 1f), Solid(0f, 4.6f, 0f, 6.2f, 1.2f, 6.2f) };
        Boxes["micro"] = new[] { Solid(0f, 0f, -0.45f, 3f, 7.3f, 4f) };
        Boxes["mediator"] = new[] { Solid(-0.5f, 0f, -0.1f, 4.7f, 5.3f, 2.2f) };
        Boxes["vinyle"] = new[] { Solid(0f, 0f, 0f, 7f, 6.5f, 2.1f) };
        Boxes["flight_case"] = new[] { Solid(0f, 0f, 0f, 3.3f, 2.4f, 2.1f) };
        Boxes["barriere"] = new[] { Solid(0f, 0f, 0f, 4.1f, 1.75f, 0.5f), Seen(0f, 0f, 0f, 4.2f, 1.8f, 1.5f) };

        // Nature : le tronc arrête, le feuillage prend de la place.
        Tree("arbre_rond", 1.27f, 1.25f, 3.32f);
        Tree("arbre_touffu", 1.72f, 1.69f, 2.78f);
        Tree("arbre_petit", 1.55f, 1.53f, 2.1f);
        Tree("grand_arbre", 2.47f, 1.79f, 3.81f);
        Tree("grand_arbre_neige", 2.47f, 1.79f, 3.81f);
        Tree("arbre_fin", 1.66f, 1.15f, 3.32f);
        Tree("sapin", 1.18f, 1.35f, 3.58f);
        Tree("sapin_neige", 1.18f, 1.35f, 3.58f);
        Tree("champignon", 0.69f, 0.69f, 0.7f);
        Tree("champignon_plat", 0.38f, 0.36f, 0.41f);
        Boxes["rocher"] = Boxes["gros_rocher"] = new[] { Solid(0.04f, 0f, -0.05f, 3.34f, 1.23f, 1.72f) };
        Boxes["rocher_plat"] = new[] { Solid(-0.04f, 0f, 0.04f, 2.65f, 0.98f, 1.37f) };
        Soft("buisson", 1.45f, 1.78f);
        Soft("buisson_neige", 1.45f, 1.78f);
        Soft("champignons", 0.37f, 0.39f);
        Soft("fleur", 0.33f, 0.63f);
        Soft("fleur_2", 0.5f, 0.41f);
        Soft("fleur_3", 0.38f, 0.4f);
        Soft("herbe", 0.75f, 0.47f);
        Soft("herbe_rase", 0.65f, 0.2f);
    }

    static PlanBox Solid(float x, float bottom, float z, float width, float height, float depth)
    {
        return PlanBox.At(x, z, width, depth, bottom, bottom + height);
    }

    static PlanBox Seen(float x, float bottom, float z, float width, float height, float depth)
    {
        return PlanBox.At(x, z, width, depth, bottom, bottom + height, 0f, false);
    }

    static void Tree(string id, float width, float depth, float height)
    {
        float trunk = Mathf.Min(width, depth) * 0.24f;
        Boxes[id] = new[] { Solid(0f, 0f, 0f, trunk, height * 0.85f, trunk), Seen(0f, height * 0.4f, 0f, width * 0.8f, height * 0.6f, depth * 0.8f) };
    }

    static void Soft(string id, float width, float height)
    {
        Boxes[id] = new[] { Seen(0f, 0f, 0f, width * 0.7f, height, width * 0.7f) };
    }

    public static bool Knows(string id)
    {
        return Boxes.ContainsKey(id) || id == ObjectCatalog.WallBoost || id == ObjectCatalog.PlayerStart || id == ObjectCatalog.FruitSpawn;
    }

    /// <summary>On peut marcher sur son dessus : il doit donc être atteignable.</summary>
    public static bool IsPlatform(string id)
    {
        return id == ObjectCatalog.Platform || id == Round || id == Hex || id == Bridge;
    }

    /// <summary>Se monte en courant depuis son côté bas (-Z) jusqu'à son côté haut (+Z).</summary>
    public static bool IsSlope(string id)
    {
        return id == ObjectCatalog.Ramp || id == Stairs || id == Kicker;
    }

    /// <summary>Épaisseur du tablier d'un pont, par rapport à sa hauteur totale.</summary>
    public const float BridgeDeck = 0.4f;

    /// <summary>La place prise par un objet posé.</summary>
    public static void AddBoxes(MapObject o, List<PlanBox> list)
    {
        if (o.type == ObjectCatalog.WallBoost)
        {
            // Couché contre son mur : il pousse vers l'avant, son dos est à sa position.
            Panel(0.4f, true);
            Panel(0.9f, false);
            return;
        }

        if (!Boxes.TryGetValue(o.type, out PlanBox[] boxes))
            return;

        PlanBox frame = new PlanBox { x = o.position.x, z = o.position.z, yaw = o.rotation.y };
        foreach (PlanBox box in boxes)
        {
            Vector2 center = frame.Point(box.x * o.scale.x, box.z * o.scale.z);
            list.Add(PlanBox.At(center.x, center.y, box.halfX * 2f * o.scale.x, box.halfZ * 2f * o.scale.z,
                o.position.y + box.bottom * o.scale.y, o.position.y + box.top * o.scale.y, o.rotation.y, box.solid));
        }

        void Panel(float thickness, bool solid)
        {
            Vector2 center = new PlanBox { x = o.position.x, z = o.position.z, yaw = o.rotation.y }.Point(0f, thickness * 0.5f * o.scale.y);
            list.Add(PlanBox.At(center.x, center.y, 4f * o.scale.x, thickness * o.scale.y, o.position.y - 2.5f * o.scale.z, o.position.y + 2.5f * o.scale.z, o.rotation.y, solid));
        }
    }

    /// <summary>La place qu'un objet demande autour de lui pour bien marcher : rien de solide ne doit s'y trouver.</summary>
    public static bool FreeZone(MapObject o, float gravity, out PlanBox zone)
    {
        PlanBox frame = new PlanBox { x = o.position.x, z = o.position.z, yaw = o.rotation.y };
        float y = o.position.y;
        zone = default;

        if (o.type == ObjectCatalog.SpeedFloor)
        {
            // On en sort à toute allure : 8 mètres libres devant.
            Ahead(o.scale.z * 0.5f, 8f, o.scale.x, 0.4f, 4f, out zone);
            return true;
        }

        if (IsSlope(o.type))
        {
            Ahead(-o.scale.z * (o.type == Stairs ? 0.625f : 0.5f) - 4f, 4f, o.scale.x * 0.9f, 0.4f, 3f, out zone);
            return true;
        }

        if (o.type == ObjectCatalog.WallBoost)
        {
            Ahead(0.95f, 8f, 3f, -2f, 4f, out zone);
            return true;
        }

        if (IsPad(o.type))
        {
            float top = y + PadTop(o);
            zone = PlanBox.At(o.position.x, o.position.z, 3.2f, 3.2f, top + 0.2f, top + PadHeight(o, gravity) + 2f);
            return true;
        }

        return false;

        void Ahead(float start, float length, float width, float low, float high, out PlanBox box)
        {
            Vector2 center = frame.Point(0f, start + length * 0.5f);
            box = PlanBox.At(center.x, center.y, width, length, y + low, y + high, frame.yaw);
        }
    }

    public static bool IsPad(string id)
    {
        return id == ObjectCatalog.JumpPad || id == Drum;
    }

    public static float PadTop(MapObject o)
    {
        return (o.type == Drum ? 1.3f : 0.3f) * o.scale.y;
    }

    /// <summary>Hauteur gagnée sur un jump pad, sans le bonus de rythme.</summary>
    public static float PadHeight(MapObject o, float gravity)
    {
        float force = o.type == Drum ? DefaultDrumForce : DefaultPadForce;
        if (o.settings != null && o.settings.TryGetValue("force", out float chosen))
            force = chosen;
        return JumpPad.HeightFor(force, gravity);
    }
}
