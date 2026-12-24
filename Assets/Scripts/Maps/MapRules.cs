using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Règles communes à toutes les maps : préréglages de difficulté et score conseillé.
/// </summary>
public static class MapRules
{
    public const int PerfectPoints = 100;
    public const int GoodPoints = 50;
    /// <summary>Petit plus pour chaque fruit éclaté en rythme ou par une explosion : viser rapporte plus que tirer dans le vide.</summary>
    public const int KillPoints = 25;
    /// <summary>Points par seconde d'une action longue bien tenue.</summary>
    public const int HoldPointsPerSecond = 100;

    /// <summary>
    /// Score conseillé : le maximum sans bouger, multiplié par la part demandée par la difficulté.
    /// En Normal, un joueur immobile doit être presque parfait, un joueur qui court a de la marge.
    /// </summary>
    public static int SuggestedScore(IReadOnlyList<BeatEvent> beats, Difficulty difficulty)
    {
        if (beats == null)
            return 0;

        float maximum = 0f;
        foreach (BeatEvent beat in beats)
            maximum += PerfectPoints + (beat.IsHold ? beat.duration * HoldPointsPerSecond : 0f);

        int score = Mathf.RoundToInt(maximum * ScoreShare(difficulty));
        return score < 1000 ? RoundTo(score, 50) : RoundTo(score, 100);
    }

    static float ScoreShare(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Easy: return 0.55f;
            case Difficulty.Hard: return 1.2f;
            case Difficulty.Hell: return 1.5f;
            default: return 0.9f;
        }
    }

    static int RoundTo(int value, int step)
    {
        return Mathf.RoundToInt(value / (float)step) * step;
    }

    /// <summary>Score réellement demandé par une map, automatique ou choisi à la main.</summary>
    public static int RequiredScore(MapData map, IReadOnlyList<BeatEvent> beats)
    {
        return map.rules.autoScore ? SuggestedScore(beats, map.difficulty) : Mathf.Max(0, map.rules.requiredScore);
    }

    /// <summary>Remplit les règles et les fruits selon la difficulté choisie.</summary>
    public static void ApplyDifficulty(MapData map, Difficulty difficulty)
    {
        map.difficulty = difficulty;
        RuleSettings r = map.rules;
        FruitSettings f = map.fruits;

        switch (difficulty)
        {
            case Difficulty.Easy:
                r.health = 8; r.perfectWindow = 0.16f; r.goodWindow = 0.30f;
                f.maxAlive = 6; f.spawnInterval = 2f; f.explosiveShare = 0.20f;
                break;
            case Difficulty.Hard:
                r.health = 4; r.perfectWindow = 0.09f; r.goodWindow = 0.17f;
                f.maxAlive = 10; f.spawnInterval = 1.1f; f.explosiveShare = 0.15f;
                break;
            case Difficulty.Hell:
                r.health = 3; r.perfectWindow = 0.07f; r.goodWindow = 0.13f;
                f.maxAlive = 13; f.spawnInterval = 0.8f; f.explosiveShare = 0.20f;
                break;
            default:
                r.health = 5; r.perfectWindow = 0.12f; r.goodWindow = 0.22f;
                f.maxAlive = 8; f.spawnInterval = 1.5f; f.explosiveShare = 0.15f;
                break;
        }
    }

    /// <summary>
    /// Remet d'aplomb une map lue dans un fichier : parties manquantes et valeurs absurdes
    /// (fichier modifié à la main, version plus ancienne...).
    /// </summary>
    public static void Repair(MapData map)
    {
        map.arena = map.arena ?? new ArenaSettings();
        map.ambience = map.ambience ?? new AmbienceSettings();
        map.fruits = map.fruits ?? new FruitSettings();
        map.fruits.types = map.fruits.types ?? new List<string>();
        map.rules = map.rules ?? new RuleSettings();
        map.objects = map.objects ?? new List<MapObject>();
        map.objects.RemoveAll(o => o == null || string.IsNullOrEmpty(o.type));

        foreach (MapObject o in map.objects)
        {
            o.position = new Vector3(RepairPosition(o.position.x), RepairPosition(o.position.y), RepairPosition(o.position.z));
            o.scale = new Vector3(RepairScale(o.scale.x), RepairScale(o.scale.y), RepairScale(o.scale.z));
        }

        if (string.IsNullOrWhiteSpace(map.name))
            map.name = "Map sans nom";
        if (string.IsNullOrWhiteSpace(map.id))
            map.id = NewId();

        map.audioOffsetMs = Mathf.Clamp(map.audioOffsetMs, -2000f, 2000f);
        map.arena.size = Mathf.Clamp(map.arena.size, 20f, 200f);
        map.arena.wallHeight = Mathf.Clamp(map.arena.wallHeight, 0f, 40f);
        map.ambience.lightIntensity = Mathf.Clamp(map.ambience.lightIntensity, 0f, 4f);
        map.ambience.fog = Mathf.Clamp01(map.ambience.fog);

        map.fruits.total = Mathf.Max(0, map.fruits.total);
        map.fruits.maxAlive = Mathf.Clamp(map.fruits.maxAlive, 1, 30);
        map.fruits.spawnInterval = Mathf.Clamp(map.fruits.spawnInterval, 0f, 30f);
        map.fruits.explosiveShare = Mathf.Clamp01(map.fruits.explosiveShare);

        map.rules.health = Mathf.Clamp(map.rules.health, 1, 20);
        map.rules.perfectWindow = Mathf.Clamp(map.rules.perfectWindow, 0.02f, 0.5f);
        map.rules.goodWindow = Mathf.Clamp(map.rules.goodWindow, map.rules.perfectWindow, 1f);
        map.rules.playerSpeed = Mathf.Clamp(map.rules.playerSpeed, 0f, 30f);
        map.rules.gravity = Mathf.Clamp(map.rules.gravity, 0f, 60f);
        map.rules.jumpHeight = Mathf.Clamp(map.rules.jumpHeight, 0f, 12f);
        map.rules.endDelay = Mathf.Clamp(map.rules.endDelay, 0f, 30f);
    }

    static float RepairPosition(float value)
    {
        return float.IsNaN(value) ? 0f : Mathf.Clamp(value, -500f, 500f);
    }

    // Une taille nulle, négative ou illisible redevient 1.
    static float RepairScale(float value)
    {
        return value > 0.01f ? Mathf.Min(value, 200f) : 1f;
    }

    public static string NewId()
    {
        return System.Guid.NewGuid().ToString("N").Substring(0, 10);
    }

    public static string NameOf(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Easy: return "Facile";
            case Difficulty.Hard: return "Difficile";
            case Difficulty.Hell: return "Enfer";
            default: return "Normal";
        }
    }

    public static string NameOf(ArenaShape shape)
    {
        switch (shape)
        {
            case ArenaShape.Circle: return "Ronde";
            case ArenaShape.Hexagon: return "Hexagone";
            case ArenaShape.Corridor: return "Couloir";
            case ArenaShape.Cross: return "Croix";
            case ArenaShape.Islands: return "Îles";
            case ArenaShape.Project: return "Arène du projet";
            default: return "Carrée";
        }
    }
}
