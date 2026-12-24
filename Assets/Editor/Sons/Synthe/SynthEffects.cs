using System;

/// <summary>Bruitages : jus de fruit, souffles, éclairs, explosions, métal.</summary>
public static class SynthEffects
{
    // ---------- Jus ----------

    /// <summary>
    /// Bulles et gouttes : chaque bulle est un petit sinus qui monte et s'éteint, d'autant plus vite qu'elle est petite.
    /// </summary>
    public static SynthSound Bubbles(float seconds, int count, float lowest, float highest, float spread, int seed)
    {
        SynthSound sound = new SynthSound(seconds);
        SynthRandom random = new SynthRandom(seed);
        float[] x = sound.Channels[0];

        for (int b = 0; b < count; b++)
        {
            float at = spread * (float)Math.Pow(random.Next(), 1.6);
            float hz = random.RangeLog(lowest, highest);
            // Amortissement d'une vraie bulle d'air dans l'eau, selon sa taille
            float radius = 3f / hz;
            float damping = 0.13f / radius + 0.0072f / (float)Math.Pow(radius, 1.5);
            float rise = random.Range(0.12f, 0.45f) * damping;
            float level = random.Range(0.35f, 1f) * (float)Math.Pow(lowest / hz, 0.35) * (1f - 0.6f * at / Math.Max(0.001f, spread));

            int from = (int)(at * SynthSound.Rate);
            double turns = 0;
            for (int i = 0; from + i < x.Length; i++)
            {
                float t = (float)i / SynthSound.Rate;
                float volume = (float)Math.Exp(-damping * t) * Math.Min(1f, t / 0.0012f);
                if (t > 0.004f && volume < 0.001f)
                    break;
                turns += hz * Math.Min(3.2f, 1f + rise * t) / SynthSound.Rate;
                x[from + i] += level * volume * (float)Math.Sin(2 * Math.PI * turns);
            }
        }

        return sound;
    }

    /// <summary>
    /// Fruit éclaté : la claque humide, la pulpe qui gicle, puis les gouttes.
    /// </summary>
    /// <param name="size">0,5 = raisin, 1 = orange, 2 = pastèque.</param>
    public static SynthSound Splat(float seconds, float size, int seed)
    {
        float scale = 1f / (float)Math.Pow(size, 0.45);

        SynthSound slap = SynthNoise.White(seconds, seed)
            .LowPass(t => 700f * scale + 6500f * scale * SynthCurve.Decay(t, 0.012f), 0.9f)
            .Fade(0.022f * size, 0.0008f).Normalize();

        // La pulpe : un bruit très résonant dont la voyelle bouge (« squitch »), haché par le liquide.
        SynthRandom random = new SynthRandom(seed + 3);
        Func<float, float> chop = SynthCurve.Wobble(0.5f, 46, seed + 4);
        float top = random.Range(1500f, 2100f) * scale, turn = random.Range(0.045f, 0.065f) * size;
        SynthSound pulp = SynthNoise.White(seconds, seed + 5)
            .BandPass(t => t < turn ? SynthCurve.Glide(t, 420f * scale, top, turn) : SynthCurve.Glide(t - turn, top, 330f * scale, turn * 2.4f), 3.2f)
            .Shape(t => SynthCurve.Hit(t, 0.006f, 0.07f * size) * (0.55f + 0.45f * chop(t)))
            .Drive(2.5f).Normalize();

        SynthSound drops = Bubbles(seconds, (int)(16 * size) + 6, 480f * scale, 2600f * scale, 0.2f * size, seed + 7).Normalize();
        SynthSound thump = SynthDrums.Kick(seconds, 210f * scale, 78f * scale, 0.018f, 0.045f * size, 0f).Normalize();

        return slap.Gain(0.8f).Add(pulp, 0.85f, 0.004f).Add(drops, 0.5f, 0.012f).Add(thump, 0.7f);
    }

    // ---------- Air ----------

    /// <summary>
    /// Souffle d'un mouvement rapide. La note du souffle monte jusqu'au moment <paramref name="top"/> puis retombe,
    /// comme quelque chose qui passe devant l'oreille.
    /// </summary>
    public static SynthSound Whoosh(float seconds, float low, float high, float top, float end, int seed, float q = 1.1f, bool wide = true)
    {
        SynthSound left = OneWhoosh(seconds, low, high, top, end, seed, q);
        return wide ? SynthSound.Wide(left, OneWhoosh(seconds, low * 1.06f, high * 0.95f, top * 1.08f, end, seed + 41, q)) : left;
    }

    static SynthSound OneWhoosh(float seconds, float low, float high, float top, float end, int seed, float q)
    {
        Func<float, float> center = t => t < top
            ? SynthCurve.Glide(t, low, high, top)
            : SynthCurve.Glide(t - top, high, low * 0.8f, end - top);
        Func<float, float> volume = t =>
        {
            float v = SynthCurve.Bump(t, 0f, top, end);
            return v * v;
        };

        SynthSound air = SynthNoise.Pink(seconds, seed).BandPass(center, q).Shape(volume).Normalize();
        SynthSound hiss = SynthNoise.White(seconds, seed + 1).BandPass(t => center(t) * 3.1f, 0.9f)
            .Shape(t => volume(t) * volume(t)).Normalize();
        return air.Add(hiss, 0.42f);
    }

    // ---------- Électricité ----------

    /// <summary>Décharge électrique : une note qui s'effondre en hurlant, entourée de crépitements.</summary>
    public static SynthSound Zap(float seconds, float from, float to, float fall, int seed, float roughness = 5f)
    {
        SynthRandom random = new SynthRandom(seed);
        Func<float, float> shake = SynthCurve.Wobble(0.31f, 40, seed + 2);

        SynthSound arc = SynthTone.Fm(seconds, t => SynthCurve.Drop(t, from, to, fall) * (1f + 0.09f * shake(t)),
            random.Range(1.37f, 1.45f), t => roughness * (0.35f + 0.65f * SynthCurve.Decay(t, fall * 2f))).Fade(fall * 2.4f, 0.0006f);
        SynthSound sparks = SynthNoise.Crackle(seconds, t => 2600f * SynthCurve.Decay(t, fall * 2.2f) + 60f, seed + 5)
            .HighPass(1700f).Normalize();

        return arc.HighPass(140f).Normalize().Add(sparks, 0.75f).Drive(1.8f).Normalize();
    }

    // ---------- Explosions ----------

    /// <summary>
    /// Corps d'une explosion : un bruit saturé qui s'assombrit très vite, comme si le feu s'éloignait.
    /// </summary>
    /// <param name="bright">Fréquence de départ (Hz) : 9000 = sec et proche, 3000 = lointain.</param>
    public static SynthSound Blast(float seconds, float bright, float dark, float punch, float tail, int seed, float drive = 4f)
    {
        return SynthNoise.White(seconds, seed)
            .LowPass(t => dark + (bright - dark) * (0.75f * SynthCurve.Decay(t, punch) + 0.25f * SynthCurve.Decay(t, tail * 0.6f)), 0.8f)
            .Shape(t => 0.72f * SynthCurve.Hit(t, 0.0008f, punch * 1.6f) + 0.28f * SynthCurve.Hit(t, 0.004f, tail))
            .Normalize().Drive(drive).Normalize();
    }

    /// <summary>Gravats et braises qui retombent : des petits chocs secs, de plus en plus rares et légers.</summary>
    public static SynthSound Debris(float seconds, float perSecond, float decay, int seed)
    {
        SynthSound sound = new SynthSound(seconds);
        SynthRandom random = new SynthRandom(seed);
        float[] x = sound.Channels[0];
        float t = random.Range(0.005f, 0.03f);

        while (t < seconds)
        {
            float hz = random.RangeLog(700f, 4200f);
            float ring = random.Range(0.0015f, 0.006f);
            float r = random.Next();
            float level = (0.15f + 0.85f * r * r) * SynthCurve.Decay(t, decay);
            int from = (int)(t * SynthSound.Rate);
            int length = (int)(ring * 7f * SynthSound.Rate);
            float phase = random.Next();

            for (int i = 0; i < length && from + i < x.Length; i++)
            {
                float s = (float)i / SynthSound.Rate;
                x[from + i] += level * SynthCurve.Hit(s, 0.0003f, ring) * (0.6f * SynthCurve.Sin(hz * s + phase) + 0.4f * random.Bipolar());
            }

            // Le temps jusqu'au prochain choc s'allonge peu à peu
            float density = perSecond * SynthCurve.Decay(t, decay) + 4f;
            t += -(float)Math.Log(Math.Max(1e-4f, random.Next())) / density;
        }

        return sound.Normalize();
    }

    /// <summary>Grondement de fond, irrégulier comme un orage au loin.</summary>
    public static SynthSound Rumble(float seconds, float hz, float attack, float decay, int seed)
    {
        Func<float, float> roll = SynthCurve.Wobble(1.7f, 23, seed + 1);
        return SynthNoise.White(seconds, seed).LowPassSteep(hz)
            .Shape(t => SynthCurve.Hit(t, attack, decay) * (0.65f + 0.35f * roll(t)))
            .Normalize();
    }

    // ---------- Métal ----------

    /// <summary>Lame frappée : des modes aigus, serrés et brillants, qui s'éteignent vite.</summary>
    public static SynthSound Blade(float seconds, float hz, float ring, int seed)
    {
        SynthRandom random = new SynthRandom(seed);
        float[] ratios = { 1f, 1.51f, 2.32f, 3.17f, 4.41f, 5.83f, 7.36f };
        float[] levels = { 0.55f, 0.8f, 1f, 0.75f, 0.6f, 0.4f, 0.25f };
        float[] decays = new float[ratios.Length];
        for (int i = 0; i < ratios.Length; i++)
        {
            ratios[i] *= random.Range(0.985f, 1.015f);
            decays[i] = ring * random.Range(0.75f, 1.15f) / (1f + i * 0.28f);
        }

        return SynthTone.Struck(seconds, hz, ratios, levels, decays).Normalize();
    }
}
