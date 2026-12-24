using System.Collections.Generic;
using UnityEngine;

/// <summary>Un effet en cours : il vieillit tout seul (au ralenti si le jeu l'est) et se redessine à chaque image.</summary>
public abstract class FxItem
{
    /// <summary>Secondes depuis le début.</summary>
    public float Age;
    public float Duration;

    /// <summary>De 0 (début) à 1 (fin).</summary>
    public float Progress => Duration > 0f ? Mathf.Clamp01(Age / Duration) : 1f;

    public abstract void Draw(GlowBrush brush);
}

/// <summary>Tous les effets d'une même sorte. Finis, ils sont remis en réserve : plus rien n'est créé en plein combat.</summary>
public class FxPool<T> where T : FxItem, new()
{
    readonly List<T> active = new List<T>();
    readonly Stack<T> free = new Stack<T>();
    readonly int limit;

    /// <param name="limit">Nombre d'effets en même temps ; au-delà, le plus vieux est remplacé.</param>
    public FxPool(int limit)
    {
        this.limit = limit;
    }

    public int Count => active.Count;
    public T this[int index] => active[index];

    /// <summary>Un effet tout neuf, déjà en route : il ne reste qu'à le régler.</summary>
    public T Start(float duration)
    {
        T item;
        if (active.Count >= limit)
        {
            item = active[0];
            active.RemoveAt(0);
        }
        else
        {
            item = free.Count > 0 ? free.Pop() : new T();
        }

        item.Age = 0f;
        item.Duration = Mathf.Max(0.01f, duration);
        active.Add(item);
        return item;
    }

    /// <summary>Dessine les effets en cours, puis les fait vieillir : chacun est vu au moins une fois à pleine force.</summary>
    public void Draw(GlowBrush brush, float dt)
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            T item = active[i];
            item.Draw(brush);
            item.Age += dt;

            if (item.Age >= item.Duration)
            {
                active.RemoveAt(i);
                free.Push(item);
            }
        }
    }
}

/// <summary>Courbes d'animation des effets. « t » va de 0 à 1.</summary>
public static class FxEase
{
    /// <summary>Part vite, finit en douceur.</summary>
    public static float OutCubic(float t)
    {
        t = 1f - Mathf.Clamp01(t);
        return 1f - t * t * t;
    }

    /// <summary>Part très vite, puis presque immobile : le souffle d'une explosion.</summary>
    public static float OutExpo(float t)
    {
        return t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * Mathf.Max(0f, t));
    }

    /// <summary>Dépasse la cible puis revient : donne du ressort.</summary>
    public static float OutBack(float t, float overshoot = 1.7f)
    {
        t = Mathf.Clamp01(t) - 1f;
        return 1f + t * t * ((overshoot + 1f) * t + overshoot);
    }

    public static float Smooth(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    /// <summary>Monte jusqu'à 1 en « peak », puis redescend à 0 : un coup sec suivi d'un retour en douceur.</summary>
    public static float Bump(float t, float peak)
    {
        if (t <= 0f || t >= 1f)
            return 0f;
        return t < peak ? Smooth(t / peak) : 1f - Smooth((t - peak) / (1f - peak));
    }
}
