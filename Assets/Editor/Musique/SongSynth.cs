using System;

/// <summary>Les synthétiseurs de la musique du menu : nappe, basse qui pulse, arpège. Une fonction = une note.</summary>
public static class SongSynth
{
    /// <summary>Nappe large et sombre : plusieurs dents de scie légèrement désaccordées par note.</summary>
    public static SongStereo Pad(double[] notes, double seconds, int seed)
    {
        const double attack = 0.35, release = 0.9;
        const int voices = 3;
        SongStereo s = new SongStereo(SongDsp.Samples(seconds + release));

        for (int side = 0; side < 2; side++)
        {
            float[] x = side == 0 ? s.L : s.R;
            SongRandom random = new SongRandom(seed * 13 + side);

            foreach (double note in notes)
            {
                for (int v = 0; v < voices; v++)
                {
                    double hz = SongDsp.Hz(note + (v - 1) * 0.09 + random.Signed() * 0.03), phase = random.Next();
                    for (int i = 0; i < x.Length; i++) x[i] += (float)Saw(ref phase, hz / SongDsp.Rate);
                }
            }

            // Le filtre s'ouvre et se referme lentement : la nappe respire.
            SongFilter low = new SongFilter(), soft = SongFilter.LowPass(2600);
            for (int i = 0; i < x.Length; i++)
            {
                double t = i / (double)SongDsp.Rate;
                if ((i & 63) == 0) low.SetLowPass(480 + 620 * Math.Sin(Math.PI * Math.Min(1, t / (seconds + release))), 0.8);
                double envelope = SongDsp.Smooth(0, attack, t) * SongDsp.Smooth(seconds + release, seconds, t);
                x[i] = (float)(soft.Process(low.Process(x[i] + 1e-30)) * envelope);
            }
        }

        return s;
    }

    /// <summary>Basse synthétique : attaque ronde, filtre qui se referme aussitôt.</summary>
    public static float[] Bass(double note, double seconds, double strength)
    {
        float[] x = new float[SongDsp.Samples(seconds)];
        SongFilter low = new SongFilter();
        double hz = SongDsp.Hz(note) / SongDsp.Rate, a = 0, b = 0.35, sub = 0;

        for (int i = 0; i < x.Length; i++)
        {
            double t = i / (double)SongDsp.Rate;
            if ((i & 15) == 0) low.SetLowPass(170 + 1500 * strength * Math.Exp(-t / 0.075), 1.6);
            sub += hz;
            double tone = Saw(ref a, hz * 1.003) + Saw(ref b, hz * 0.997);
            double envelope = SongDsp.Smooth(0, 0.004, t) * SongDsp.Smooth(seconds, seconds - 0.03, t) * (0.65 + 0.35 * Math.Exp(-t / 0.12));
            x[i] = (float)(SongDsp.Soft(low.Process(tone) * 0.9 + Math.Sin(2 * Math.PI * sub) * 0.6) * envelope * strength);
        }

        return x;
    }

    /// <summary>Petite note pincée et brillante. « open » (0 à 1) ouvre le filtre.</summary>
    public static float[] Pluck(double note, double open, double strength)
    {
        float[] x = new float[SongDsp.Samples(0.5)];
        SongFilter low = new SongFilter();
        double hz = SongDsp.Hz(note) / SongDsp.Rate, a = 0, b = 0.5;

        for (int i = 0; i < x.Length; i++)
        {
            double t = i / (double)SongDsp.Rate;
            if ((i & 15) == 0) low.SetLowPass(350 + (900 + 2600 * open) * Math.Exp(-t / 0.09), 1.3);
            double square = Saw(ref a, hz * 1.002) - Saw(ref b, hz * 0.998);
            x[i] = (float)(low.Process(square) * SongDsp.Smooth(0, 0.003, t) * Math.Exp(-t / 0.13) * SongDsp.Smooth(0.5, 0.4, t) * strength);
        }

        return x;
    }

    /// <summary>Dent de scie dont l'angle est adouci, pour ne pas créer de sifflements parasites.</summary>
    static double Saw(ref double phase, double step)
    {
        phase += step;
        if (phase >= 1) phase -= 1;
        double y = 2 * phase - 1;

        if (phase < step) { double t = phase / step; y -= t + t - t * t - 1; }
        else if (phase > 1 - step) { double t = (phase - 1) / step; y -= t * t + t + t + 1; }
        return y;
    }
}
