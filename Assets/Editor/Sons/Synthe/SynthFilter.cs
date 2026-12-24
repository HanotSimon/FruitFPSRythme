using System;

/// <summary>
/// Filtre du second ordre, stable même quand sa fréquence bouge vite (structure « à variables d'état »).
/// Une seule formule pour tout : passe-bas, passe-haut, passe-bande, cloche et plateaux.
/// </summary>
public class SynthFilter
{
    public enum Kind { LowPass, HighPass, BandPass, Bell, LowShelf, HighShelf }

    readonly Kind kind;
    readonly float q;
    readonly double amplitude;

    double a1, a2, a3;      // coefficients
    double m0, m1, m2;      // dosage des trois sorties
    double state1, state2;

    public SynthFilter(Kind kind, float hz, float q = 0.707f, float db = 0f)
    {
        this.kind = kind;
        this.q = q;
        amplitude = Math.Pow(10, db / 40);
        SetFrequency(hz);
    }

    public void SetFrequency(float hz)
    {
        double limited = Math.Max(10, Math.Min(hz, SynthSound.Rate * 0.46));
        double g = Math.Tan(Math.PI * limited / SynthSound.Rate);
        double k = 1.0 / q;

        switch (kind)
        {
            case Kind.LowPass: m0 = 0; m1 = 0; m2 = 1; break;
            case Kind.HighPass: m0 = 1; m1 = -k; m2 = -1; break;
            case Kind.BandPass: m0 = 0; m1 = k; m2 = 0; break;
            case Kind.Bell:
                k = 1.0 / (q * amplitude);
                m0 = 1; m1 = k * (amplitude * amplitude - 1); m2 = 0;
                break;
            case Kind.LowShelf:
                g /= Math.Sqrt(amplitude);
                m0 = 1; m1 = k * (amplitude - 1); m2 = amplitude * amplitude - 1;
                break;
            case Kind.HighShelf:
                g *= Math.Sqrt(amplitude);
                m0 = amplitude * amplitude; m1 = k * (1 - amplitude) * amplitude; m2 = 1 - amplitude * amplitude;
                break;
        }

        a1 = 1 / (1 + g * (g + k));
        a2 = g * a1;
        a3 = g * a2;
    }

    public float Next(float input)
    {
        double v3 = input - state2;
        double v1 = a1 * state1 + a2 * v3;
        double v2 = state2 + a2 * state1 + a3 * v3;
        state1 = 2 * v1 - state1;
        state2 = 2 * v2 - state2;
        return (float)(m0 * input + m1 * v1 + m2 * v2);
    }

    public void Process(float[] x)
    {
        for (int i = 0; i < x.Length; i++)
            x[i] = Next(x[i]);
    }

    public void Process(float[] x, Func<float, float> hz)
    {
        for (int i = 0; i < x.Length; i++)
        {
            // La fréquence est recalculée 5 500 fois par seconde : bien assez pour l'oreille.
            if ((i & 7) == 0)
                SetFrequency(hz((float)i / SynthSound.Rate));
            x[i] = Next(x[i]);
        }
    }
}

/// <summary>
/// Une distorsion crée des harmoniques très aiguës qui, à 44,1 kHz, reviendraient sous forme de sifflements faux.
/// On travaille donc à une fréquence 8 fois plus haute, puis on redescend proprement.
/// </summary>
public static class SynthOversampler
{
    const int Factor = 8;
    const int HalfTaps = 12;                       // portée du filtre, en échantillons de chaque côté
    static readonly float[] Kernel = BuildKernel();

    static float[] BuildKernel()
    {
        // Sinus cardinal fenêtré (Blackman), coupé un peu sous la moitié de la fréquence d'échantillonnage.
        int size = 2 * HalfTaps * Factor + 1;
        float[] kernel = new float[size];
        double sum = 0;
        const double cutoff = 0.93;

        for (int i = 0; i < size; i++)
        {
            double t = (double)(i - HalfTaps * Factor) / Factor;
            double x = Math.PI * t * cutoff;
            double sinc = Math.Abs(x) < 1e-9 ? 1 : Math.Sin(x) / x;
            double phase = Math.PI * i / (size - 1);
            double window = 0.42 - 0.5 * Math.Cos(2 * phase) + 0.08 * Math.Cos(4 * phase);
            kernel[i] = (float)(sinc * window);
            sum += kernel[i];
        }

        for (int i = 0; i < size; i++)
            kernel[i] = (float)(kernel[i] / sum);
        return kernel;
    }

    static float[] Up(float[] x)
    {
        float[] high = new float[x.Length * Factor];
        int center = HalfTaps * Factor;

        for (int i = 0; i < x.Length; i++)
        {
            float v = x[i] * Factor;
            if (v == 0f)
                continue;

            int start = i * Factor - center;
            int from = Math.Max(0, -start);
            int to = Math.Min(Kernel.Length, high.Length - start);
            for (int k = from; k < to; k++)
                high[start + k] += v * Kernel[k];
        }

        return high;
    }

    static void Down(float[] high, float[] x)
    {
        int center = HalfTaps * Factor;
        for (int i = 0; i < x.Length; i++)
        {
            int start = i * Factor - center;
            int from = Math.Max(0, -start);
            int to = Math.Min(Kernel.Length, high.Length - start);
            float sum = 0f;
            for (int k = from; k < to; k++)
                sum += high[start + k] * Kernel[k];
            x[i] = sum;
        }
    }

    /// <summary>Applique une fonction non linéaire sans repliement.</summary>
    public static void Process(float[] x, Func<float, float> function)
    {
        float[] high = Up(x);
        for (int i = 0; i < high.Length; i++)
            high[i] = function(high[i]);
        Down(high, x);
    }

    /// <summary>Fabrique un son directement à haute fréquence (synthèse FM, ondes synchronisées...), puis redescend.</summary>
    public static float[] Render(int samples, Func<double, float> next)
    {
        float[] high = new float[samples * Factor];
        const double step = 1.0 / (SynthSound.Rate * (double)Factor);
        for (int i = 0; i < high.Length; i++)
            high[i] = next(step);
        float[] x = new float[samples];
        Down(high, x);
        return x;
    }

    public static float TruePeak(float[] x)
    {
        float peak = 0f;
        foreach (float v in Up(x))
            peak = Math.Max(peak, Math.Abs(v));
        return peak;
    }
}
