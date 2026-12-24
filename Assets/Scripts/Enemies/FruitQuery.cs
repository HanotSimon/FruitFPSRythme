using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>Ce qui a tué un fruit.</summary>
public enum KillCause
{
    Shot,
    Dash,
    Finisher,
    Knife,
    KnifeExplosion,
    FruitExplosion,     // réaction en chaîne
    Bounce,             // cogné trop fort contre un mur ou un autre fruit
    Flames,
    Chainsaw,
    Fall
}

/// <summary>
/// Outils pour viser ou toucher plusieurs fruits d'un coup. Tout se mesure par rapport au corps du fruit (une capsule
/// de 5 à 7 m de haut), pas à ses pieds. Les zones détruisent aussi les projectiles ennemis.
/// </summary>
public static class FruitQuery
{
    /// <summary>Le fruit le plus proche du viseur, dans un cône. Null si aucun.</summary>
    /// <param name="halfAngle">Tolérance autour du viseur, en degrés.</param>
    /// <param name="needsSight">Ignore les fruits cachés derrière le décor.</param>
    public static FruitEnemy BestTarget(Vector3 origin, Vector3 direction, float range, float halfAngle, bool needsSight = true)
    {
        FruitEnemy best = null;
        float bestScore = float.MaxValue;
        direction.Normalize();

        for (int i = 0; i < EnemyDirector.All.Count; i++)
        {
            FruitEnemy fruit = EnemyDirector.All[i];
            if (fruit == null || !fruit.IsAlive)
                continue;
            if (!InCone(fruit, origin, direction, range, halfAngle, out float angle, out float distance, out Vector3 aim))
                continue;

            // Pile dans le viseur : le plus proche gagne. Sinon, celui dont le corps est le plus près de l'axe.
            float score = angle <= 0f ? distance * 0.001f : 1f + angle + distance * 0.02f;
            if (score >= bestScore || (needsSight && !Visible(origin, fruit, aim)))
                continue;

            best = fruit;
            bestScore = score;
        }

        return best;
    }

    /// <summary>Tue tous les fruits dans une sphère. Renvoie leur nombre.</summary>
    public static int KillInSphere(Vector3 center, float radius, KillCause cause)
    {
        int killed = 0;
        List<FruitEnemy> fruits = Snapshot();

        foreach (FruitEnemy fruit in fruits)
        {
            if (fruit == null || !fruit.IsAlive || fruit.DistanceTo(center) > radius)
                continue;

            fruit.Kill(Outward(center, fruit) + Vector3.up * 0.3f, cause);
            killed++;
        }

        ListPool<FruitEnemy>.Release(fruits);
        EnemyProjectile.BurstInSphere(center, radius);
        return killed;
    }

    /// <summary>Tue tous les fruits visibles devant un point (flammes, tronçonneuse). Renvoie leur nombre.</summary>
    public static int KillInCone(Vector3 origin, Vector3 direction, float range, float halfAngle, KillCause cause)
    {
        int killed = 0;
        direction.Normalize();
        List<FruitEnemy> fruits = Snapshot();

        foreach (FruitEnemy fruit in fruits)
        {
            if (fruit == null || !fruit.IsAlive)
                continue;
            if (!InCone(fruit, origin, direction, range, halfAngle, out _, out _, out Vector3 aim) || !Visible(origin, fruit, aim))
                continue;

            fruit.Kill(direction, cause);
            killed++;
        }

        ListPool<FruitEnemy>.Release(fruits);
        EnemyProjectile.BurstInCone(origin, direction, range, halfAngle);
        return killed;
    }

    /// <summary>Projette les fruits autour d'un point, sans les tuer. Renvoie leur nombre.</summary>
    public static int KnockInSphere(Vector3 center, float radius, float speed)
    {
        int knocked = 0;
        List<FruitEnemy> fruits = Snapshot();

        foreach (FruitEnemy fruit in fruits)
        {
            if (fruit == null || !fruit.IsAlive)
                continue;

            float distance = fruit.DistanceTo(center);
            if (distance > radius)
                continue;

            float force = speed * Mathf.Lerp(1f, 0.6f, distance / Mathf.Max(0.01f, radius));
            fruit.Knock(Outward(center, fruit) * force + Vector3.up * Mathf.Clamp(force * 0.45f, 3f, 9f));
            knocked++;
        }

        ListPool<FruitEnemy>.Release(fruits);
        EnemyProjectile.BurstInSphere(center, radius);
        return knocked;
    }

    // ---------- Aides ----------

    // Copie de la liste : tuer un fruit l'en retire pendant qu'on la parcourt.
    static List<FruitEnemy> Snapshot()
    {
        List<FruitEnemy> copy = ListPool<FruitEnemy>.Get();
        copy.AddRange(EnemyDirector.All);
        return copy;
    }

    static Vector3 Outward(Vector3 center, FruitEnemy fruit)
    {
        Vector3 flat = Vector3.ProjectOnPlane(fruit.Center - center, Vector3.up);
        if (flat.sqrMagnitude < 0.01f)
            flat = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
        return flat.normalized;
    }

    // On voit le point visé, ou au moins la tête.
    static bool Visible(Vector3 origin, FruitEnemy fruit, Vector3 aim)
    {
        if (FruitSpace.Clear(origin, aim))
            return true;

        fruit.GetBody(out _, out Vector3 top, out _);
        return FruitSpace.Clear(origin, top);
    }

    /// <summary>Le corps du fruit touche-t-il le cône ?</summary>
    /// <param name="angle">Écart entre l'axe et le bord du corps, en degrés (0 = l'axe le traverse).</param>
    /// <param name="distance">Jusqu'à la surface du corps.</param>
    /// <param name="aim">Point du corps le plus proche de l'axe.</param>
    static bool InCone(FruitEnemy fruit, Vector3 origin, Vector3 direction, float range, float halfAngle,
                       out float angle, out float distance, out Vector3 aim)
    {
        fruit.GetBody(out Vector3 bottom, out Vector3 top, out float radius);
        aim = ClosestToRay(origin, direction, range + radius, bottom, top);

        Vector3 to = aim - origin;
        float length = to.magnitude;
        distance = Mathf.Max(0f, length - radius);
        angle = 0f;

        // Collé au fruit : dedans, quel que soit l'angle, sauf s'il est dans le dos.
        if (length <= radius + 0.6f)
            return Vector3.Dot(to, direction) > -0.3f;
        if (distance > range)
            return false;

        // Le corps a une largeur : vu de près, il occupe un grand angle.
        angle = Mathf.Max(0f, Vector3.Angle(direction, to) - Mathf.Asin(Mathf.Clamp01(radius / length)) * Mathf.Rad2Deg);
        return angle <= halfAngle;
    }

    // Point du segment [a, b] le plus proche d'un rayon limité à « reach ».
    static Vector3 ClosestToRay(Vector3 origin, Vector3 direction, float reach, Vector3 a, Vector3 b)
    {
        Vector3 axis = b - a;
        Vector3 fromA = origin - a;
        float axisSq = axis.sqrMagnitude;
        if (axisSq < 0.0001f)
            return a;

        float mixed = Vector3.Dot(direction, axis);
        float rayPart = Vector3.Dot(direction, fromA);
        float axisPart = Vector3.Dot(axis, fromA);
        float denominator = axisSq - mixed * mixed;

        // Deux droites parallèles : n'importe quel point du rayon convient.
        float along = denominator > 0.0001f ? Mathf.Clamp((mixed * axisPart - rayPart * axisSq) / denominator, 0f, reach) : 0f;
        float t = Mathf.Clamp01((mixed * along + axisPart) / axisSq);

        // Le segment a borné t : on recale le rayon, puis le segment une dernière fois.
        along = Mathf.Clamp(Vector3.Dot(a + axis * t - origin, direction), 0f, reach);
        t = Mathf.Clamp01(Vector3.Dot(origin + direction * along - a, axis) / axisSq);
        return a + axis * t;
    }
}
