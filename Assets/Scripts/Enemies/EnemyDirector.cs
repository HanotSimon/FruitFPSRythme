using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chef d'orchestre des ennemis : il décide QUI a le droit d'attaquer et QUAND,
/// pour que le jeu reste fun et jamais injuste.
///  - peu d'attaquants en même temps
///  - un délai minimum entre deux attaques
///  - une trêve après chaque touche sur le joueur
///  - un plafond d'ennemis vivants
/// </summary>
public static class EnemyDirector
{
    public static int maxSimultaneousAttackers = 2;
    public static float minDelayBetweenAttacks = 1.1f;
    public static int maxAliveEnemies = 8;

    static readonly List<FruitEnemy> all = new List<FruitEnemy>();
    static readonly HashSet<FruitEnemy> attackers = new HashSet<FruitEnemy>();
    static float nextAttackTime;
    static float noAttackUntil;

    public static IReadOnlyList<FruitEnemy> All => all;
    public static int Alive => all.Count;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        all.Clear();
        attackers.Clear();
        nextAttackTime = 0f;
        noAttackUntil = 0f;
    }

    public static void Register(FruitEnemy enemy)
    {
        if (!all.Contains(enemy))
            all.Add(enemy);
    }

    public static void Unregister(FruitEnemy enemy)
    {
        all.Remove(enemy);
        attackers.Remove(enemy);
    }

    /// <summary>Demande l'autorisation de commencer une attaque.</summary>
    public static bool TryBeginAttack(FruitEnemy enemy)
    {
        if (attackers.Contains(enemy)) return true;
        if (Time.time < noAttackUntil) return false;
        if (Time.time < nextAttackTime) return false;
        if (attackers.Count >= maxSimultaneousAttackers) return false;

        attackers.Add(enemy);
        nextAttackTime = Time.time + minDelayBetweenAttacks * Random.Range(0.8f, 1.4f);
        return true;
    }

    public static void EndAttack(FruitEnemy enemy)
    {
        attackers.Remove(enemy);
    }

    /// <summary>Renvoie l'attaque la plus imminente qui va toucher le joueur à sa position actuelle.</summary>
    public static bool TryGetThreat(PlayerSplat player, out FruitEnemy source, out float timeLeft)
    {
        source = null;
        timeLeft = float.MaxValue;

        foreach (FruitEnemy enemy in all)
        {
            if (enemy.TryGetThreat(player, out float t) && t < timeLeft)
            {
                timeLeft = t;
                source = enemy;
            }
        }

        return source != null;
    }

    /// <summary>Le joueur vient d'être touché : tout le monde se calme un moment.</summary>
    public static void NotifyPlayerHit(float graceSeconds)
    {
        noAttackUntil = Mathf.Max(noAttackUntil, Time.time + graceSeconds);
    }
}
