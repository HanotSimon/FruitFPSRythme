using System;
using System.Collections.Generic;

/// <summary>Les quatre groupes de micros de la batterie, mixés séparément.</summary>
public sealed class SongDrumStems
{
    public SongStereo Kick, Snare, Toms, Cymbals;
}

/// <summary>Joue une liste de coups avec les sons de <see cref="SongDrumKit"/>.</summary>
public static class SongDrummer
{
    const int Variants = 4;
    static readonly double[] Forces = { 0.4, 0.7, 1.0 };

    public static SongDrumStems Play(List<SongHit> hits, int length, int seed)
    {
        SongDrumStems stems = new SongDrumStems
        {
            Kick = new SongStereo(length), Snare = new SongStereo(length), Toms = new SongStereo(length), Cymbals = new SongStereo(length)
        };
        Dictionary<int, float[]> sounds = new Dictionary<int, float[]>();
        SongRandom random = new SongRandom(seed);
        int turn = 0;

        for (int i = 0; i < hits.Count; i++)
        {
            SongHit hit = hits[i];
            // Un batteur ne frappe jamais deux fois pareil : la force varie un peu, l'instant à peine.
            double strength = Math.Max(0.05, Math.Min(1.0, hit.Strength * (1 + 0.05 * random.Bell())));
            int force = strength < 0.5 ? 0 : strength < 0.85 ? 1 : 2;
            int variant = turn++ % Variants;

            int key = (int)hit.Drum * 100 + force * 10 + variant;
            if (!sounds.TryGetValue(key, out float[] sound))
                sounds[key] = sound = SongDrumKit.Make(hit.Drum, Forces[force], variant);

            bool hat = IsHat(hit.Drum);
            double late = hat || hit.Drum == SongDrum.Ride ? Math.Abs(random.Bell()) * 0.0012 : 0;
            int at = SongDsp.Samples(hit.Time + late);

            // Un charleston qui se referme coupe celui qui sonnait encore.
            if (hat) sound = CutAt(sound, NextHat(hits, i) - at);

            Target(stems, hit.Drum).Add(sound, at, Math.Pow(strength, 1.25), Pan(hit.Drum));
        }

        return stems;
    }

    static bool IsHat(SongDrum drum)
    {
        return drum == SongDrum.HatClosed || drum == SongDrum.HatHalf || drum == SongDrum.HatOpen;
    }

    static int NextHat(List<SongHit> hits, int from)
    {
        for (int i = from + 1; i < hits.Count; i++)
            if (IsHat(hits[i].Drum)) return SongDsp.Samples(hits[i].Time);
        return int.MaxValue;
    }

    static float[] CutAt(float[] sound, int length)
    {
        if (length >= sound.Length || length <= 0) return sound;
        int fade = SongDsp.Samples(0.012);
        float[] cut = new float[Math.Min(sound.Length, length + fade)];
        for (int i = 0; i < cut.Length; i++)
            cut[i] = i < length ? sound[i] : sound[i] * (1 - (i - length) / (float)fade);
        return cut;
    }

    static SongStereo Target(SongDrumStems stems, SongDrum drum)
    {
        switch (drum)
        {
            case SongDrum.Kick: case SongDrum.KickTight: return stems.Kick;
            case SongDrum.Snare: case SongDrum.Stick: return stems.Snare;
            case SongDrum.TomHigh: case SongDrum.TomMid: case SongDrum.TomLow: case SongDrum.TomFloor: return stems.Toms;
            default: return stems.Cymbals;
        }
    }

    // Placement gauche/droite, vu par le batteur.
    static double Pan(SongDrum drum)
    {
        switch (drum)
        {
            case SongDrum.HatClosed: case SongDrum.HatHalf: case SongDrum.HatOpen: return -0.38;
            case SongDrum.Ride: case SongDrum.Bell: return 0.42;
            case SongDrum.CrashLeft: return -0.62;
            case SongDrum.CrashRight: return 0.62;
            case SongDrum.China: return 0.70;
            case SongDrum.TomHigh: return -0.38;
            case SongDrum.TomMid: return -0.10;
            case SongDrum.TomLow: return 0.20;
            case SongDrum.TomFloor: return 0.46;
            default: return 0;
        }
    }
}

/// <summary>Effets de transition : montées de bruit, cymbales à l'envers, impacts, chutes de grave.</summary>
public static class SongEffects
{
    public static SongStereo Make(char kind, double seconds, int seed)
    {
        switch (kind)
        {
            case 'R': return Riser(seconds, seed);
            case 'V': return ReverseCrash(seconds);
            case 'D': return Drop();
            default: return Boom(seed);
        }
    }

    // Un souffle qui monte dans l'aigu et enfle jusqu'au refrain.
    static SongStereo Riser(double seconds, int seed)
    {
        SongStereo s = new SongStereo(SongDsp.Samples(seconds));
        for (int side = 0; side < 2; side++)
        {
            SongRandom random = new SongRandom(seed * 7 + side);
            SongFilter band = new SongFilter();
            float[] x = side == 0 ? s.L : s.R;
            double phase = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double t = i / (double)x.Length;
                double hz = 350 * Math.Pow(24, t);
                if ((i & 31) == 0) band.SetBandPass(hz, 1.4);
                phase += SongDsp.Hz(52 + 12 * t) * (side == 0 ? 0.997 : 1.003) / SongDsp.Rate;
                double tone = 2 * (phase - Math.Floor(phase)) - 1;
                double fade = SongDsp.Smooth(1.0, 0.985, t);
                x[i] = (float)((band.Process(random.Signed()) * 1.5 + band.Process(tone) * 0.3) * t * t * fade);
            }
        }
        return s;
    }

    static SongStereo ReverseCrash(double seconds)
    {
        SongStereo s = new SongStereo(SongDsp.Samples(seconds));
        float[] left = SongDrumKit.Make(SongDrum.CrashLeft, 1, 2), right = SongDrumKit.Make(SongDrum.CrashRight, 1, 3);
        for (int i = 0; i < s.Length; i++)
        {
            int from = s.Length - 1 - i;
            double t = i / (double)s.Length, swell = Math.Pow(t, 1.6) * SongDsp.Smooth(1.0, 0.99, t);
            if (from < left.Length) s.L[i] = (float)(left[from] * swell);
            if (from < right.Length) s.R[i] = (float)(right[from] * swell);
        }
        return s;
    }

    // Grave qui plonge : le sol se dérobe au début du break.
    static SongStereo Drop()
    {
        float[] x = new float[SongDsp.Samples(1.6)];
        double phase = 0;
        for (int i = 0; i < x.Length; i++)
        {
            double t = i / (double)SongDsp.Rate;
            phase += (31 + 62 * Math.Exp(-t / 0.42)) / SongDsp.Rate;
            x[i] = (float)(SongDsp.Soft(1.6 * Math.Sin(2 * Math.PI * phase)) * SongDsp.Smooth(0, 0.004, t) * Math.Exp(-t / 0.55) * SongDsp.Smooth(1.6, 1.3, t));
        }
        return new SongStereo(x, (float[])x.Clone());
    }

    // Gros impact de cinéma, sous le premier temps d'un refrain.
    static SongStereo Boom(int seed)
    {
        SongStereo s = new SongStereo(SongDsp.Samples(1.4));
        SongRandom random = new SongRandom(seed + 77);
        for (int side = 0; side < 2; side++)
        {
            float[] x = side == 0 ? s.L : s.R;
            SongFilter low = SongFilter.LowPass(420, 0.8);
            double phase = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double t = i / (double)SongDsp.Rate;
                phase += (38 + 70 * Math.Exp(-t / 0.05)) / SongDsp.Rate;
                x[i] = (float)((Math.Sin(2 * Math.PI * phase) * Math.Exp(-t / 0.28) + low.Process(random.Signed()) * 1.6 * Math.Exp(-t / 0.16)) * SongDsp.Smooth(0, 0.002, t) * SongDsp.Smooth(1.4, 1.1, t));
            }
        }
        return s;
    }
}
