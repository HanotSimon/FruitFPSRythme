using System;
using System.Collections.Generic;

public enum SongDrum
{
    Kick, KickTight, Snare, Stick,
    HatClosed, HatHalf, HatOpen, Ride, Bell,
    CrashLeft, CrashRight, China,
    TomHigh, TomMid, TomLow, TomFloor
}

/// <summary>Un coup de batterie.</summary>
public struct SongHit
{
    public SongDrum Drum;
    public double Time;
    /// <summary>De 0 (effleuré) à 1 (à fond).</summary>
    public double Strength;
}

/// <summary>
/// Fabrique chaque élément de la batterie à partir de trois ingrédients : des notes qui retombent (les peaux),
/// du bruit filtré (le timbre de la caisse claire, l'air) et des grappes de fréquences métalliques (les cymbales).
/// </summary>
public static class SongDrumKit
{
    /// <summary>Un coup. « force » change le timbre, « variant » évite d'entendre deux fois exactement le même son.</summary>
    public static float[] Make(SongDrum drum, double force, int variant)
    {
        SongRandom random = new SongRandom((int)drum * 101 + variant * 17 + 7);
        double v = random.Range(0.985, 1.015);

        switch (drum)
        {
            case SongDrum.Kick: return Kick(0.070, force, v, random);
            case SongDrum.KickTight: return Kick(0.042, force, v, random);
            case SongDrum.Snare: return Snare(force, v, random);
            case SongDrum.Stick: return Stick(v, random);
            case SongDrum.HatClosed: return Hat(0.034, force, random);
            case SongDrum.HatHalf: return Hat(0.11, force, random);
            case SongDrum.HatOpen: return Hat(0.27, force, random);
            case SongDrum.Ride: return Ride(force, random);
            case SongDrum.Bell: return Bell(force, random);
            case SongDrum.CrashLeft: return Crash(1.0, random);
            case SongDrum.CrashRight: return Crash(1.13, random);
            case SongDrum.China: return China(random);
            case SongDrum.TomHigh: return Tom(172 * v, 0.115, force, random);
            case SongDrum.TomMid: return Tom(132 * v, 0.14, force, random);
            case SongDrum.TomLow: return Tom(101 * v, 0.17, force, random);
            default: return Tom(76 * v, 0.21, force, random);
        }
    }

    // ---------- Les recettes ----------

    // « decay » court pour la double pédale : les coups rapides restent détachés.
    static float[] Kick(double decay, double force, double v, SongRandom random)
    {
        float[] s = new float[SongDsp.Samples(0.5)];
        // Le ventre : une note qui plonge de 210 à 52 Hz en un éclair.
        Skin(s, 52 * v, 1.0, decay, 3.1, 0.011, 0.0008);
        Skin(s, 74 * v, 0.35, decay * 0.45, 1.6, 0.012, 0.0008);
        Saturate(s, 1.5);
        // La batte : le « clic » qui perce à travers les guitares.
        Noise(s, 2600, 5200, 1.05 * force, 0.0002, 0.0055, random);
        Noise(s, 5200, 11000, 0.55 * force, 0.0002, 0.0036, random);
        Skin(s, 1350, 0.20 * force, 0.0045, 0.5, 0.002, 0.0002);
        Skin(s, 3300, 0.30 * force, 0.0030, 0.4, 0.002, 0.0002);
        return s;
    }

    static float[] Snare(double force, double v, SongRandom random)
    {
        float[] s = new float[SongDsp.Samples(0.6)];
        // La peau et le fût.
        Skin(s, 186 * v, 0.80, 0.050, 0.35, 0.008, 0.0005);
        Skin(s, 268 * v, 0.44, 0.040, 0.25, 0.008, 0.0004);
        Skin(s, 389 * v, 0.24, 0.026, 0.15, 0.006, 0.0003);
        Skin(s, 612 * v, 0.24, 0.018, 0.10, 0.004, 0.0003);
        Skin(s, 948 * v, 0.26 * force, 0.016, 0.05, 0.004, 0.0002);
        // Le claquement de la baguette.
        Noise(s, 1500, 7000, 1.05 * force, 0.0001, 0.0038, random);
        // Le timbre (les fils métalliques sous la caisse) : trois bandes qui s'éteignent chacune à leur vitesse.
        Noise(s, 800, 2400, 0.30, 0.0010, 0.052, random);
        Noise(s, 2400, 6000, 0.46 * (0.6 + 0.4 * force), 0.0012, 0.062, random);
        Noise(s, 6000, 13000, 0.36 * (0.5 + 0.5 * force), 0.0015, 0.070, random);
        Noise(s, 2000, 9000, 0.08, 0.004, 0.140, random);
        Saturate(s, 1.35);
        return s;
    }

    static float[] Tom(double hz, double decay, double force, SongRandom random)
    {
        float[] s = new float[SongDsp.Samples(0.9)];
        Skin(s, hz, 1.0, decay, 0.42, 0.030, 0.0010);
        Skin(s, hz * 1.59, 0.38, decay * 0.55, 0.30, 0.022, 0.0008);
        Skin(s, hz * 2.14, 0.20, decay * 0.35, 0.20, 0.016, 0.0006);
        Skin(s, hz * 2.65, 0.12, decay * 0.25, 0.15, 0.012, 0.0005);
        Saturate(s, 1.4);
        Noise(s, 1500, 4500, 0.42 * force, 0.0002, 0.0055, random);
        Noise(s, 4000, 9000, 0.18 * force, 0.0002, 0.0040, random);
        Noise(s, 200, 900, 0.05, 0.002, decay * 0.6, random);
        return s;
    }

    static float[] Stick(double v, SongRandom random)
    {
        float[] s = new float[SongDsp.Samples(0.25)];
        Skin(s, 1720 * v, 0.55, 0.013, 0.02, 0.003, 0.0002);
        Skin(s, 2590 * v, 0.42, 0.010, 0.02, 0.003, 0.0002);
        Skin(s, 4130 * v, 0.20, 0.006, 0.02, 0.002, 0.0001);
        Noise(s, 1500, 9000, 0.35, 0.0001, 0.0022, random);
        return s;
    }

    static float[] Hat(double decay, double force, SongRandom random)
    {
        float[] s = new float[SongDsp.Samples(Math.Min(1.4, decay * 7 + 0.05))];
        Metal(s, 200, 2600, 15800, 0.42, decay * 1.25, decay * 0.85, 5.5, 0.0014, random);
        Noise(s, 7000, 15500, 0.17, 0.0010, decay * 0.9, random);
        Noise(s, 3500, 7500, 0.05, 0.0010, decay * 0.8, random);
        Noise(s, 5000, 12000, 0.30 * force, 0.0001, 0.0030, random);
        Skin(s, 420, 0.012, 0.03, 0, 0.01, 0.001);
        return s;
    }

    static float[] Ride(double force, SongRandom random)
    {
        float[] s = new float[SongDsp.Samples(1.5)];
        Metal(s, 260, 600, 15000, 0.16, 0.50, 0.20, 1.0, 0.003, random);
        Metal(s, 40, 2700, 6800, 0.24 * (0.6 + 0.4 * force), 0.10, 0.05, 0.0, 0.0004, random);
        Noise(s, 3500, 11000, 0.30 * force, 0.0001, 0.0028, random);
        return s;
    }

    static float[] Bell(double force, SongRandom random)
    {
        float[] s = new float[SongDsp.Samples(1.2)];
        double[] tones = { 683, 1117, 1624, 2290, 2981, 3890, 4870, 6120 };
        double[] levels = { 0.10, 0.20, 0.22, 0.20, 0.16, 0.12, 0.08, 0.05 };
        for (int i = 0; i < tones.Length; i++)
            Skin(s, tones[i] * random.Range(0.997, 1.003), levels[i], 0.30 / (1 + i * 0.35), 0, 0.01, 0.0004);
        Metal(s, 90, 1500, 13000, 0.10, 0.35, 0.15, 1.0, 0.002, random);
        Noise(s, 3500, 11000, 0.28 * force, 0.0001, 0.0028, random);
        return s;
    }

    static float[] Crash(double size, SongRandom random)
    {
        float[] s = new float[SongDsp.Samples(4.0)];
        // Une cymbale frappée fort : l'aigu explose puis s'éteint d'abord, le grave reste.
        Metal(s, 480, 380 * size, 15800, 0.42, 0.95, 0.42, 1.6, 0.0035, random);
        Noise(s, 3000, 15000, 0.30, 0.0015, 0.055, random);
        Noise(s, 5000, 15500, 0.13, 0.0060, 0.420, random);
        Noise(s, 1200, 5000, 0.12, 0.0020, 0.110, random);
        Skin(s, 232 * size, 0.05, 0.06, 0, 0.01, 0.001);
        return s;
    }

    static float[] China(SongRandom random)
    {
        float[] s = new float[SongDsp.Samples(2.2)];
        Metal(s, 380, 330, 14000, 0.62, 0.36, 0.22, -0.3, 0.0020, random);
        Noise(s, 1500, 9000, 0.36, 0.0008, 0.085, random);
        Noise(s, 3500, 14000, 0.14, 0.0040, 0.240, random);
        Saturate(s, 1.8);
        return s;
    }

    // ---------- Les ingrédients ----------

    /// <summary>
    /// Peau (ou corps) frappée : une note qui s'éteint. Elle commence « drop » fois plus haut (0,5 = +50 %)
    /// et rejoint sa hauteur en « dropTime » secondes. Les durées sont des constantes de temps (temps pour tomber à 37 %).
    /// </summary>
    static void Skin(float[] s, double hz, double level, double decay, double drop, double dropTime, double attack)
    {
        double phase = 0;
        for (int i = 0; i < s.Length; i++)
        {
            double t = i / (double)SongDsp.Rate;
            phase += hz * (1 + drop * Math.Exp(-t / dropTime)) / SongDsp.Rate;
            double envelope = Math.Exp(-t / decay) * (1 - Math.Exp(-t / attack));
            if (t > decay * 12) break;
            s[i] += (float)(Math.Sin(2 * Math.PI * phase) * envelope * level);
        }
    }

    /// <summary>Bruit limité à une bande de fréquences.</summary>
    static void Noise(float[] s, double low, double high, double level, double attack, double decay, SongRandom random)
    {
        SongFilter a = SongFilter.HighPass(low), b = SongFilter.HighPass(low), c = SongFilter.LowPass(high), d = SongFilter.LowPass(high);
        // Compense la largeur de bande : « level » reste le niveau entendu quelle que soit la bande choisie.
        double scale = level * Math.Sqrt(SongDsp.Rate / 2.0 / Math.Max(500, high - low));
        // Le filtre démarre un peu avant pour être déjà « chaud » au moment de l'attaque.
        for (int i = 0; i < 200; i++) d.Process(c.Process(b.Process(a.Process(random.Signed()))));

        for (int i = 0; i < s.Length; i++)
        {
            double t = i / (double)SongDsp.Rate;
            if (t > decay * 12) break;
            double n = d.Process(c.Process(b.Process(a.Process(random.Signed()))));
            s[i] += (float)(n * scale * Math.Exp(-t / decay) * (1 - Math.Exp(-t / attack)));
        }
    }

    /// <summary>
    /// Métal : beaucoup de fréquences sans rapport entre elles, comme une vraie cymbale. Les graves tiennent
    /// « decayLow », les aiguës « decayHigh ». « tilt » : décibels par octave (positif = plus brillant).
    /// </summary>
    static void Metal(float[] s, int count, double low, double high, double level, double decayLow, double decayHigh, double tilt, double attack, SongRandom random)
    {
        double[] sum = new double[s.Length];
        double power = 0;

        for (int n = 0; n < count; n++)
        {
            double place = random.Next();
            double hz = low + (high - low) * place;
            double edge = SongDsp.Smooth(1.0, 0.85, place) * SongDsp.Smooth(-0.02, 0.05, place);
            double gain = Math.Pow(10, tilt * Math.Log(hz / high, 2) / 20) * random.Range(0.35, 1.0) * edge;
            double decay = SongDsp.Lerp(decayLow, decayHigh, Math.Pow(place, 0.6)) * random.Range(0.7, 1.3);
            power += gain * gain / 2;

            // Sinus amorti calculé par récurrence : deux multiplications par échantillon.
            double w = 2 * Math.PI * hz / SongDsp.Rate, r = Math.Exp(-1.0 / (decay * SongDsp.Rate));
            double k1 = 2 * r * Math.Cos(w), k2 = r * r, phase = random.Range(0, 2 * Math.PI);
            double y1 = gain * Math.Sin(phase - w) / r, y2 = gain * Math.Sin(phase - 2 * w) / (r * r);
            int length = Math.Min(s.Length, SongDsp.Samples(decay * 9));

            for (int i = 0; i < length; i++)
            {
                double y = k1 * y1 - k2 * y2;
                y2 = y1; y1 = y;
                sum[i] += y;
            }
        }

        double scale = level / Math.Sqrt(power);
        for (int i = 0; i < s.Length; i++)
            s[i] += (float)(sum[i] * scale * (1 - Math.Exp(-i / (attack * SongDsp.Rate))));
    }

    static void Saturate(float[] s, double drive)
    {
        double level = SongDsp.Soft(drive);
        for (int i = 0; i < s.Length; i++) s[i] = (float)(SongDsp.Soft(s[i] * drive) / level);
    }
}
