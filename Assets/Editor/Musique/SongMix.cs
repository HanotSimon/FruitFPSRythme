using System;

/// <summary>Réverbération : huit échos croisés qui se renvoient le son jusqu'à former une salle.</summary>
public sealed class SongReverb
{
    /// <summary>Secondes pour que la salle redevienne silencieuse.</summary>
    public double Seconds = 1.2;
    /// <summary>Secondes avant le retour de la salle : garde l'attaque nette devant.</summary>
    public double PreDelay = 0.012;
    /// <summary>Au-dessus de cette fréquence, la salle absorbe le son.</summary>
    public double Damping = 5500;
    public double LowCut = 250, HighCut = 9500;
    /// <summary>Taille de la salle (1 = normale).</summary>
    public double Size = 1;
    /// <summary>Léger flottement qui évite le son métallique. À 0 pour une boucle parfaite.</summary>
    public double Wander = 1;

    static readonly double[] LineMs = { 29.7, 34.3, 39.1, 43.7, 50.9, 57.7, 64.3, 71.9 };
    static readonly double[] DiffuserMs = { 4.77, 3.59, 12.73, 9.31 };

    /// <summary>Renvoie seulement le son de la salle, à mélanger au son d'origine.</summary>
    public SongStereo Run(SongStereo input)
    {
        const int lines = 8;
        int length = input.Length;
        SongStereo wet = new SongStereo(length);

        float[][] line = new float[lines][];
        double[] gain = new double[lines], memory = new double[lines], read = new double[lines];
        int[] size = new int[lines];
        for (int i = 0; i < lines; i++)
        {
            size[i] = SongDsp.Samples(LineMs[i] * 0.001 * Size);
            line[i] = new float[size[i] + 64];
            gain[i] = Math.Pow(10, -3.0 * size[i] / (Seconds * SongDsp.Rate));
        }

        Allpass[] left = new Allpass[4], right = new Allpass[4];
        for (int i = 0; i < 4; i++)
        {
            left[i] = new Allpass(SongDsp.Samples(DiffuserMs[i] * 0.001), i < 2 ? 0.72 : 0.6);
            right[i] = new Allpass(SongDsp.Samples(DiffuserMs[i] * 0.00109), i < 2 ? 0.72 : 0.6);
        }

        double damp = Math.Exp(-2 * Math.PI * Damping / SongDsp.Rate);
        SongFilter lowL = SongFilter.HighPass(LowCut), lowR = SongFilter.HighPass(LowCut);
        SongFilter highL = SongFilter.LowPass(HighCut), highR = SongFilter.LowPass(HighCut);
        int pre = SongDsp.Samples(PreDelay);

        for (int n = 0; n < length; n++)
        {
            double inL = n >= pre ? input.L[n - pre] : 0, inR = n >= pre ? input.R[n - pre] : 0;
            inL = highL.Process(lowL.Process(inL + 1e-20));
            inR = highR.Process(lowR.Process(inR + 1e-20));
            for (int i = 0; i < 4; i++) { inL = left[i].Process(inL); inR = right[i].Process(inR); }

            double sum = 0;
            for (int i = 0; i < lines; i++)
            {
                int total = line[i].Length;
                double sway = Wander > 0 ? Wander * 9 * (1 + Math.Sin(2 * Math.PI * (0.31 + 0.13 * i) * n / SongDsp.Rate + i)) : 0;
                double at = n + total - size[i] + sway;
                int whole = (int)at;
                double f = at - whole;
                double y = line[i][whole % total] * (1 - f) + line[i][(whole + 1) % total] * f;
                memory[i] = y + (memory[i] - y) * damp;
                read[i] = memory[i] * gain[i];
                sum += read[i];
            }

            sum *= 2.0 / lines;
            for (int i = 0; i < lines; i++)
                line[i][n % line[i].Length] = (float)(read[i] - sum + ((i & 1) == 0 ? inL : inR) * 0.5);

            wet.L[n] = (float)(read[0] - read[2] + read[4] - read[6] + 0.4 * (read[1] - read[5]));
            wet.R[n] = (float)(read[1] - read[3] + read[5] - read[7] + 0.4 * (read[2] - read[4]));
        }

        return wet;
    }

    sealed class Allpass
    {
        readonly double[] buffer;
        readonly double amount;
        int pos;

        public Allpass(int size, double amount)
        {
            buffer = new double[Math.Max(1, size)];
            this.amount = amount;
        }

        public double Process(double x)
        {
            double delayed = buffer[pos], y = delayed - amount * x;
            buffer[pos] = x + amount * y;
            if (++pos == buffer.Length) pos = 0;
            return y;
        }
    }
}

/// <summary>Effets et traitements du mixage.</summary>
public static class SongMix
{
    /// <summary>Écho qui rebondit d'un côté à l'autre. Renvoie seulement les répétitions.</summary>
    public static SongStereo Echo(SongStereo input, double seconds, double feedback, double highCut)
    {
        int delay = SongDsp.Samples(seconds);
        SongStereo wet = new SongStereo(input.Length);
        SongFilter a = SongFilter.LowPass(highCut), b = SongFilter.LowPass(highCut), c = SongFilter.HighPass(220), d = SongFilter.HighPass(220);

        for (int n = delay; n < input.Length; n++)
        {
            wet.L[n] = (float)c.Process(a.Process(input.L[n - delay] * 0.75 + input.R[n - delay] * 0.25 + wet.R[n - delay] * feedback));
            wet.R[n] = (float)d.Process(b.Process(input.R[n - delay] * 0.25 + wet.L[n - delay] * feedback + 1e-30));
        }

        return wet;
    }

    /// <summary>
    /// Compresseur : baisse ce qui dépasse « threshold » (dB). « key » permet de réagir à un autre son,
    /// par exemple baisser la basse quand la grosse caisse frappe.
    /// </summary>
    public static void Compress(SongStereo bus, double threshold, double ratio, double attackMs, double releaseMs, double makeup = 0, SongStereo key = null, double mix = 1)
    {
        SongStereo source = key ?? bus;
        double attack = Math.Exp(-1000.0 / (attackMs * SongDsp.Rate)), release = Math.Exp(-1000.0 / (releaseMs * SongDsp.Rate));
        double level = 0, up = SongDsp.Gain(makeup), slope = 1.0 / ratio - 1.0;

        for (int n = 0; n < bus.Length; n++)
        {
            double x = Math.Max(Math.Abs(source.L[n]), Math.Abs(source.R[n]));
            level = x > level ? x + (level - x) * attack : x + (level - x) * release;

            double over = level > 1e-6 ? 20 * Math.Log10(level) - threshold : -100;
            // Genou doux de 6 dB autour du seuil.
            double reduce = over <= -3 ? 0 : over >= 3 ? over * slope : (over + 3) * (over + 3) / 12 * slope;
            double gain = 1 - mix + mix * Math.Pow(10, reduce / 20) * up;
            bus.L[n] = (float)(bus.L[n] * gain);
            bus.R[n] = (float)(bus.R[n] * gain);
        }
    }

    /// <summary>Saturation douce d'un bus entier (chaleur, densité).</summary>
    public static void Warm(SongStereo bus, double driveDb)
    {
        double drive = SongDsp.Gain(driveDb);
        Warm(bus.L, drive);
        Warm(bus.R, drive);
    }

    static void Warm(float[] x, double drive)
    {
        SongOversampler.Run(x, v => SongDsp.Soft(v * drive) / drive);
    }

    // ---------- Volume perçu ----------

    /// <summary>Volume perçu en LUFS (norme des plateformes de musique), en ignorant les silences.</summary>
    public static double Loudness(SongStereo s, int from = 0, int to = -1)
    {
        if (to < 0) to = s.Length;
        int window = SongDsp.Samples(0.4), hop = window / 4, count = Math.Max(0, (to - from) / hop);
        double[] energy = new double[count + 1];

        foreach (float[] side in new[] { s.L, s.R })
        {
            // Les deux filtres de la norme : l'oreille entend mieux l'aigu et presque pas l'extrême grave.
            SongFilter shelf = SongFilter.HighShelf(1500, 4.0), cut = SongFilter.HighPass(38, 0.5);
            for (int i = from; i < to; i++)
            {
                double y = cut.Process(shelf.Process(side[i] + 1e-30));
                energy[Math.Min(count, (i - from) / hop)] += y * y;
            }
        }

        double[] blocks = new double[Math.Max(1, count - 3)];
        for (int b = 0; b < blocks.Length; b++)
        {
            for (int k = 0; k < 4 && b + k < energy.Length; k++) blocks[b] += energy[b + k];
            blocks[b] /= window;
        }

        double first = GatedAverage(blocks, 1.17e-7);
        double average = GatedAverage(blocks, first * 0.1);
        return average > 0 ? -0.691 + 10 * Math.Log10(average) : -120;
    }

    static double GatedAverage(double[] blocks, double gate)
    {
        double sum = 0;
        int count = 0;
        foreach (double b in blocks)
            if (b > gate) { sum += b; count++; }
        return count > 0 ? sum / count : 0;
    }

    /// <summary>Règle un son à un volume perçu donné (en LUFS) : le mixage se fait ainsi « aux chiffres ».</summary>
    public static SongStereo SetLoudness(SongStereo s, double lufs)
    {
        s.Scale(SongDsp.Gain(lufs - Loudness(s)));
        return s;
    }

    // ---------- Mastering ----------

    /// <summary>
    /// Monte le morceau au volume voulu puis retient les crêtes sous « ceiling » (dBFS). Le limiteur regarde
    /// 3 ms en avance : il baisse le son juste avant la crête, sans la déformer.
    /// </summary>
    public static void Master(SongStereo s, double lufs, double ceiling)
    {
        double gain = SongDsp.Gain(lufs - Loudness(s));
        float[] left = (float[])s.L.Clone(), right = (float[])s.R.Clone();

        // Limiter fait perdre un peu de volume : on recommence avec un peu plus de gain jusqu'à tomber juste.
        for (int pass = 0; pass < 4; pass++)
        {
            for (int i = 0; i < s.Length; i++)
            {
                s.L[i] = (float)Knee(left[i] * gain);
                s.R[i] = (float)Knee(right[i] * gain);
            }

            Limit(s, SongDsp.Gain(ceiling));
            double miss = lufs - Loudness(s);
            if (Math.Abs(miss) < 0.05) break;
            gain *= SongDsp.Gain(miss);
        }
    }

    // Arrondit le sommet des crêtes les plus fortes avant le limiteur.
    static double Knee(double x)
    {
        const double start = 0.75;
        double a = Math.Abs(x);
        if (a <= start) return x;
        return Math.Sign(x) * (start + 0.6 * SongDsp.Soft((a - start) / 0.6));
    }

    static void Limit(SongStereo s, double ceiling)
    {
        int length = s.Length, ahead = SongDsp.Samples(0.003);
        float[] need = new float[length];

        // Gain nécessaire à chaque instant, en tenant compte des crêtes entre deux échantillons.
        for (int i = 0; i < length; i++)
        {
            double peak = Math.Max(Between(s.L, i), Between(s.R, i));
            need[i] = (float)(peak > ceiling ? ceiling / peak : 1.0);
        }

        // Le plus petit gain des 3 ms à venir, puis une remontée lente, puis une moyenne glissante :
        // le résultat ne dépasse jamais le plafond et ne fait aucun à-coup.
        float[] low = new float[length];
        int[] queue = new int[ahead + 2];
        int head = 0, tail = 0;
        for (int i = length - 1; i >= 0; i--)
        {
            while (tail != head && need[queue[(tail + queue.Length - 1) % queue.Length]] >= need[i]) tail = (tail + queue.Length - 1) % queue.Length;
            queue[tail] = i;
            tail = (tail + 1) % queue.Length;
            while (queue[head] > i + ahead) head = (head + 1) % queue.Length;
            low[i] = need[queue[head]];
        }

        double release = Math.Exp(-1.0 / (0.09 * SongDsp.Rate)), current = 1;
        for (int i = 0; i < length; i++)
        {
            current = Math.Min(low[i], 1 + (current - 1) * release);
            low[i] = (float)current;
        }

        double sum = ahead + 1;
        for (int i = 0; i < length; i++)
        {
            sum += low[i] - (i > ahead ? low[i - ahead - 1] : 1f);
            double gain = sum / (ahead + 1);
            s.L[i] = (float)(s.L[i] * gain);
            s.R[i] = (float)(s.R[i] * gain);
        }
    }

    // Crête estimée autour d'un échantillon, y compris entre lui et le suivant.
    static double Between(float[] x, int i)
    {
        double here = Math.Abs(x[i]);
        if (i < 2 || i + 3 >= x.Length) return here;
        double middle = (x[i] + x[i + 1]) * 0.6114 - (x[i - 1] + x[i + 2]) * 0.1395 + (x[i - 2] + x[i + 3]) * 0.0281;
        return Math.Max(here, Math.Abs(middle));
    }
}
