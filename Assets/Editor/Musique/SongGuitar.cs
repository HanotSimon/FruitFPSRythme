using System;
using System.Collections.Generic;

/// <summary>Un coup de médiator : une note ou un accord.</summary>
public sealed class SongStrum
{
    public double Time, Length;
    /// <summary>Notes MIDI, de la corde la plus grave à la plus aiguë.</summary>
    public double[] Notes;
    public bool Muted;
    public double Strength = 1;
}

/// <summary>Joue une liste de coups de médiator sur des cordes modélisées. Le son obtenu est « nu », avant l'ampli.</summary>
public sealed class SongPlayer
{
    public int Seed = 1;
    /// <summary>Imprécision de l'accordage, en centièmes de demi-ton : ce qui élargit deux guitares doublées.</summary>
    public double Detune = 3;
    /// <summary>Imprécision des attaques, en millisecondes.</summary>
    public double Looseness = 1.0;
    /// <summary>Temps entre deux cordes d'un même accord, en millisecondes.</summary>
    public double StrumMs = 2.2;
    public double OpenString = 40;
    public SongPluck Open = SongPluck.Open, Muted = SongPluck.Muted;

    struct Action
    {
        public int At, String;
        public double Midi, Strength;   // Midi <= 0 : étouffer la corde
        public bool Muted;
    }

    public float[] Play(List<SongStrum> strums, int length)
    {
        const int strings = 3;
        SongRandom random = new SongRandom(Seed);
        SongString[] all = new SongString[strings];
        double[] tuning = new double[strings];
        for (int s = 0; s < strings; s++)
        {
            all[s] = new SongString(SongDsp.Hz(OpenString + s * 5));
            tuning[s] = random.Signed() * Detune;
        }

        List<Action> actions = Prepare(strums, strings, tuning, random);
        float[] sound = new float[length];
        int next = 0;

        for (int i = 0; i < length; i++)
        {
            while (next < actions.Count && actions[next].At <= i)
            {
                Action a = actions[next++];
                if (a.Midi <= 0) all[a.String].Mute();
                else all[a.String].Pluck(SongDsp.Hz(a.Midi), a.Strength, a.Muted ? Muted : Open, random);
            }

            double sum = 0;
            for (int s = 0; s < strings; s++) sum += all[s].Next();
            sound[i] = (float)sum;
        }

        return sound;
    }

    // Traduit chaque accord en gestes corde par corde : pincer, étouffer.
    List<Action> Prepare(List<SongStrum> strums, int strings, double[] tuning, SongRandom random)
    {
        List<Action> actions = new List<Action>();

        for (int n = 0; n < strums.Count; n++)
        {
            SongStrum strum = strums[n];
            double start = strum.Time + Math.Abs(random.Bell()) * Looseness * 0.001;

            for (int s = 0; s < strings; s++)
            {
                double at = start + s * StrumMs * 0.001 * (strum.Muted ? 0.35 : 1.0) * random.Range(0.8, 1.2);

                if (s < strum.Notes.Length)
                {
                    actions.Add(new Action
                    {
                        At = SongDsp.Samples(at), String = s, Muted = strum.Muted,
                        Midi = strum.Notes[s] + (tuning[s] + random.Signed() * Detune * 0.5) * 0.01,
                        Strength = strum.Strength * (s == 0 ? 1.0 : 0.85) * random.Range(0.93, 1.0)
                    });
                }
                else
                {
                    actions.Add(new Action { At = SongDsp.Samples(start), String = s });
                }

                // Silence à la fin de la note, sauf si la suivante s'enchaîne.
                double end = strum.Time + strum.Length;
                if (n + 1 >= strums.Count || strums[n + 1].Time > end + 0.005)
                    actions.Add(new Action { At = SongDsp.Samples(end), String = s });
            }
        }

        // Tri stable : deux gestes au même instant gardent leur ordre.
        List<KeyValuePair<int, Action>> sorted = new List<KeyValuePair<int, Action>>();
        for (int i = 0; i < actions.Count; i++) sorted.Add(new KeyValuePair<int, Action>(i, actions[i]));
        sorted.Sort((x, y) => x.Value.At != y.Value.At ? x.Value.At.CompareTo(y.Value.At) : x.Key.CompareTo(y.Key));
        return sorted.ConvertAll(p => p.Value);
    }
}

/// <summary>
/// Ampli à lampes : plusieurs étages qui saturent l'un après l'autre. C'est lui qui transforme
/// une corde pincée en mur de guitares.
/// </summary>
public sealed class SongAmp
{
    /// <summary>Gain avant la saturation, en décibels.</summary>
    public double Drive = 27;
    /// <summary>Coupe le grave avant la saturation : plus haut = plus serré, plus sec.</summary>
    public double Tight = 130;
    /// <summary>Pousse les médiums avant la saturation (pédale « overdrive » devant l'ampli).</summary>
    public double Push = 6;
    /// <summary>Limite l'aigu avant la saturation : plus bas = plus doux.</summary>
    public double Smooth = 5200;

    public void Run(float[] sound)
    {
        const double rate = SongDsp.Rate * SongOversampler.Factor;
        SongFilter tight = SongFilter.HighPass(Tight, 0.7, rate), push = SongFilter.Peak(850, Push, 0.6, rate);
        SongFilter smooth = SongFilter.LowPass(Smooth, 0.8, rate);
        SongFilter block1 = SongFilter.HighPass(28, 0.6, rate), block2 = SongFilter.HighPass(28, 0.6, rate);
        SongFilter mellow1 = SongFilter.LowPass(9000, 0.6, rate), mellow2 = SongFilter.LowPass(8500, 0.6, rate);
        double g1 = SongDsp.Gain(Drive), bias = 0.18, rest = SongDsp.Soft(bias);

        SongOversampler.Run(sound, x =>
        {
            x = smooth.Process(push.Process(tight.Process(x)));
            // 1er étage, légèrement asymétrique comme une vraie lampe.
            x = SongDsp.Soft(x * g1 + bias) - rest;
            x = mellow1.Process(block1.Process(x));
            // 2e étage, puis l'ampli de puissance qui arrondit.
            x = SongDsp.Soft(x * 3.6);
            x = mellow2.Process(block2.Process(x));
            return SongDsp.Soft(x * 1.15);
        });
    }
}

/// <summary>Haut-parleur de guitare capté par un micro, décrit par sa courbe de réponse.</summary>
public static class SongCabinet
{
    // Fréquence (Hz), niveau (dB) : baffle 4x12 fermé, micro au bord du cône.
    static readonly double[,] Metal =
    {
        { 20, -45 }, { 50, -24 }, { 70, -9 }, { 88, 0 }, { 115, 4.5 }, { 160, 3.5 }, { 220, 1 }, { 300, -2.5 },
        { 430, -5.5 }, { 620, -6 }, { 850, -4 }, { 1150, -1.5 }, { 1600, 0.5 }, { 2200, 3.5 }, { 2800, 6 }, { 3400, 6.5 },
        { 4000, 5 }, { 4700, 3 }, { 5400, 1 }, { 6300, -2 }, { 7500, -7 }, { 9000, -14 }, { 12000, -28 }, { 20000, -60 }
    };

    // Baffle plus sombre et plus médium, pour les guitares ajoutées dans les refrains.
    static readonly double[,] Thick =
    {
        { 20, -45 }, { 60, -20 }, { 85, -4 }, { 120, 2.5 }, { 180, 2.5 }, { 280, 0 }, { 450, -1.5 }, { 700, -0.5 },
        { 1000, 1.5 }, { 1500, 3 }, { 2100, 4 }, { 2700, 4 }, { 3300, 2 }, { 4100, -2 }, { 5000, -7 }, { 6500, -16 }, { 9000, -30 }, { 20000, -65 }
    };

    static readonly double[,] Lead =
    {
        { 20, -50 }, { 70, -22 }, { 110, -8 }, { 180, -2 }, { 300, -1 }, { 500, 0 }, { 800, 2 }, { 1300, 4.5 }, { 1900, 5 },
        { 2600, 4.5 }, { 3300, 2.5 }, { 4200, -2 }, { 5200, -9 }, { 6500, -18 }, { 9000, -34 }, { 20000, -70 }
    };

    public static float[] MetalImpulse(int seed) { return Impulse(Metal, seed, 1.6); }
    public static float[] ThickImpulse(int seed) { return Impulse(Thick, seed, 1.6); }
    public static float[] LeadImpulse(int seed) { return Impulse(Lead, seed, 1.2); }

    /// <summary>
    /// Fabrique la réponse impulsionnelle du baffle. « ripple » ajoute les petites irrégularités d'un vrai
    /// haut-parleur (différentes pour chaque graine : deux baffles ne sonnent jamais pareil).
    /// </summary>
    public static float[] Impulse(double[,] curve, int seed, double ripple)
    {
        const int size = 8192, length = 2048;
        SongRandom random = new SongRandom(seed);
        double[] phase = new double[14], speed = new double[14];
        for (int i = 0; i < phase.Length; i++) { phase[i] = random.Range(0, 2 * Math.PI); speed[i] = random.Range(2.0, 15.0); }

        double[] re = new double[size], im = new double[size];
        for (int k = 0; k <= size / 2; k++)
        {
            double hz = Math.Max(10.0, k * (double)SongDsp.Rate / size), octave = Math.Log(hz, 2), wobble = 0;
            for (int i = 0; i < phase.Length; i++) wobble += Math.Sin(octave * speed[i] + phase[i]);
            double db = Read(curve, hz) + wobble / Math.Sqrt(phase.Length) * ripple * SongDsp.Smooth(150, 700, hz);
            re[k] = db / 20.0 * Math.Log(10);
            if (k > 0 && k < size / 2) re[size - k] = re[k];
        }

        // Phase minimale (par le « cepstre ») : toute l'énergie arrive tout de suite, l'attaque reste nette.
        SongFft.Inverse(re, im);
        for (int i = 1; i < size / 2; i++) { re[i] *= 2; re[size - i] = 0; }
        Array.Clear(im, 0, size);
        SongFft.Forward(re, im);
        for (int k = 0; k < size; k++)
        {
            double gain = Math.Exp(re[k]), angle = im[k];
            re[k] = gain * Math.Cos(angle);
            im[k] = gain * Math.Sin(angle);
        }
        SongFft.Inverse(re, im);

        float[] impulse = new float[length];
        for (int i = 0; i < length; i++)
            impulse[i] = (float)(re[i] * (1 - SongDsp.Smooth(length * 0.7, length, i)));
        return impulse;
    }

    static double Read(double[,] curve, double hz)
    {
        int last = curve.GetLength(0) - 1;
        if (hz <= curve[0, 0]) return curve[0, 1];
        for (int i = 1; i <= last; i++)
        {
            if (hz > curve[i, 0]) continue;
            double t = Math.Log(hz / curve[i - 1, 0]) / Math.Log(curve[i, 0] / curve[i - 1, 0]);
            return SongDsp.Lerp(curve[i - 1, 1], curve[i, 1], t * t * (3 - 2 * t));
        }
        return curve[last, 1];
    }
}
