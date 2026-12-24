using System.Collections.Generic;
using UnityEngine;

/// <summary>Une famille de maps : ses formes, ses ambiances, ses structures et son décor.</summary>
public class MapTheme
{
    public string name;
    public string[] ambiences;
    public ArenaShape[] shapes;
    /// <summary>Structures possibles, voir <see cref="MapStructures"/>. Citée deux fois = deux fois plus de chances.</summary>
    public string[] big, small, center;
    /// <summary>Alignés le long du bord, en alternance.</summary>
    public string[] edge;
    /// <summary>Petit décor semé dans les coins vides : on passe au travers, ou on le contourne sans y penser.</summary>
    public string[] scatter;
    /// <summary>Chances d'avoir une grande scène de concert au fond.</summary>
    public float stage = 0.5f;
    /// <summary>Chances de n'avoir aucun mur au bord : on peut tomber.</summary>
    public float open;
    /// <summary>Couples de couleurs pour les grandes pièces.</summary>
    public Color[][] colors;
}

/// <summary>Un réglage qui change tout, de temps en temps.</summary>
public class MapChallenge
{
    public string name;
    public System.Action<MapData, Dice> apply;
}

/// <summary>Les thèmes et les défis de « Surprends-moi ». Pour en ajouter un : ajouter un bloc à la liste.</summary>
public static class MapThemes
{
    static readonly string[] Plants = { "herbe", "herbe_rase", "fleur", "fleur_2", "fleur_3", "buisson", "champignons" };
    static readonly string[] Backstage = { "flight_case", "tube_neon", "barriere", "projecteur", "caisson" };

    static Color[] Pair(Color a, Color b)
    {
        return new[] { a, b };
    }

    public static readonly IReadOnlyList<MapTheme> All = new[]
    {
        new MapTheme
        {
            name = "Concert", ambiences = new[] { "concert", "neon", "orage" }, stage = 1f,
            shapes = new[] { ArenaShape.Square, ArenaShape.Square, ArenaShape.Hexagon, ArenaShape.Circle, ArenaShape.Cross },
            big = new[] { "tour", "ruelle", "pont", "gradins", "porte" }, small = new[] { "piles", "abri", "perchoir", "muraille" },
            center = new[] { "autel", "statue", "flipper" }, edge = new[] { "tube_neon", "ampli", "tube_neon", "projecteur" }, scatter = Backstage,
            colors = new[] { Pair(NeonStyle.Cyan, NeonStyle.Pink), Pair(NeonStyle.Violet, NeonStyle.Gold), Pair(NeonStyle.Pink, NeonStyle.Violet) }
        },
        new MapTheme
        {
            name = "Forêt électrique", ambiences = new[] { "toxique", "crepuscule", "neon" }, stage = 0.3f,
            shapes = new[] { ArenaShape.Circle, ArenaShape.Hexagon, ArenaShape.Circle, ArenaShape.Square },
            big = new[] { "dalles", "tour", "dalles", "pont", "piliers" }, small = new[] { "bosquet", "bosquet", "perchoir", "marches" },
            center = new[] { "bosquet", "statue", "dalles", "autel" }, edge = new[] { "sapin", "arbre_rond", "grand_arbre", "eclair" }, scatter = Plants,
            colors = new[] { Pair(NeonStyle.Green, NeonStyle.Violet), Pair(NeonStyle.Cyan, NeonStyle.Gold), Pair(NeonStyle.Violet, NeonStyle.Green) }
        },
        new MapTheme
        {
            name = "Forêt gelée", ambiences = new[] { "glacier" }, stage = 0.35f,
            shapes = new[] { ArenaShape.Circle, ArenaShape.Hexagon, ArenaShape.Corridor },
            big = new[] { "dalles", "pont", "ruelle", "bosse" }, small = new[] { "bosquet", "bosquet", "perchoir", "abri" },
            center = new[] { "statue", "dalles", "bosquet" }, edge = new[] { "sapin_neige", "grand_arbre_neige", "sapin_neige", "tube_neon" },
            scatter = new[] { "buisson_neige", "rocher_plat", "buisson_neige", "tube_neon" },
            colors = new[] { Pair(NeonStyle.Cyan, NeonStyle.Violet), Pair(NeonStyle.Violet, NeonStyle.Pink) }
        },
        new MapTheme
        {
            name = "Skatepark", ambiences = new[] { "crepuscule", "jour", "neon" }, stage = 0.4f,
            shapes = new[] { ArenaShape.Square, ArenaShape.Circle, ArenaShape.Corridor, ArenaShape.Cross },
            big = new[] { "bosse", "bosse", "ruelle", "pont", "tour" }, small = new[] { "muraille", "marches", "perchoir", "abri" },
            center = new[] { "bosse", "flipper", "autel" }, edge = new[] { "tube_neon", "mediator", "tube_neon", "eclair" }, scatter = new[] { "flight_case", "tube_neon", "barriere" },
            colors = new[] { Pair(NeonStyle.Orange, NeonStyle.Cyan), Pair(NeonStyle.Pink, NeonStyle.Gold), Pair(NeonStyle.Cyan, NeonStyle.Pink) }
        },
        new MapTheme
        {
            name = "Usine à jus", ambiences = new[] { "toxique", "enfer", "orage" }, stage = 0.25f,
            shapes = new[] { ArenaShape.Square, ArenaShape.Corridor, ArenaShape.Cross, ArenaShape.Square },
            big = new[] { "cuves", "cuves", "porte", "pont", "ruelle" }, small = new[] { "abri", "muraille", "marches", "perchoir" },
            center = new[] { "cuves", "autel", "flipper" }, edge = new[] { "pilier", "caisson", "pilier", "lance_flammes" }, scatter = new[] { "flight_case", "lance_flammes", "caisson" },
            colors = new[] { Pair(NeonStyle.Orange, NeonStyle.Green), Pair(NeonStyle.Green, NeonStyle.Pink) }
        },
        new MapTheme
        {
            name = "Archipel", ambiences = new[] { "cosmos", "glacier", "crepuscule", "neon" }, stage = 0.7f, open = 0.7f,
            shapes = new[] { ArenaShape.Islands },
            big = new[] { "perchoir", "dalles", "marches", "bosse" }, small = new[] { "perchoir", "bosquet", "abri", "marches", "muraille" },
            center = new[] { "dalles", "statue", "autel", "piliers" }, edge = new[] { "tube_neon", "arbre_rond", "tube_neon", "sapin" }, scatter = Plants,
            colors = new[] { Pair(NeonStyle.Violet, NeonStyle.Cyan), Pair(NeonStyle.Gold, NeonStyle.Pink), Pair(NeonStyle.Cyan, NeonStyle.Green) }
        },
        new MapTheme
        {
            name = "Stade", ambiences = new[] { "jour", "concert", "crepuscule" }, stage = 0.6f,
            shapes = new[] { ArenaShape.Circle, ArenaShape.Square, ArenaShape.Hexagon },
            big = new[] { "gradins", "gradins", "gradins", "bosse" }, small = new[] { "abri", "piles", "muraille" },
            center = new[] { "flipper", "autel", "bosse" }, edge = new[] { "projecteur", "tube_neon" }, scatter = Backstage,
            colors = new[] { Pair(NeonStyle.Gold, NeonStyle.Cyan), Pair(NeonStyle.Pink, NeonStyle.Cyan) }
        },
        new MapTheme
        {
            name = "Temple du riff", ambiences = new[] { "enfer", "orage", "crepuscule" }, stage = 0.35f,
            shapes = new[] { ArenaShape.Hexagon, ArenaShape.Cross, ArenaShape.Circle },
            big = new[] { "piliers", "tour", "porte", "gradins" }, small = new[] { "marches", "perchoir", "bosquet" },
            center = new[] { "piliers", "statue", "autel" }, edge = new[] { "pilier", "lance_flammes", "pilier", "eclair" }, scatter = new[] { "lance_flammes", "rocher_plat", "tube_neon" },
            colors = new[] { Pair(NeonStyle.Gold, NeonStyle.Orange), Pair(NeonStyle.Violet, NeonStyle.Gold) }
        },
        new MapTheme
        {
            name = "Station orbitale", ambiences = new[] { "cosmos" }, stage = 0.3f, open = 0.35f,
            shapes = new[] { ArenaShape.Hexagon, ArenaShape.Circle, ArenaShape.Islands, ArenaShape.Cross },
            big = new[] { "dalles", "tour", "pont", "ruelle" }, small = new[] { "perchoir", "muraille", "marches" },
            center = new[] { "dalles", "autel", "flipper" }, edge = new[] { "tube_neon", "eclair" }, scatter = new[] { "tube_neon", "flight_case" },
            colors = new[] { Pair(NeonStyle.Violet, NeonStyle.Cyan), Pair(NeonStyle.Cyan, NeonStyle.Pink) }
        }
    };

    public static readonly IReadOnlyList<MapChallenge> Challenges = new[]
    {
        new MapChallenge { name = "Poudrière", apply = (map, dice) => { map.fruits.explosiveShare = 1f; map.fruits.maxAlive += 1; } },
        new MapChallenge { name = "Gravité lunaire", apply = (map, dice) => { map.rules.gravity = 9f; map.rules.jumpHeight = 3.4f; } },
        new MapChallenge { name = "Pied au plancher", apply = (map, dice) => { map.rules.playerSpeed = 16f; map.rules.gravity = 24f; map.rules.jumpHeight = 2.2f; } },
        new MapChallenge { name = "La horde", apply = (map, dice) => { map.fruits.maxAlive = 15; map.fruits.spawnInterval = 0.7f; map.rules.health += 2; } },
        new MapChallenge
        {
            name = "Une seule espèce", apply = (map, dice) =>
            {
                map.fruits.types = new List<string> { dice.Pick(Fruits) };
                map.fruits.explosiveShare = 0.3f;
            }
        }
    };

    /// <summary>Identifiants des fruits du jeu.</summary>
    public static readonly string[] Fruits = { "aubergine", "avocat", "banane", "cactus", "carotte", "piment", "citron", "melon" };
}
