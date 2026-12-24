using System;

/// <summary>La batterie : de quoi donner du poids et de l'attaque à tout le reste.</summary>
public static class SynthDrums
{
    /// <summary>Grosse caisse ou coup sourd : un sinus qui tombe de haut et se pose dans le grave.</summary>
    /// <param name="drop">Vitesse de la chute de hauteur, en secondes.</param>
    /// <param name="click">Claquement de la batte (0 à 1).</param>
    public static SynthSound Kick(float seconds, float from, float to, float drop, float ring, float click = 0.4f, int seed = 1)
    {
        SynthSound body = SynthTone.Sine(seconds, t => SynthCurve.Drop(t, from, to, drop), 0.02f)
            .Shape(t => SynthCurve.Hit(t, 0.0007f, ring))
            .Drive(1.9f, 0.12f);

        return body.Normalize().Add(Click(0.012f, 3300f, 0.0022f, seed), click);
    }

    /// <summary>Claquement très bref : l'attaque que l'oreille repère au milieu du bruit.</summary>
    public static SynthSound Click(float seconds, float hz, float decay, int seed)
    {
        SynthSound click = SynthNoise.White(seconds, seed).BandPass(hz, 0.8f).Fade(decay);
        click.Channels[0][0] += 0.6f;
        click.Channels[0][1] += 0.9f;
        click.Channels[0][2] += 0.4f;
        return click.HighPass(500f).Normalize();
    }

    /// <summary>Tom : une peau tendue, avec ses modes de vibration.</summary>
    public static SynthSound Tom(float seconds, float hz, float ring, int seed)
    {
        SynthSound skin = SynthTone.Sine(seconds, t => SynthCurve.Drop(t, hz * 1.75f, hz, 0.028f)).Fade(ring, 0.0008f);
        skin.Add(SynthTone.Struck(seconds, hz,
            new[] { 1.59f, 2.14f, 2.30f, 2.65f, 2.92f },
            new[] { 0.5f, 0.32f, 0.26f, 0.2f, 0.16f },
            new[] { ring * 0.5f, ring * 0.38f, ring * 0.3f, ring * 0.25f, ring * 0.2f }));
        skin.Add(SynthNoise.White(seconds, seed).LowPass(2600f).HighPass(200f).Fade(0.012f), 0.7f);
        return skin.Drive(1.7f, 0.1f).Normalize();
    }

    /// <summary>Caisse claire : deux tons, et le grésillement du timbre.</summary>
    public static SynthSound Snare(float seconds, float hz, float ring, int seed)
    {
        SynthSound drum = SynthTone.Sine(seconds, t => SynthCurve.Drop(t, hz * 1.5f, hz, 0.012f)).Fade(0.05f)
            .Add(SynthTone.Sine(seconds, hz * 1.78f).Fade(0.035f), 0.6f);
        SynthSound wires = SynthNoise.White(seconds, seed).HighPass(1600f).LowPass(9500f).Fade(ring);
        SynthSound hit = SynthNoise.White(seconds, seed + 1).BandPass(2200f, 0.7f).Fade(0.006f);
        return drum.Add(wires, 0.75f).Add(hit, 0.9f).Drive(2.2f, 0.1f).Normalize();
    }

    /// <summary>Cymbale : des dizaines de modes sans rapport entre eux, plus un souffle aigu.</summary>
    public static SynthSound Crash(float seconds, float ring, int seed, bool wide = true)
    {
        SynthSound left = Cymbal(seconds, ring, seed);
        return wide ? SynthSound.Wide(left, Cymbal(seconds, ring, seed + 71)) : left;
    }

    static SynthSound Cymbal(float seconds, float ring, int seed)
    {
        SynthRandom random = new SynthRandom(seed);
        const int count = 56;
        float[] ratios = new float[count], levels = new float[count], decays = new float[count];
        for (int i = 0; i < count; i++)
        {
            float hz = random.RangeLog(420f, 12500f);
            ratios[i] = hz;
            levels[i] = random.Range(0.3f, 1f) * (hz < 1500f ? 0.45f : 1f);
            decays[i] = ring * (float)Math.Pow(3000f / hz, 0.45f) * random.Range(0.7f, 1.2f);
        }

        SynthSound metal = SynthTone.Struck(seconds, 1f, ratios, levels, decays).Normalize();
        SynthSound air = SynthNoise.White(seconds, seed + 13).HighPassSteep(4200f)
            .Shape(t => SynthCurve.Hit(t, 0.001f, ring * 0.45f)).Normalize(0.75f);
        SynthSound hit = SynthNoise.White(seconds, seed + 17).HighPass(900f).Fade(0.012f).Normalize(0.8f);
        return metal.Add(air).Add(hit).Drive(1.5f).Normalize();
    }

    /// <summary>Deux baguettes qui claquent l'une contre l'autre.</summary>
    public static SynthSound Sticks(float seconds, float hz, int seed)
    {
        return SynthTone.Struck(seconds, hz,
                new[] { 1f, 1.43f, 2.21f, 3.36f },
                new[] { 1f, 0.6f, 0.4f, 0.2f },
                new[] { 0.016f, 0.011f, 0.007f, 0.004f })
            .Add(Click(0.01f, 5200f, 0.0014f, seed), 0.6f)
            .Normalize();
    }
}
