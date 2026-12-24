using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Les structures du générateur : chacune est un petit terrain de jeu complet, pensé pour enchaîner
/// (monter, sauter, dasher, retomber en vitesse). Avant vers -Z, donc tourné vers le centre de l'arène.
/// Pour en ajouter une : écrire une fonction ici et l'ajouter à la table et à un thème.
/// </summary>
public static class MapStructures
{
    static readonly Dictionary<string, Action<MapKit>> Table = new Dictionary<string, Action<MapKit>>
    {
        // Grandes
        { "tour", Tower }, { "ruelle", WallRun }, { "pont", BridgeWay }, { "cuves", Vats }, { "gradins", Stands },
        { "dalles", Slabs }, { "piliers", PillarRing }, { "porte", Gate }, { "bosse", Funbox },
        // Petites
        { "perchoir", Perch }, { "bosquet", Grove }, { "abri", Cover }, { "muraille", BoostWall }, { "piles", AmpStack }, { "marches", Steps },
        // Centre
        { "statue", Statue }, { "autel", DrumAltar }, { "flipper", Flipper }
    };

    public static IEnumerable<string> Names => Table.Keys;

    public static Stamp Build(string name, MapKit kit)
    {
        Table[name](kit);
        return kit.stamp;
    }

    /// <summary>La recette d'une structure, pour la poser à la main.</summary>
    public static Action<MapKit> Named(string name)
    {
        return Table[name];
    }

    // ---------- Grandes structures ----------

    // Une rampe, puis des jump pads d'étage en étage. Le sommet voit toute l'arène.
    static void Tower(MapKit k)
    {
        float first = k.dice.Pick(new[] { 2.5f, 3f, 3.5f }), rise = k.dice.Pick(new[] { 3.5f, 4f });
        bool tall = k.dice.Chance(0.6f);
        k.Block(0f, 0f, 7f, 7f, first);
        k.Slope(0f, -3.5f - first * 2.2f, 0f, 5f, first, first * 2.2f, 0f, k.dice.Pick(new[] { ObjectCatalog.Ramp, PieceShapes.Stairs }), k.second);
        k.Table(-7.5f, 0.5f, 6f, 6f, first + rise, k.accent, ObjectCatalog.Platform, 1.6f);
        k.Pad(1.5f, 1.4f, rise, first);
        if (tall)
        {
            k.Table(-3.6f, 7.7f, 6f, 6f, first + rise * 2f, k.second, PieceShapes.Hex, 1.6f);
            k.Pad(-7.9f, -0.4f, rise, first + rise);
        }
    }

    // Deux murs parallèles : on passe de l'un à l'autre en wall dash. Un jump pad à l'entrée pour partir haut.
    static void WallRun(MapKit k)
    {
        float length = k.dice.Pick(new[] { 14f, 16f, 18f }), height = k.dice.Range(6f, 8f), half = k.dice.Pick(new[] { 3.5f, 4f });
        float shift = k.dice.Pick(new[] { 0f, 3f });
        k.Wall(-half, -shift, length, height, 1f, 90f, k.accent);
        k.Wall(half, shift, length, height, 1f, 90f, k.accent);
        k.Pad(0f, -length * 0.5f - 1f, 5f);
        // Dehors, un panneau renvoie vers l'arène.
        k.Boost(-half - 0.5f, -shift, 270f);
        k.Boost(half + 0.5f, shift, 90f);
        if (k.dice.Chance(0.5f))
        {
            k.Prop("tube_neon", -half, length * 0.5f - shift + 0.6f, 0f, 1.2f, 0f, k.second);
            k.Prop("tube_neon", half, length * 0.5f + shift + 0.6f, 0f, 1.2f, 0f, k.second);
        }
    }

    // Deux perchoirs reliés par un pont : on tire d'en haut, on passe dessous.
    static void BridgeWay(MapKit k)
    {
        float top = k.dice.Pick(new[] { 4.5f, 5f, 5.5f }), length = Mathf.Clamp(k.room - 12f, 10f, 16f), x = length * 0.5f + 3f;
        k.Block(-x, 0f, 6f, 6f, top, 0f, k.accent);
        k.Table(x, 0f, 6f, 6f, top, k.accent, ObjectCatalog.Platform, 2.4f);
        k.stamp.Add(PieceShapes.Bridge, 0f, top - 0.56f, 0f, 90f, new Vector3(4f, 1.4f, length));
        k.Slope(-x, -3f - top * 1.7f, 0f, 4.5f, top, top * 1.7f, 0f, PieceShapes.Stairs, k.second);
        k.Pad(x, -5.6f, top);
        if (k.dice.Chance(0.6f))
            k.Prop("caisson", x + 0.9f, 1.6f, 0f, 0.7f, top);
    }

    // L'usine : deux cuves, une passerelle, des cheminées.
    static void Vats(MapKit k)
    {
        float low = k.dice.Range(3f, 4f), high = low + k.dice.Range(2.5f, 3.5f);
        k.Block(-5.2f, 0f, 7f, 7f, low, 0f, NeonStyle.Green, PieceShapes.Round);
        k.Block(5.2f, 1f, 7f, 7f, high, 0f, NeonStyle.Orange, PieceShapes.Round);
        k.Slope(-5.2f, -3.5f - low * 1.8f, 0f, 4f, low, low * 1.8f, 0f, PieceShapes.Stairs);
        k.Pad(-5f, 0.3f, high - low, low);
        k.Pad(5.2f, -5.2f, high);
        k.Pillar(-3.9f, 4.9f, 2.2f, k.dice.Range(11f, 14f));
        k.Pillar(-6.4f, 4.9f, 2.2f, k.dice.Range(8f, 11f));
        k.Prop("lance_flammes", 5.4f, 2.4f, 0f, 1f, high);
    }

    // Des gradins qu'on monte en sautant.
    static void Stands(MapKit k)
    {
        float width = Mathf.Clamp(k.room - 2f, 10f, 18f), step = k.Step;
        int rows = k.dice.Int(3, 4);
        for (int i = 0; i < rows; i++)
            k.Block(0f, i * 3f, width, 3f, step * (i + 1), 0f, i % 2 == 0 ? (Color?)null : k.accent);
        float back = (rows - 1) * 3f, top = step * rows;
        k.Prop("caisson", -width * 0.5f + 2.2f, back + 0.1f, 0f, 0.8f, top);
        k.Prop("caisson", width * 0.5f - 2.2f, back + 0.1f, 0f, 0.8f, top);
        if (width > 13f)
            k.Prop("eclair", 0f, back + 0.5f, 0f, 0.8f, top, k.second);
    }

    // Un escalier de dalles flottantes qui tourne, saut après saut.
    static void Slabs(MapKit k)
    {
        int count = k.dice.Int(4, 5), side = k.dice.Chance(0.5f) ? 1 : -1;
        float step = k.Step, radius = 6.6f;
        for (int i = 0; i < count; i++)
        {
            float a = (180f + side * i * 60f) * Mathf.Deg2Rad, top = step * (i + 1);
            k.Block(Mathf.Sin(a) * radius, Mathf.Cos(a) * radius, 5f, 5f, top, Mathf.Max(0f, top - 0.5f), i % 2 == 0 ? k.accent : (Color?)null, PieceShapes.Hex);
        }

        float summit = step * (count + 1);
        k.Block(0f, 0f, 5.4f, 5.4f, summit, summit - 0.8f, k.second, PieceShapes.Hex);
        k.Pillar(0f, 0f, 1.4f, summit - 0.8f);
        if (k.dice.Chance(0.6f))
            k.Prop("tube_neon", 0f, 0f, 0f, 0.7f, summit, k.second);
    }

    // Un cercle de colonnes autour d'un socle : le cœur du temple.
    static void PillarRing(MapKit k)
    {
        int count = k.dice.Pick(new[] { 5, 6, 6 });
        float radius = 9f, height = k.dice.Range(8f, 12f);
        for (int i = 0; i < count; i++)
        {
            float a = (i + 0.5f) * 360f / count * Mathf.Deg2Rad;
            k.Pillar(Mathf.Sin(a) * radius, Mathf.Cos(a) * radius, 2.2f, i % 2 == 0 ? height : height * 0.7f, i % 2 == 0 ? k.accent : (Color?)null);
        }

        k.Block(0f, 0f, 7f, 7f, k.Step, 0f, null, PieceShapes.Hex);
        k.Prop(k.dice.Pick(new[] { "crane", "mediator", "vinyle", "guitare" }), 0f, 0f, 0f, 0.8f, k.Step);
    }

    // Un grand mur percé : tout le monde passe par la porte, sauf ceux qui utilisent les panneaux.
    static void Gate(MapKit k)
    {
        k.stamp.Add("mur_perce", 0f, 0f, 0f, 0f, new Vector3(15f, 9f, 1.6f), k.accent);
        k.Boost(-5.2f, -0.8f, 180f);
        k.Boost(5.2f, -0.8f, 180f);
        if (k.dice.Chance(0.6f))
            k.SpeedFloor(0f, 3.5f, 180f, 9f, 28f);
        k.Prop("projecteur", -6f, 1.9f, 180f);
        k.Prop("projecteur", 6f, 1.9f, 180f);
    }

    // Skatepark : on monte d'un côté, on décolle de l'autre.
    static void Funbox(MapKit k)
    {
        float height = k.dice.Pick(new[] { 2f, 2.5f, 3f }), ramp = height * 2.6f, flat = 6f;
        k.Block(0f, 0f, flat, 7f, height, 0f, k.accent);
        k.Slope(-flat * 0.5f - ramp, 0f, 90f, 7f, height, ramp);
        k.Slope(flat * 0.5f + ramp, 0f, 270f, 7f, height, ramp, 0f, k.dice.Pick(new[] { ObjectCatalog.Ramp, PieceShapes.Kicker }), k.second);
        if (k.dice.Chance(0.5f))
            k.stamp.Add("muret", 0f, height, 2.8f, 0f, new Vector3(flat, 1.2f, 0.6f), k.second);
    }

    // ---------- Petites structures ----------

    // Un poste d'observation, à un jump pad du sol.
    static void Perch(MapKit k)
    {
        float top = k.dice.Pick(new[] { 4f, 5f, 6f });
        string shape = k.dice.Pick(new[] { ObjectCatalog.Platform, PieceShapes.Hex, PieceShapes.Round });
        k.Table(0f, 0f, 7f, 7f, top, k.accent, shape, 2.4f);
        k.Pad(0f, -5.8f, top);
        switch (k.dice.Int(0, 2))
        {
            case 0: k.Prop("ampli", 0f, 1.7f, 0f, 0.7f, top); break;
            case 1: k.Prop("eclair", 0f, 2f, 0f, 0.7f, top, k.second); break;
            default: k.Prop("tube_neon", 0f, 2.2f, 0f, 0.8f, top, k.second); break;
        }
    }

    static void Grove(MapKit k)
    {
        bool snow = k.map.ambience.preset == "glacier";
        string[] trees = snow ? new[] { "sapin_neige", "grand_arbre_neige" } : k.dice.Pick(new[]
        {
            new[] { "arbre_rond", "arbre_touffu" }, new[] { "sapin", "arbre_fin" }, new[] { "grand_arbre", "arbre_petit" }, new[] { "champignon", "arbre_touffu" }
        });
        string bush = snow ? "buisson_neige" : "buisson", flower = k.dice.Pick(new[] { "fleur", "fleur_2", "champignons" });

        float turn = k.dice.Range(0f, 360f);
        for (int i = 0; i < 3; i++)
        {
            float a = (turn + i * 120f) * Mathf.Deg2Rad, r = k.dice.Range(4.2f, 5f);
            string tree = trees[i % 2];
            k.Prop(tree, Mathf.Sin(a) * r, Mathf.Cos(a) * r, k.dice.Range(0f, 360f), (tree == "champignon" ? 6.5f : 3f) * k.dice.Range(0.85f, 1.1f));
            float b = a + Mathf.PI / 3f;
            k.Prop(i == 0 ? flower : bush, Mathf.Sin(b) * 3.4f, Mathf.Cos(b) * 3.4f, k.dice.Range(0f, 360f), i == 0 ? 4f : 1.6f);
        }

        k.Prop("rocher_plat", 0f, 0f, turn, 1.6f);
        if (k.dice.Chance(0.6f))
            k.Prop("eclair", 0f, 0f, 0f, 0.8f, 1.57f, k.second);
    }

    // De quoi souffler deux secondes à l'abri des jets.
    static void Cover(MapKit k)
    {
        switch (k.dice.Int(0, 2))
        {
            case 0:     // caisses de tournée empilées
                k.Prop("flight_case", -1.75f, 0f);
                k.Prop("flight_case", 1.75f, 0f);
                k.Prop("flight_case", 0f, 0f, k.dice.Range(-8f, 8f), 1f, 2.42f);
                break;
            case 1:     // muret en L
                k.stamp.Add("muret", 0f, 0f, 0f, 0f, new Vector3(7f, 1.6f, 0.8f), k.accent);
                k.stamp.Add("muret", -3.1f, 0f, 2.7f, 90f, new Vector3(4.5f, 1.6f, 0.8f), k.accent);
                k.Prop("tube_neon", 3.1f, 1f, 0f, 0.8f, 0f, k.second);
                break;
            default:    // caissons de basse
                k.Prop("caisson", -1.95f, 0f);
                k.Prop("caisson", 1.95f, 0f);
                k.Prop("caisson", 0f, 0f, 0f, 0.8f, 3.67f);
                break;
        }
    }

    // Un mur isolé, un panneau de chaque côté.
    static void BoostWall(MapKit k)
    {
        float width = k.dice.Range(8f, 11f), height = k.dice.Range(6f, 8f);
        k.Wall(0f, 0f, width, height, 1.2f, 0f, k.accent);
        k.Boost(0f, -0.6f, 180f, 80f);
        k.Boost(0f, 0.6f, 0f, 60f);
        k.Prop("tube_neon", -width * 0.5f - 0.7f, 0f, 0f, 1.1f, 0f, k.second);
        k.Prop("tube_neon", width * 0.5f + 0.7f, 0f, 0f, 1.1f, 0f, k.second);
    }

    static void AmpStack(MapKit k)
    {
        k.Prop("ampli", -2.3f, 0f);
        k.Prop("ampli", 2.3f, 0f);
        if (k.dice.Chance(0.5f))
            k.Prop("ampli", 0f, 0f, 0f, 0.8f, 5.95f);
        k.Prop("lance_flammes", -5.7f, -0.4f);
        k.Prop("lance_flammes", 5.7f, -0.4f);
    }

    // Trois blocs de plus en plus hauts : un petit parcours de sauts.
    static void Steps(MapKit k)
    {
        float step = k.Step;
        k.Block(-3.6f, 0f, 3.6f, 4f, step);
        k.Block(0f, 0f, 3.6f, 4f, step * 2f, 0f, k.accent);
        k.Block(3.6f, 0f, 3.6f, 4f, step * 3f, 0f, k.second);
    }

    // ---------- Centre de l'arène ----------

    static void Statue(MapKit k)
    {
        float step = k.Step * 0.8f;
        k.Block(0f, 0f, 11f, 11f, step, 0f, null, PieceShapes.Hex);
        k.Block(0f, 0f, 7.4f, 7.4f, step * 2f, step, k.accent, PieceShapes.Hex);
        k.Prop(k.dice.Pick(new[] { "guitare", "crane", "vinyle", "mediator" }), 0f, 0f, 0f, 1f, step * 2f);
    }

    // Un tambour géant : le meilleur tremplin de la map, il se mérite.
    static void DrumAltar(MapKit k)
    {
        k.Block(0f, 0f, 9f, 9f, 1f, 0f, k.accent, PieceShapes.Round);
        k.Pad(0f, 0f, 14f, 1f, PieceShapes.Drum);
        for (int i = 0; i < 4; i++)
        {
            float a = (45f + i * 90f) * Mathf.Deg2Rad;
            k.Prop("tube_neon", Mathf.Sin(a) * 7.5f, Mathf.Cos(a) * 7.5f, 0f, 1.3f, 0f, i % 2 == 0 ? k.second : k.accent);
        }
    }

    // Deux panneaux face à face : ils se renvoient le joueur par-dessus le centre.
    static void Flipper(MapKit k)
    {
        float half = Mathf.Clamp(k.room * 0.5f - 1f, 12.5f, 15f);
        for (int side = -1; side <= 1; side += 2)
        {
            k.Wall(side * half, 0f, 9f, 7f, 1.2f, 90f, k.accent);
            k.Boost(side * (half - 0.6f), 0f, side > 0 ? 270f : 90f, 80f);
            k.Prop("tube_neon", side * half, -5.2f, 0f, 1.2f, 0f, k.second);
            k.Prop("tube_neon", side * half, 5.2f, 0f, 1.2f, 0f, k.second);
        }

        k.Block(0f, 0f, 6f, 6f, k.Step, 0f, k.second, PieceShapes.Hex);
    }

    // ---------- La scène ----------

    /// <summary>
    /// La grande scène : murs d'amplis, portique de projecteurs, flammes et barrières. Se pose contre un bord, face au centre.
    /// Rend sa profondeur derrière son centre, pour savoir où la coller.
    /// </summary>
    public static Stamp Stage(MapKit k, float width, out float back)
    {
        const float deck = 1.5f, depth = 9f, front = -depth * 0.5f;
        back = depth * 0.5f;
        bool large = width >= 23f;
        k.Block(0f, 0f, width, depth, deck);

        // Le fond
        int look = k.dice.Int(0, 2);
        if (large && look == 0)
        {
            k.Prop("ecran", 0f, 2.8f, 0f, 1f, deck);
            k.Prop("ampli", -8.5f, 3f, 0f, 1f, deck);
            k.Prop("ampli", 8.5f, 3f, 0f, 1f, deck);
        }
        else
        {
            k.Prop("mur_amplis", 0f, 3.2f, 0f, 1f, deck);
            if (large)
            {
                k.Prop("caisson", -8.8f, 2.8f, 0f, 1f, deck);
                k.Prop("caisson", 8.8f, 2.8f, 0f, 1f, deck);
            }
        }

        // La vedette
        float starZ = -0.85f;
        switch (look)
        {
            case 0: k.Pad(0f, starZ, 14f, deck, PieceShapes.Drum); break;
            case 1: k.Prop("micro", 0f, starZ, 0f, 1f, deck); break;
            default: k.Prop("crane", 0f, starZ - 0.6f, 0f, 0.8f, deck); break;
        }

        if (large)
            k.Prop("portique", 0f, front + 0.9f, 0f, 1f, deck, k.accent);

        // Les accès de chaque côté, les flammes entre les deux
        float stairs = width * 0.5f - 2.6f;
        for (int side = -1; side <= 1; side += 2)
        {
            k.Slope(side * stairs, front - 3f, 0f, 4f, deck, 3f, 0f, PieceShapes.Stairs, k.second);
            k.Prop("projecteur", side * (width * 0.5f + 1.5f), 1f, side * 20f);
            if (large)
            {
                k.Prop("lance_flammes", side * 2.6f, front - 1.8f);
                k.Prop("barriere", side * 2.15f, front - 6.5f);
            }
        }

        return k.stamp;
    }
}
