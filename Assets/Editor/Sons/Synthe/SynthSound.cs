using System;

/// <summary>
/// Un son en cours de fabrication (44,1 kHz, mono ou stéréo). Toutes les fonctions modifient le son et le
/// renvoient, pour enchaîner les étapes comme sur un pédalier :
/// SynthNoise.White(0.2f).LowPass(2000).Fade(0.05f).Drive(4)
/// C'est du C# pur, sans Unity : le même code tourne aussi dans une simple console.
/// </summary>
public class SynthSound
{
    public const int Rate = 44100;

    /// <summary>Les échantillons, un tableau par canal (gauche, droite).</summary>
    public float[][] Channels { get; private set; }

    public int Length => Channels[0].Length;
    public float Seconds => (float)Length / Rate;
    public bool IsStereo => Channels.Length == 2;

    public SynthSound(float seconds, bool stereo = false)
        : this(Math.Max(1, (int)Math.Round(seconds * Rate)), stereo ? 2 : 1)
    {
    }

    public SynthSound(int samples, int channels)
    {
        Channels = new float[channels][];
        for (int c = 0; c < channels; c++)
            Channels[c] = new float[samples];
    }

    public SynthSound(params float[][] channels)
    {
        Channels = channels;
    }

    public SynthSound Copy()
    {
        float[][] copy = new float[Channels.Length][];
        for (int c = 0; c < copy.Length; c++)
            copy[c] = (float[])Channels[c].Clone();
        return new SynthSound(copy);
    }

    // ---------- Mélange ----------

    /// <summary>Ajoute une couche par-dessus. <paramref name="pan"/> : -1 à gauche, 1 à droite.</summary>
    public SynthSound Add(SynthSound layer, float gain = 1f, float at = 0f, float pan = 0f)
    {
        int offset = (int)Math.Round(at * Rate);

        for (int c = 0; c < Channels.Length; c++)
        {
            float side = c == 0 ? -1f : 1f;
            float level = gain * (IsStereo ? Math.Min(1f, 1f + pan * side) : 1f);

            if (layer.IsStereo && !IsStereo)
            {
                Mix(Channels[0], layer.Channels[0], offset, level * 0.6f);
                Mix(Channels[0], layer.Channels[1], offset, level * 0.6f);
            }
            else
            {
                Mix(Channels[c], layer.Channels[layer.IsStereo ? c : 0], offset, level);
            }
        }

        return this;
    }

    // Les derniers instants d'une couche s'effacent toujours en douceur : coupée net, elle ferait un « clic ».
    static void Mix(float[] target, float[] source, int offset, float gain)
    {
        int ramp = Math.Min(Rate / 40, source.Length / 4);
        int from = Math.Max(0, -offset);
        int to = Math.Min(source.Length, target.Length - offset);
        for (int i = from; i < to; i++)
        {
            int left = source.Length - i;
            target[i + offset] += source[i] * (left < ramp ? gain * left / ramp : gain);
        }
    }

    /// <summary>Deux prises différentes, une dans chaque oreille : le mur de guitares du metal.</summary>
    public static SynthSound Wide(SynthSound left, SynthSound right)
    {
        return new SynthSound(left.Channels[0], right.Channels[0]);
    }

    public SynthSound ToMono()
    {
        if (IsStereo)
        {
            float[] mono = new float[Length];
            for (int i = 0; i < mono.Length; i++)
                mono[i] = (Channels[0][i] + Channels[1][i]) * 0.5f;
            Channels = new[] { mono };
        }

        return this;
    }

    // ---------- Volume et forme ----------

    public SynthSound Gain(float gain)
    {
        foreach (float[] x in Channels)
            for (int i = 0; i < x.Length; i++)
                x[i] *= gain;
        return this;
    }

    /// <summary>Volume au fil du temps (le temps est en secondes).</summary>
    public SynthSound Shape(Func<float, float> volume)
    {
        for (int i = 0; i < Length; i++)
        {
            float v = volume((float)i / Rate);
            foreach (float[] x in Channels)
                x[i] *= v;
        }

        return this;
    }

    /// <summary>Attaque puis descente naturelle : après <paramref name="decay"/> secondes, il reste 37 % du volume.</summary>
    public SynthSound Fade(float decay, float attack = 0f)
    {
        return Shape(t => SynthCurve.Hit(t, attack, decay));
    }

    /// <summary>Coupe net, comme une porte de bruit : tout s'arrête à cet instant, en <paramref name="release"/> secondes.</summary>
    public SynthSound Gate(float at, float release = 0.02f)
    {
        return Shape(t => 1f - SynthCurve.Smooth((t - at) / release));
    }

    /// <summary>Remplace chaque échantillon par une fonction de sa valeur.</summary>
    public SynthSound Map(Func<float, float> function)
    {
        foreach (float[] x in Channels)
            for (int i = 0; i < x.Length; i++)
                x[i] = function(x[i]);
        return this;
    }

    public SynthSound Reverse()
    {
        foreach (float[] x in Channels)
            Array.Reverse(x);
        return this;
    }

    /// <summary>Crête la plus forte.</summary>
    public float Peak()
    {
        float peak = 0f;
        foreach (float[] x in Channels)
            for (int i = 0; i < x.Length; i++)
                peak = Math.Max(peak, Math.Abs(x[i]));
        return peak;
    }

    /// <summary>Met la crête à cette valeur : pratique pour doser les couches les unes par rapport aux autres.</summary>
    public SynthSound Normalize(float peak = 1f)
    {
        float current = Peak();
        return current > 1e-9f ? Gain(peak / current) : this;
    }

    // ---------- Filtres (fréquences en Hz) ----------

    public SynthSound LowPass(float hz, float q = 0.707f) { return Filter(SynthFilter.Kind.LowPass, hz, q); }
    public SynthSound HighPass(float hz, float q = 0.707f) { return Filter(SynthFilter.Kind.HighPass, hz, q); }
    public SynthSound BandPass(float hz, float q = 1f) { return Filter(SynthFilter.Kind.BandPass, hz, q); }

    /// <summary>Filtre dont la fréquence bouge au fil du temps.</summary>
    public SynthSound LowPass(Func<float, float> hz, float q = 0.707f) { return Filter(SynthFilter.Kind.LowPass, hz, q); }
    public SynthSound HighPass(Func<float, float> hz, float q = 0.707f) { return Filter(SynthFilter.Kind.HighPass, hz, q); }
    public SynthSound BandPass(Func<float, float> hz, float q = 1f) { return Filter(SynthFilter.Kind.BandPass, hz, q); }

    /// <summary>Pente raide (24 dB par octave).</summary>
    public SynthSound LowPassSteep(float hz) { return LowPass(hz, 0.541f).LowPass(hz, 1.307f); }
    public SynthSound HighPassSteep(float hz) { return HighPass(hz, 0.541f).HighPass(hz, 1.307f); }

    /// <summary>Bosse ou creux autour d'une fréquence.</summary>
    public SynthSound Bell(float hz, float db, float q = 1f) { return Filter(SynthFilter.Kind.Bell, hz, q, db); }
    /// <summary>Monte ou baisse tout ce qui est en dessous.</summary>
    public SynthSound LowShelf(float hz, float db) { return Filter(SynthFilter.Kind.LowShelf, hz, 0.707f, db); }
    /// <summary>Monte ou baisse tout ce qui est au-dessus.</summary>
    public SynthSound HighShelf(float hz, float db) { return Filter(SynthFilter.Kind.HighShelf, hz, 0.707f, db); }

    SynthSound Filter(SynthFilter.Kind kind, float hz, float q, float db = 0f)
    {
        foreach (float[] x in Channels)
            new SynthFilter(kind, hz, q, db).Process(x);
        return this;
    }

    SynthSound Filter(SynthFilter.Kind kind, Func<float, float> hz, float q)
    {
        foreach (float[] x in Channels)
            new SynthFilter(kind, hz(0f), q).Process(x, hz);
        return this;
    }

    // ---------- Saturation ----------

    /// <summary>
    /// Distorsion à lampes : <paramref name="gain"/> 2 = chaleur, 10 = crunch, 50 = metal.
    /// <paramref name="bias"/> rend l'onde asymétrique, donc plus riche.
    /// </summary>
    public SynthSound Drive(float gain, float bias = 0f)
    {
        float rest = (float)Math.Tanh(bias);
        foreach (float[] x in Channels)
            SynthOversampler.Process(x, v => (float)Math.Tanh(v * gain + bias) - rest);
        return this;
    }

    /// <summary>Écrase les crêtes au-dessus du seuil : plus de densité, donc plus de volume ressenti.</summary>
    public SynthSound SoftClip(float threshold = 0.7f)
    {
        float room = 1f - threshold;
        foreach (float[] x in Channels)
            SynthOversampler.Process(x, v =>
            {
                float a = Math.Abs(v);
                return a <= threshold ? v : Math.Sign(v) * (threshold + room * (float)Math.Tanh((a - threshold) / room));
            });
        return this;
    }

    // ---------- Espace ----------

    /// <summary>Copie retardée (en secondes), pour épaissir ou élargir.</summary>
    public SynthSound Echo(float delay, float gain)
    {
        int d = Math.Max(1, (int)(delay * Rate));
        foreach (float[] x in Channels)
            for (int i = x.Length - 1; i >= d; i--)
                x[i] += x[i - d] * gain;
        return this;
    }

    /// <summary>Balade le son d'une oreille à l'autre (-1 à 1 au fil du temps). Le son devient stéréo.</summary>
    public SynthSound Pan(Func<float, float> position)
    {
        if (!IsStereo)
            Channels = new[] { Channels[0], (float[])Channels[0].Clone() };

        for (int i = 0; i < Length; i++)
        {
            float p = SynthCurve.Clamp(position((float)i / Rate), -1f, 1f);
            Channels[0][i] *= Math.Min(1f, 1f - p);
            Channels[1][i] *= Math.Min(1f, 1f + p);
        }

        return this;
    }

    /// <summary>
    /// Pièce autour du son. <paramref name="wet"/> : quantité, <paramref name="seconds"/> : durée de la queue,
    /// <paramref name="size"/> : 0,3 = placard, 1 = salle de concert.
    /// </summary>
    public SynthSound Reverb(float wet, float seconds, float size = 0.6f, float brightness = 0.5f, float preDelay = 0.006f)
    {
        float[][] tail = SynthReverb.Render(this, seconds, size, brightness, preDelay);
        for (int c = 0; c < Channels.Length; c++)
            Mix(Channels[c], tail[c], 0, wet);
        return this;
    }

    /// <summary>Recentre le grave : les basses décalées fatiguent au casque.</summary>
    public SynthSound CenterBass(float hz = 140f)
    {
        if (!IsStereo)
            return this;

        float[] side = new float[Length];
        for (int i = 0; i < side.Length; i++)
            side[i] = (Channels[0][i] - Channels[1][i]) * 0.5f;
        new SynthFilter(SynthFilter.Kind.HighPass, hz, 0.707f).Process(side);

        for (int i = 0; i < side.Length; i++)
        {
            float mid = (Channels[0][i] + Channels[1][i]) * 0.5f;
            Channels[0][i] = mid + side[i];
            Channels[1][i] = mid - side[i];
        }

        return this;
    }

    // ---------- Durée ----------

    /// <summary>Garde un morceau du son.</summary>
    public SynthSound Slice(int from, int count)
    {
        for (int c = 0; c < Channels.Length; c++)
        {
            float[] part = new float[count];
            Array.Copy(Channels[c], from, part, 0, Math.Min(count, Channels[c].Length - from));
            Channels[c] = part;
        }

        return this;
    }

    // ---------- Finition ----------

    /// <summary>
    /// Dernière étape de chaque son : enlève la composante continue, densifie, coupe la fin devenue inaudible,
    /// adoucit le tout début et la toute fin (pas de « clic »), et règle la crête à -1 dB.
    /// </summary>
    /// <param name="density">0 = intact, 1 = très compact. Trop compact, un coup perd son claquant.</param>
    public SynthSound Finish(float density = 0.3f, float fadeOut = 0.03f, float fadeIn = 0.0004f)
    {
        HighPass(24f);
        CenterBass();

        if (density > 0f)
            Normalize(1f + density).SoftClip(0.6f);

        TrimEnd(0.005f);
        if (IsNarrow())
            ToMono();

        int start = Math.Max(2, (int)(fadeIn * Rate));
        int end = Math.Min(Length / 2, Math.Max(2, (int)(fadeOut * Rate)));
        foreach (float[] x in Channels)
        {
            for (int i = 0; i < start && i < x.Length; i++)
                x[i] *= SynthCurve.Smooth((float)i / start);
            for (int i = 0; i < end; i++)
                x[x.Length - 1 - i] *= SynthCurve.Smooth((float)i / end);
        }

        return Level(-1f);
    }

    /// <summary>Finition d'une boucle : aucun fondu, puisque la fin s'enchaîne sur le début.</summary>
    public SynthSound FinishLoop()
    {
        return Level(-1f);
    }

    /// <summary>Règle la crête réelle (entre les échantillons compris), en décibels sous le maximum.</summary>
    SynthSound Level(float db)
    {
        float peak = 0f;
        foreach (float[] x in Channels)
            peak = Math.Max(peak, SynthOversampler.TruePeak(x));
        return peak > 1e-9f ? Gain((float)Math.Pow(10, db / 20) / peak) : this;
    }

    // Presque la même chose dans les deux oreilles : une seule piste suffit, et le fichier pèse moitié moins.
    bool IsNarrow()
    {
        if (!IsStereo)
            return false;

        double middle = 0, sides = 0;
        for (int i = 0; i < Length; i++)
        {
            float a = Channels[0][i], b = Channels[1][i];
            middle += (a + b) * (a + b);
            sides += (a - b) * (a - b);
        }

        return sides < middle * 0.02;
    }

    void TrimEnd(float threshold)
    {
        float limit = Peak() * threshold;
        int last = Length - 1;
        while (last > 0)
        {
            bool heard = false;
            foreach (float[] x in Channels)
                heard |= Math.Abs(x[last]) > limit;
            if (heard)
                break;
            last--;
        }

        if (last + 1 < Length)
            Slice(0, Math.Max(64, last + 1));
    }
}
