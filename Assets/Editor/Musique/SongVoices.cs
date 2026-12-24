using System;

/// <summary>Les deux longs sons du morceau : le cri de metal et la tronçonneuse.</summary>
public static class SongVoices
{
    // ---------- Le cri ----------

    /// <summary>Forme de la bouche : cinq résonances (Hz). C'est leur déplacement qui fait entendre une voix.</summary>
    static readonly double[] MouthI = { 380, 2150, 2850, 3600, 4700 };
    static readonly double[] MouthE = { 680, 1850, 2650, 3600, 4700 };
    static readonly double[] MouthA = { 920, 1420, 2700, 3700, 4800 };
    static readonly double[] MouthO = { 600, 1000, 2500, 3500, 4600 };
    static readonly double[] MouthR = { 520, 1250, 1750, 3300, 4500 };

    static readonly double[] MouthGain = { 1.0, 1.0, 1.05, 0.85, 0.75 };
    static readonly double[] MouthSharpness = { 4.2, 6.0, 7.5, 8.0, 8.0 };

    /// <summary>
    /// Un cri qui dure exactement « seconds ». « words » choisit ce qu'on croit entendre :
    /// 0 = « YEEEAAAH », 1 = « RRRAAAOOOW ».
    /// </summary>
    public static SongStereo Scream(double seconds, int words, int seed)
    {
        SongStereo sum = new SongStereo(SongDsp.Samples(seconds));

        // Trois gosiers superposés : la voix, un grondement une octave plus bas, un sifflement rauque au-dessus.
        sum.Add(Throat(seconds, words, seed, 318, 1.00), 0, 1.0, 0.0);
        sum.Add(Throat(seconds, words, seed + 1, 160, 0.95), 0, 0.75, -0.35);
        sum.Add(Throat(seconds, words, seed + 2, 447, 1.05), 0, 0.50, 0.35);
        return sum;
    }

    static float[] Throat(double seconds, int words, int seed, double pitch, double size)
    {
        SongRandom random = new SongRandom(seed * 31 + 5);
        float[] sound = new float[SongDsp.Samples(seconds)];
        SongFilter[] mouth = new SongFilter[5];
        for (int i = 0; i < 5; i++) mouth[i] = new SongFilter();

        double phase = 0, jitter = 1, strength = 1, drift = 0;
        int cycle = 0;
        SongFilter breath = SongFilter.HighPass(700);

        for (int n = 0; n < sound.Length; n++)
        {
            double t = n / (double)SongDsp.Rate, left = seconds - t;

            if ((n & 31) == 0)
            {
                drift = drift * 0.995 + random.Signed() * 0.0045;
                for (int i = 0; i < 5; i++)
                    mouth[i].SetBandPass(Mouth(words, i, t, seconds) * size, MouthSharpness[i]);
            }

            // La hauteur grimpe à l'attaque, tremble, force encore vers la fin, puis s'effondre.
            double climb = 0.80 + 0.26 * SongDsp.Smooth(0.0, 0.14, t) - 0.06 * SongDsp.Smooth(0.3, 1.2, t) + 0.10 * SongDsp.Smooth(seconds * 0.45, seconds * 0.8, t);
            double fall = 1 - 0.42 * SongDsp.Smooth(0.42, 0.0, left);
            double tremor = 1 + 0.018 * Math.Sin(2 * Math.PI * 6.3 * t + seed) + drift;
            phase += pitch * climb * fall * tremor * jitter / SongDsp.Rate;

            if (phase >= 1)
            {
                // Chaque battement des cordes vocales est irrégulier, et un sur trois est bien plus fort :
                // c'est exactement ce qui distingue un cri saturé d'une voix chantée.
                phase -= 1;
                cycle++;
                jitter = 1 + 0.085 * random.Signed();
                strength = (cycle % 3 == 0 ? 1.0 : 0.62) * random.Range(0.6, 1.0);
            }

            double pulse = strength * (Math.Exp(-phase * 7) - 0.142 * (1 - Math.Exp(-7.0)));
            double air = breath.Process(random.Signed()) * (0.16 + 0.55 * strength * Math.Exp(-phase * 3.2));
            double source = SongDsp.Soft(pulse * 2.6 + air * 1.5);

            double voice = 0;
            for (int i = 0; i < 5; i++) voice += mouth[i].Process(source) * MouthGain[i] * ((i & 1) == 0 ? 1 : -1);

            double force = 0.88 + 0.12 * Math.Sin(2 * Math.PI * 3.1 * t + seed * 2) * SongDsp.Smooth(0.4, 1.0, t);
            double envelope = SongDsp.Smooth(0, 0.012, t) * Math.Pow(SongDsp.Smooth(0, 0.30, left), 0.8);
            sound[n] = (float)((SongDsp.Soft(voice * 3.4) * force + air * 0.10) * envelope);
        }

        SongFilter.HighPass(pitch < 200 ? 120 : 220).Run(sound);
        SongFilter.Peak(3000, 3.5, 0.9).Run(sound);
        SongFilter.LowPass(9500).Run(sound);
        return sound;
    }

    static double Mouth(int words, int i, double t, double seconds)
    {
        double left = seconds - t;

        if (words == 0)
        {
            // « Yeeeaaah »
            double hz = SongDsp.Lerp(MouthI[i], MouthE[i], SongDsp.Smooth(0.03, 0.16, t));
            hz = SongDsp.Lerp(hz, MouthA[i], SongDsp.Smooth(0.30, 0.80, t));
            return SongDsp.Lerp(hz, MouthE[i], 0.5 * SongDsp.Smooth(0.5, 0.0, left));
        }

        // « Rrraaaooow »
        double roll = SongDsp.Lerp(MouthR[i], MouthA[i], SongDsp.Smooth(0.10, 0.32, t));
        return SongDsp.Lerp(roll, MouthO[i], SongDsp.Smooth(seconds * 0.45, seconds - 0.25, t));
    }

    // ---------- La tronçonneuse ----------

    /// <summary>
    /// Une tronçonneuse qui dure exactement « seconds ». Le moteur est accordé en mi pour rester dans la musique,
    /// et il peine à chaque morsure, toutes les « bite » secondes : elle découpe en rythme.
    /// </summary>
    public static SongStereo Chainsaw(double seconds, double bite, int seed)
    {
        float[] left = Engine(seconds, bite, seed), right = Engine(seconds, bite, seed + 1);
        float[] dirtyLeft = (float[])left.Clone(), dirtyRight = (float[])right.Clone();

        // Une partie passe dans un ampli de guitare : le moteur gronde avec le même grain que les riffs.
        SongAmp amp = new SongAmp { Drive = 22, Tight = 90, Push = 3, Smooth = 6000 };
        amp.Run(dirtyLeft);
        amp.Run(dirtyRight);
        dirtyLeft = SongFft.Convolve(dirtyLeft, SongCabinet.MetalImpulse(81));
        dirtyRight = SongFft.Convolve(dirtyRight, SongCabinet.MetalImpulse(82));

        SongStereo sum = new SongStereo(left.Length);
        sum.Add(dirtyLeft, 0, 0.62, -0.7);
        sum.Add(dirtyRight, 0, 0.62, 0.7);
        sum.Add(left, 0, 0.75, -0.35);
        sum.Add(right, 0, 0.75, 0.35);

        for (int n = 0; n < sum.Length; n++)
        {
            double t = n / (double)SongDsp.Rate, end = seconds - t;
            double envelope = SongDsp.Smooth(0, 0.012, t) * Math.Pow(SongDsp.Smooth(0, 0.16, end), 0.7);
            sum.L[n] = (float)(sum.L[n] * envelope);
            sum.R[n] = (float)(sum.R[n] * envelope);
        }

        return sum;
    }

    static float[] Engine(double seconds, double bite, int seed)
    {
        SongRandom random = new SongRandom(seed * 53 + 9);
        float[] sound = new float[SongDsp.Samples(seconds)];
        double full = SongDsp.Hz(52);   // plein régime : mi 3 (165 Hz), environ 9 900 tours par minute

        // Le pot d'échappement et le carter résonnent à des fréquences fixes, quel que soit le régime.
        SongFilter pot = SongFilter.BandPass(430, 1.6), body = SongFilter.BandPass(980, 1.8), blade = SongFilter.BandPass(2300, 2.0), edge = SongFilter.BandPass(4300, 1.6);
        SongFilter dust = SongFilter.BandPass(5200, 0.8);
        double phase = 0, chain = 0, jitter = 1, power = 1, revs = 0.45;

        for (int n = 0; n < sound.Length; n++)
        {
            double t = n / (double)SongDsp.Rate, left = seconds - t;
            double inBite = t / bite - Math.Floor(t / bite);

            // Régime visé : démarrage nerveux, chute à chaque morsure, relance, coup de gaz final.
            double target = 1.0;
            if (t > bite * 0.9) target = 0.80 + 0.22 * SongDsp.Smooth(0.10, 0.75, inBite);
            if (left < 0.45) target = 1.16;
            if (left < 0.13) target = 0.62;
            revs += (target - revs) * (target > revs ? 1.0 / (0.055 * SongDsp.Rate) : 1.0 / (0.030 * SongDsp.Rate));

            double hz = full * revs * jitter;
            phase += hz / SongDsp.Rate;
            chain += hz * 7.0 / SongDsp.Rate;
            if (phase >= 1)
            {
                phase -= 1;
                jitter = 1 + 0.03 * random.Signed();
                power = random.Range(0.62, 1.0);
            }

            // Une explosion par tour, avec son écho dans l'échappement.
            double boom = power * Math.Exp(-phase * 9) + 0.38 * Math.Exp(-((phase + 0.52) % 1.0) * 12) - 0.14;
            double metal = Math.Sin(2 * Math.PI * chain) * 0.10 + Math.Sin(2 * Math.PI * chain * 1.86) * 0.07;
            double chips = dust.Process(random.Signed()) * (0.30 + 0.75 * power * Math.Exp(-phase * 5));

            double x = SongDsp.Soft(boom * 2.4 + metal);
            double y = x * 0.42 + pot.Process(x) * 1.0 + body.Process(x) * 1.15 + blade.Process(x) * 1.2 + edge.Process(x) * 0.9 + chips * 0.55;
            sound[n] = (float)SongDsp.Soft(y * 1.1);
        }

        SongFilter.HighPass(75).Run(sound);
        SongFilter.Peak(165, 7, 0.8).Run(sound);
        return sound;
    }
}
