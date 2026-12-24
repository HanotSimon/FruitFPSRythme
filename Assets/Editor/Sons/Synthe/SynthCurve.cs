using System;

/// <summary>Courbes toutes faites pour les volumes et les hauteurs. Le temps est en secondes.</summary>
public static class SynthCurve
{
    public static float Clamp(float x, float min, float max)
    {
        return x < min ? min : x > max ? max : x;
    }

    /// <summary>De 0 à 1 en douceur, quand x va de 0 à 1.</summary>
    public static float Smooth(float x)
    {
        x = Clamp(x, 0f, 1f);
        return x * x * (3f - 2f * x);
    }

    public static float Lerp(float a, float b, float x)
    {
        return a + (b - a) * Clamp(x, 0f, 1f);
    }

    /// <summary>Descente naturelle : 1 au départ, 37 % après <paramref name="decay"/> secondes.</summary>
    public static float Decay(float t, float decay)
    {
        return t < 0f ? 1f : (float)Math.Exp(-t / decay);
    }

    /// <summary>Un coup : montée droite pendant l'attaque, puis descente naturelle.</summary>
    public static float Hit(float t, float attack, float decay)
    {
        if (t < 0f)
            return 0f;
        return t < attack ? t / attack : (float)Math.Exp(-(t - attack) / decay);
    }

    /// <summary>Glissade de hauteur d'une fréquence à une autre, régulière à l'oreille.</summary>
    public static float Glide(float t, float from, float to, float seconds)
    {
        return from * (float)Math.Pow(to / from, Clamp(t / seconds, 0f, 1f));
    }

    /// <summary>Chute de hauteur façon grosse caisse : part de haut et se pose vite.</summary>
    public static float Drop(float t, float from, float to, float decay)
    {
        return to + (from - to) * Decay(t, decay);
    }

    /// <summary>Bosse : 0 au départ, 1 au sommet, 0 à la fin.</summary>
    public static float Bump(float t, float start, float top, float end)
    {
        return t < top ? Smooth((t - start) / (top - start)) : 1f - Smooth((t - top) / (end - top));
    }

    /// <summary>Multiplie une fréquence par un nombre de demi-tons.</summary>
    public static float Semitones(float semitones)
    {
        return (float)Math.Pow(2.0, semitones / 12.0);
    }

    public static float Sin(float turns)
    {
        return (float)Math.Sin(turns * 2.0 * Math.PI);
    }

    /// <summary>
    /// Hésitation aléatoire et lisse, entre -1 et 1, qui se répète exactement toutes les <paramref name="period"/>
    /// secondes (indispensable pour les boucles).
    /// </summary>
    public static Func<float, float> Wobble(float period, int points, int seed)
    {
        SynthRandom random = new SynthRandom(seed);
        float[] values = new float[points];
        for (int i = 0; i < points; i++)
            values[i] = random.Bipolar();

        return t =>
        {
            float x = t / period * points;
            int i = (int)Math.Floor(x);
            float f = x - i;
            float a = values[((i - 1) % points + points) % points];
            float b = values[(i % points + points) % points];
            float c = values[((i + 1) % points + points) % points];
            float d = values[((i + 2) % points + points) % points];
            // Courbe lisse qui passe par tous les points
            return b + 0.5f * f * (c - a + f * (2f * a - 5f * b + 4f * c - d + f * (3f * (b - c) + d - a)));
        };
    }
}

/// <summary>Hasard reproductible : la même graine donne toujours le même son, sur toutes les machines.</summary>
public class SynthRandom
{
    uint state;

    public SynthRandom(int seed)
    {
        state = (uint)seed * 2654435761u + 1013904223u;
        if (state == 0)
            state = 1;
        for (int i = 0; i < 4; i++)
            Next();
    }

    /// <summary>De 0 à 1.</summary>
    public float Next()
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return (state >> 8) * (1f / 16777216f);
    }

    /// <summary>De -1 à 1.</summary>
    public float Bipolar()
    {
        return Next() * 2f - 1f;
    }

    public float Range(float min, float max)
    {
        return min + (max - min) * Next();
    }

    /// <summary>Tirage régulier à l'oreille, pour les fréquences et les durées.</summary>
    public float RangeLog(float min, float max)
    {
        return min * (float)Math.Pow(max / min, Next());
    }
}
