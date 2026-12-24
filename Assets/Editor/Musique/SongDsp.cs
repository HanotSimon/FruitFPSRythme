using System;

/// <summary>
/// Constantes et petites fonctions communes à tout le moteur audio de la musique.
/// Ce moteur est en C# pur (aucune dépendance à Unity) : on peut aussi le lancer dans un petit programme à part.
/// </summary>
public static class SongDsp
{
    public const int Rate = 44100;

    public static double Gain(double db) { return Math.Pow(10.0, db / 20.0); }
    public static double Db(double gain) { return 20.0 * Math.Log10(Math.Max(gain, 1e-9)); }

    /// <summary>Fréquence d'une note MIDI (69 = la 440 Hz, 40 = mi grave de la guitare).</summary>
    public static double Hz(double midi) { return 440.0 * Math.Pow(2.0, (midi - 69.0) / 12.0); }

    public static int Samples(double seconds) { return (int)Math.Round(seconds * Rate); }

    /// <summary>Saturation douce : la même courbe que tanh, mais bien plus rapide à calculer.</summary>
    public static double Soft(double x)
    {
        if (x >= 3.0) return 1.0;
        if (x <= -3.0) return -1.0;
        double x2 = x * x;
        return x * (27.0 + x2) / (27.0 + 9.0 * x2);
    }

    /// <summary>Transition douce de 0 à 1 quand x va de a à b.</summary>
    public static double Smooth(double a, double b, double x)
    {
        double t = Math.Max(0.0, Math.Min(1.0, (x - a) / (b - a)));
        return t * t * (3.0 - 2.0 * t);
    }

    public static double Lerp(double a, double b, double t) { return a + (b - a) * t; }
}

/// <summary>Hasard reproductible : la même graine donne toujours exactement la même musique.</summary>
public sealed class SongRandom
{
    ulong state;

    public SongRandom(int seed)
    {
        state = (ulong)(uint)seed * 0x9E3779B97F4A7C15UL + 0xD1B54A32D192ED03UL;
        for (int i = 0; i < 4; i++) Next();
    }

    /// <summary>De 0 à 1.</summary>
    public double Next()
    {
        state ^= state >> 12;
        state ^= state << 25;
        state ^= state >> 27;
        return ((state * 0x2545F4914F6CDD1DUL) >> 11) * (1.0 / 9007199254740992.0);
    }

    /// <summary>De -1 à 1 (bruit blanc).</summary>
    public double Signed() { return Next() * 2.0 - 1.0; }

    public double Range(double min, double max) { return min + (max - min) * Next(); }

    /// <summary>Valeur en cloche autour de 0 (écart type 1), pour imiter les imprécisions d'un musicien.</summary>
    public double Bell()
    {
        return Math.Sqrt(-2.0 * Math.Log(1.0 - Next())) * Math.Cos(2.0 * Math.PI * Next());
    }
}

/// <summary>Un son stéréo en mémoire.</summary>
public sealed class SongStereo
{
    public readonly float[] L, R;
    public int Length { get { return L.Length; } }

    public SongStereo(int length)
    {
        L = new float[length];
        R = new float[length];
    }

    public SongStereo(float[] left, float[] right)
    {
        L = left;
        R = right;
    }

    /// <summary>Ajoute un son mono, placé de -1 (gauche) à 1 (droite).</summary>
    public void Add(float[] mono, int at, double gain, double pan = 0.0)
    {
        double angle = (pan + 1.0) * Math.PI / 4.0;
        double left = gain * Math.Cos(angle), right = gain * Math.Sin(angle);

        for (int i = Math.Max(0, -at); i < mono.Length && at + i < L.Length; i++)
        {
            L[at + i] += (float)(mono[i] * left);
            R[at + i] += (float)(mono[i] * right);
        }
    }

    public void Add(SongStereo other, int at, double gain)
    {
        for (int i = Math.Max(0, -at); i < other.Length && at + i < L.Length; i++)
        {
            L[at + i] += (float)(other.L[i] * gain);
            R[at + i] += (float)(other.R[i] * gain);
        }
    }

    public void Scale(double gain)
    {
        for (int i = 0; i < L.Length; i++)
        {
            L[i] = (float)(L[i] * gain);
            R[i] = (float)(R[i] * gain);
        }
    }

    /// <summary>Applique le même réglage de filtre aux deux voies.</summary>
    public SongStereo Filter(Func<SongFilter> filter)
    {
        filter().Run(L);
        filter().Run(R);
        return this;
    }
}

/// <summary>Filtre à deux pôles (formules classiques « RBJ »).</summary>
public sealed class SongFilter
{
    double b0, b1, b2, a1, a2, z1, z2;

    public double Process(double x)
    {
        double y = b0 * x + z1;
        z1 = b1 * x - a1 * y + z2;
        z2 = b2 * x - a2 * y;
        return y;
    }

    public void Run(float[] buffer)
    {
        // Le minuscule décalage évite les nombres « dénormalisés », très lents, pendant les silences.
        for (int i = 0; i < buffer.Length; i++)
            buffer[i] = (float)Process(buffer[i] + 1e-30);
    }

    SongFilter Set(double nb0, double nb1, double nb2, double na0, double na1, double na2)
    {
        b0 = nb0 / na0; b1 = nb1 / na0; b2 = nb2 / na0;
        a1 = na1 / na0; a2 = na2 / na0;
        return this;
    }

    public static SongFilter LowPass(double hz, double q = 0.7071, double rate = SongDsp.Rate)
    {
        return new SongFilter().SetLowPass(hz, q, rate);
    }

    /// <summary>Change la fréquence en route (balayages), sans couper le son.</summary>
    public SongFilter SetLowPass(double hz, double q, double rate = SongDsp.Rate)
    {
        double w = Omega(hz, rate), c = Math.Cos(w), a = Math.Sin(w) / (2 * q);
        return Set((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + a, -2 * c, 1 - a);
    }

    public static SongFilter HighPass(double hz, double q = 0.7071, double rate = SongDsp.Rate)
    {
        double w = Omega(hz, rate), c = Math.Cos(w), a = Math.Sin(w) / (2 * q);
        return new SongFilter().Set((1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + a, -2 * c, 1 - a);
    }

    /// <summary>Ne garde qu'une bande autour de hz (gain 1 au centre).</summary>
    public static SongFilter BandPass(double hz, double q, double rate = SongDsp.Rate)
    {
        return new SongFilter().SetBandPass(hz, q, rate);
    }

    public SongFilter SetBandPass(double hz, double q, double rate = SongDsp.Rate)
    {
        double w = Omega(hz, rate), c = Math.Cos(w), a = Math.Sin(w) / (2 * q);
        return Set(a, 0, -a, 1 + a, -2 * c, 1 - a);
    }

    /// <summary>Bosse (ou creux) de db décibels autour de hz.</summary>
    public static SongFilter Peak(double hz, double db, double q, double rate = SongDsp.Rate)
    {
        double w = Omega(hz, rate), c = Math.Cos(w), a = Math.Sin(w) / (2 * q), g = Math.Pow(10, db / 40);
        return new SongFilter().Set(1 + a * g, -2 * c, 1 - a * g, 1 + a / g, -2 * c, 1 - a / g);
    }

    public static SongFilter LowShelf(double hz, double db, double rate = SongDsp.Rate)
    {
        double w = Omega(hz, rate), c = Math.Cos(w), g = Math.Pow(10, db / 40), a = Math.Sin(w) / 2 * Math.Sqrt(2), s = 2 * Math.Sqrt(g) * a;
        return new SongFilter().Set(g * (g + 1 - (g - 1) * c + s), 2 * g * (g - 1 - (g + 1) * c), g * (g + 1 - (g - 1) * c - s),
            g + 1 + (g - 1) * c + s, -2 * (g - 1 + (g + 1) * c), g + 1 + (g - 1) * c - s);
    }

    public static SongFilter HighShelf(double hz, double db, double rate = SongDsp.Rate)
    {
        double w = Omega(hz, rate), c = Math.Cos(w), g = Math.Pow(10, db / 40), a = Math.Sin(w) / 2 * Math.Sqrt(2), s = 2 * Math.Sqrt(g) * a;
        return new SongFilter().Set(g * (g + 1 + (g - 1) * c + s), -2 * g * (g - 1 + (g + 1) * c), g * (g + 1 + (g - 1) * c - s),
            g + 1 - (g - 1) * c + s, 2 * (g - 1 - (g + 1) * c), g + 1 - (g - 1) * c - s);
    }

    static double Omega(double hz, double rate)
    {
        return 2 * Math.PI * Math.Min(hz, rate * 0.49) / rate;
    }
}

/// <summary>Transformée de Fourier rapide (tailles en puissances de 2).</summary>
public static class SongFft
{
    public static void Forward(double[] re, double[] im) { Transform(re, im, -1); }

    public static void Inverse(double[] re, double[] im)
    {
        Transform(re, im, 1);
        for (int i = 0; i < re.Length; i++) { re[i] /= re.Length; im[i] /= re.Length; }
    }

    static double[] cosines, sines;

    static void Transform(double[] re, double[] im, int sign)
    {
        int n = re.Length;

        if (cosines == null || cosines.Length != n / 2)
        {
            cosines = new double[n / 2];
            sines = new double[n / 2];
            for (int k = 0; k < n / 2; k++)
            {
                cosines[k] = Math.Cos(2 * Math.PI * k / n);
                sines[k] = Math.Sin(2 * Math.PI * k / n);
            }
        }

        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j)
            {
                double t = re[i]; re[i] = re[j]; re[j] = t;
                t = im[i]; im[i] = im[j]; im[j] = t;
            }
        }

        for (int size = 2; size <= n; size <<= 1)
        {
            int half = size / 2, step = n / size;
            for (int start = 0; start < n; start += size)
            {
                for (int k = 0; k < half; k++)
                {
                    int a = start + k, b = a + half;
                    double c = cosines[k * step], s = sign * sines[k * step];
                    double x = re[b] * c - im[b] * s, y = re[b] * s + im[b] * c;
                    re[b] = re[a] - x; im[b] = im[a] - y;
                    re[a] += x; im[a] += y;
                }
            }
        }
    }

    /// <summary>Applique une réponse impulsionnelle (baffle de guitare...) à tout un son.</summary>
    public static float[] Convolve(float[] sound, float[] impulse)
    {
        int size = 4096;
        while (size < impulse.Length * 3) size *= 2;
        int block = size - impulse.Length + 1;

        double[] hr = new double[size], hi = new double[size];
        for (int i = 0; i < impulse.Length; i++) hr[i] = impulse[i];
        Forward(hr, hi);

        float[] result = new float[sound.Length];
        double[] re = new double[size], im = new double[size];

        for (int start = 0; start < sound.Length; start += block)
        {
            Array.Clear(re, 0, size);
            Array.Clear(im, 0, size);
            for (int i = 0; i < block && start + i < sound.Length; i++) re[i] = sound[start + i];

            Forward(re, im);
            for (int k = 0; k < size; k++)
            {
                double x = re[k] * hr[k] - im[k] * hi[k];
                im[k] = re[k] * hi[k] + im[k] * hr[k];
                re[k] = x;
            }
            Inverse(re, im);

            for (int i = 0; i < size && start + i < sound.Length; i++)
                result[start + i] += (float)re[i];
        }

        return result;
    }
}

/// <summary>
/// Fait passer un son dans un traitement qui sature, en calculant 4 fois plus d'échantillons.
/// Sans ça, la distorsion crée des sifflements parasites (« repliement »).
/// </summary>
public static class SongOversampler
{
    public const int Factor = 4;
    const int TapsPerPhase = 20;
    const int Taps = Factor * TapsPerPhase + 1;

    static readonly double[] kernel = MakeKernel();

    static double[] MakeKernel()
    {
        // Passe-bas « sinus cardinal » fenêtré, coupure un peu sous la moitié de la fréquence d'origine.
        double[] h = new double[Taps];
        double sum = 0;
        for (int i = 0; i < Taps; i++)
        {
            double t = i - (Taps - 1) / 2.0, cut = 0.93 / Factor;
            double sinc = Math.Abs(t) < 1e-9 ? 1 : Math.Sin(Math.PI * cut * t) / (Math.PI * cut * t);
            double x = 2.0 * i / (Taps - 1) - 1;
            double window = 0.42 + 0.5 * Math.Cos(Math.PI * x) + 0.08 * Math.Cos(2 * Math.PI * x);
            h[i] = sinc * window;
            sum += h[i];
        }
        for (int i = 0; i < Taps; i++) h[i] /= sum;
        return h;
    }

    /// <summary><paramref name="shape"/> est appelé 4 fois par échantillon, donc à 176 400 Hz.</summary>
    public static void Run(float[] buffer, Func<double, double> shape)
    {
        double[] low = new double[TapsPerPhase + 1];
        double[] high = new double[Taps];
        int lowPos = 0, highPos = 0;
        uint hiss = 1;
        const int delay = (Taps - 1) / Factor; // retard des deux filtres, rattrapé à l'écriture

        for (int n = 0; n < buffer.Length + delay; n++)
        {
            low[lowPos] = n < buffer.Length ? buffer[n] : 0.0;

            for (int phase = 0; phase < Factor; phase++)
            {
                double up = 0;
                for (int k = 0, p = lowPos; phase + k * Factor < Taps; k++)
                {
                    up += kernel[phase + k * Factor] * low[p];
                    if (--p < 0) p = TapsPerPhase;
                }

                // Un souffle inaudible (-300 dB) : sans lui, le silence complet ralentit énormément le calcul.
                hiss = hiss * 1664525 + 1013904223;
                high[highPos] = shape(up * Factor + (hiss * 2.3e-10 - 0.5) * 1e-15);
                if (phase == 0 && n >= delay)
                {
                    double down = 0;
                    int p = highPos;
                    for (int k = 0; k < Taps; k++)
                    {
                        down += kernel[k] * high[p];
                        if (--p < 0) p = Taps - 1;
                    }
                    buffer[n - delay] = (float)down;
                }
                if (++highPos == Taps) highPos = 0;
            }

            if (++lowPos > TapsPerPhase) lowPos = 0;
        }
    }
}
