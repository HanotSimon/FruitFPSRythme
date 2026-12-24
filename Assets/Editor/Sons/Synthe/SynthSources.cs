using System;

/// <summary>Bruits : la matière première des souffles, des explosions, des impacts et des cymbales.</summary>
public static class SynthNoise
{
    /// <summary>Bruit blanc : toutes les fréquences à égalité, comme une radio mal réglée.</summary>
    public static SynthSound White(float seconds, int seed)
    {
        SynthSound sound = new SynthSound(seconds);
        SynthRandom random = new SynthRandom(seed);
        float[] x = sound.Channels[0];
        for (int i = 0; i < x.Length; i++)
            x[i] = random.Bipolar();
        return sound;
    }

    /// <summary>Bruit rose : plus rond, plus grave, comme une cascade.</summary>
    public static SynthSound Pink(float seconds, int seed)
    {
        SynthSound sound = White(seconds, seed);
        Tint(sound.Channels[0]);
        return sound;
    }

    /// <summary>Deux bruits différents, un par oreille : le son entoure le joueur.</summary>
    public static SynthSound Wide(float seconds, int seed, bool pink = false)
    {
        return pink
            ? SynthSound.Wide(Pink(seconds, seed), Pink(seconds, seed + 501))
            : SynthSound.Wide(White(seconds, seed), White(seconds, seed + 501));
    }

    /// <summary>Bruit qui se répète exactement tous les <paramref name="period"/> échantillons, pour les boucles.</summary>
    public static SynthSound Repeating(int period, int repeats, int seed, bool pink = false)
    {
        SynthRandom random = new SynthRandom(seed);
        float[] once = new float[period];
        for (int i = 0; i < period; i++)
            once[i] = random.Bipolar();

        float[] x = new float[period * repeats];
        for (int i = 0; i < x.Length; i++)
            x[i] = once[i % period];
        if (pink)
            Tint(x);
        return new SynthSound(x);
    }

    // Filtre de Paul Kellet : -3 dB par octave.
    static void Tint(float[] x)
    {
        double b0 = 0, b1 = 0, b2 = 0, b3 = 0, b4 = 0, b5 = 0, b6 = 0;
        for (int i = 0; i < x.Length; i++)
        {
            double w = x[i];
            b0 = 0.99886 * b0 + w * 0.0555179;
            b1 = 0.99332 * b1 + w * 0.0750759;
            b2 = 0.96900 * b2 + w * 0.1538520;
            b3 = 0.86650 * b3 + w * 0.3104856;
            b4 = 0.55000 * b4 + w * 0.5329522;
            b5 = -0.7616 * b5 - w * 0.0168980;
            x[i] = (float)((b0 + b1 + b2 + b3 + b4 + b5 + b6 + w * 0.5362) * 0.2);
            b6 = w * 0.115926;
        }
    }

    /// <summary>
    /// Crépitements : des petits claquements au hasard, <paramref name="perSecond"/> par seconde.
    /// Beaucoup de faibles, quelques forts, comme un feu ou un arc électrique.
    /// </summary>
    public static SynthSound Crackle(float seconds, Func<float, float> perSecond, int seed)
    {
        SynthSound sound = new SynthSound(seconds);
        SynthRandom random = new SynthRandom(seed);
        float[] x = sound.Channels[0];

        for (int i = 0; i < x.Length; i++)
        {
            if (random.Next() * SynthSound.Rate >= perSecond((float)i / SynthSound.Rate))
                continue;

            float r = random.Next();
            float level = r * r * r * (random.Next() < 0.5f ? -1f : 1f);
            int length = (int)random.RangeLog(4f, 60f);
            for (int k = 0; k < length && i + k < x.Length; k++)
                x[i + k] += level * random.Bipolar() * (1f - (float)k / length);
            x[i] += level;
        }

        return sound;
    }
}

/// <summary>Sons à hauteur précise : sinus, ondes riches, synthèse FM, objets frappés.</summary>
public static class SynthTone
{
    public static SynthSound Sine(float seconds, float hz, float phase = 0f)
    {
        return Sine(seconds, t => hz, phase);
    }

    /// <summary>Sinus dont la fréquence suit une courbe (grosse caisse, sirène, goutte...).</summary>
    public static SynthSound Sine(float seconds, Func<float, float> hz, float phase = 0f)
    {
        return Harmonics(seconds, hz, new[] { 1f }, phase);
    }

    /// <summary>Son fait d'un fondamental et de ses harmoniques, avec le niveau de chacune.</summary>
    public static SynthSound Harmonics(float seconds, Func<float, float> hz, float[] levels, float phase = 0f)
    {
        SynthSound sound = new SynthSound(seconds);
        float[] x = sound.Channels[0];
        double turns = phase;

        for (int i = 0; i < x.Length; i++)
        {
            float f = hz((float)i / SynthSound.Rate);
            turns += f / SynthSound.Rate;
            if (turns > 1e6)
                turns -= 1e6;

            double sum = 0;
            for (int h = 0; h < levels.Length; h++)
            {
                if (f * (h + 1) < SynthSound.Rate * 0.45f)
                    sum += levels[h] * Math.Sin(2 * Math.PI * turns * (h + 1));
            }

            x[i] = (float)sum;
        }

        return sound;
    }

    /// <summary>
    /// Synthèse FM : une onde fait vibrer l'autre. <paramref name="index"/> règle l'agressivité :
    /// 1 = cloche douce, 5 = électrique, 10 = arc à souder.
    /// </summary>
    public static SynthSound Fm(float seconds, Func<float, float> hz, float ratio, Func<float, float> index)
    {
        double carrier = 0, modulator = 0, time = 0;
        return new SynthSound(SynthOversampler.Render((int)(seconds * SynthSound.Rate), step =>
        {
            float t = (float)time;
            double f = hz(t);
            carrier += f * step;
            modulator += f * ratio * step;
            time += step;
            return (float)Math.Sin(2 * Math.PI * carrier + index(t) * Math.Sin(2 * Math.PI * modulator));
        }));
    }

    /// <summary>
    /// Dent de scie « synchronisée » : une onde rapide redémarre à chaque tour d'une onde lente.
    /// Quand <paramref name="ratio"/> bouge, ça hurle comme un arc électrique ou un vieux synthé.
    /// </summary>
    public static SynthSound Sync(float seconds, Func<float, float> hz, Func<float, float> ratio)
    {
        double master = 0, time = 0;
        return new SynthSound(SynthOversampler.Render((int)(seconds * SynthSound.Rate), step =>
        {
            float t = (float)time;
            master += hz(t) * step;
            master -= Math.Floor(master);
            time += step;
            double slave = master * ratio(t);
            slave -= Math.Floor(slave);
            // Fenêtre qui s'éteint à chaque tour : pas de cassure brutale au redémarrage
            return (float)((slave * 2 - 1) * (1 - master));
        }));
    }

    /// <summary>
    /// Objet frappé : chaque mode vibre à sa fréquence (multiple de <paramref name="hz"/>) et s'éteint à son rythme.
    /// </summary>
    public static SynthSound Struck(float seconds, float hz, float[] ratios, float[] levels, float[] decays, float phase = 0f)
    {
        SynthSound sound = new SynthSound(seconds);
        float[] x = sound.Channels[0];

        for (int m = 0; m < ratios.Length; m++)
        {
            double f = hz * ratios[m];
            if (f > SynthSound.Rate * 0.45)
                continue;

            // Oscillateur par rotation : bien plus rapide qu'un sinus par échantillon.
            double angle = 2 * Math.PI * f / SynthSound.Rate;
            double fade = Math.Exp(-1.0 / (decays[m] * SynthSound.Rate));
            double cos = Math.Cos(angle) * fade, sin = Math.Sin(angle) * fade;
            double re = Math.Cos(2 * Math.PI * phase) * levels[m], im = Math.Sin(2 * Math.PI * phase) * levels[m];

            for (int i = 0; i < x.Length; i++)
            {
                x[i] += (float)im;
                double next = re * cos - im * sin;
                im = re * sin + im * cos;
                re = next;
            }
        }

        return sound;
    }

    /// <summary>Petite cloche claire et accordée (barre de métal : modes 1 / 2,76 / 5,4 / 8,9).</summary>
    public static SynthSound Chime(float seconds, float hz, float ring, float sparkle = 0.5f)
    {
        return Struck(seconds, hz,
            new[] { 1f, 1.003f, 2f, 2.756f, 5.404f, 8.933f },
            new[] { 1f, 0.35f, 0.22f, 0.45f * sparkle, 0.3f * sparkle, 0.16f * sparkle },
            new[] { ring, ring * 0.9f, ring * 0.55f, ring * 0.38f, ring * 0.16f, ring * 0.07f });
    }
}
