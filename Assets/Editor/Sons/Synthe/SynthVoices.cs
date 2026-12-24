using System;

/// <summary>
/// Ce qui gronde en continu : la voix qui hurle, les flammes, le moteur de tronçonneuse.
/// La voix et le moteur marchent pareil : une suite de battements irréguliers (cordes vocales, explosions du
/// piston) qui fait résonner des tuyaux (la gorge, le pot d'échappement).
/// </summary>
public static class SynthVoices
{
    /// <summary>
    /// Suite de battements. Chaque battement a sa durée et sa force, un peu au hasard : c'est cette irrégularité
    /// qui fait la différence entre un cri et un bourdonnement de synthé.
    /// </summary>
    public class Beats
    {
        /// <summary>Position dans le battement en cours, de 0 à 1, pour chaque échantillon.</summary>
        public float[] phase;
        /// <summary>Force du battement en cours.</summary>
        public float[] level;

        /// <param name="half">Un battement sur deux est plus faible de cette part : le râle grave des cris de metal.</param>
        /// <param name="loop">Le dernier battement finit exactement à la fin : la boucle est parfaite.</param>
        public Beats(int samples, Func<float, float> hz, float jitter, float shimmer, float half, int seed, bool loop)
        {
            phase = new float[samples];
            level = new float[samples];
            SynthRandom random = new SynthRandom(seed);

            // 1. Les durées
            System.Collections.Generic.List<double> periods = new System.Collections.Generic.List<double>();
            double total = 0;
            while (total < samples || (loop && periods.Count % 2 == 1))
            {
                double period = SynthSound.Rate / hz((float)(total / SynthSound.Rate)) * (1 + jitter * random.Bipolar());
                periods.Add(period);
                total += period;
            }

            if (loop)
            {
                double scale = samples / total;
                for (int k = 0; k < periods.Count; k++)
                    periods[k] *= scale;
            }

            // 2. Le remplissage
            double start = 0;
            for (int k = 0; k < periods.Count; k++)
            {
                float force = (1f - shimmer * random.Next()) * (k % 2 == 1 ? 1f - half : 1f);
                double end = k == periods.Count - 1 && loop ? samples : start + periods[k];
                for (int i = (int)Math.Ceiling(start); i < end && i < samples; i++)
                {
                    phase[i] = (float)((i - start) / periods[k]);
                    level[i] = force;
                }

                start = end;
            }
        }
    }

    // Une boucle est fabriquée trois fois de suite, et on garde le tour du milieu : les filtres et la réverbération
    // y ont pris leur régime, donc sa fin s'enchaîne parfaitement sur son début.
    const int Turns = 3;

    static SynthSound Repeat(float[] once, bool loop)
    {
        if (!loop)
            return new SynthSound(once);

        float[] all = new float[once.Length * Turns];
        for (int i = 0; i < all.Length; i++)
            all[i] = once[i % once.Length];
        return new SynthSound(all);
    }

    /// <summary>Garde le tour du milieu d'une boucle.</summary>
    public static SynthSound MiddleTurn(this SynthSound sound)
    {
        int period = sound.Length / Turns;
        return sound.Slice(period, period);
    }

    static SynthSound Noise(int samples, int seed, bool loop, bool pink = false)
    {
        return SynthNoise.Repeating(samples, loop ? Turns : 1, seed, pink);
    }

    // ---------- Voix ----------

    /// <summary>
    /// Cri guttural. <paramref name="open"/> va de 0 (bouche fermée, « ou ») à 1 (grande ouverte, « aaah »).
    /// Pour une boucle, toutes les courbes doivent se répéter avec la même période que le son.
    /// </summary>
    public static SynthSound Growl(int samples, Func<float, float> hz, Func<float, float> open, int seed, bool loop)
    {
        Beats beats = new Beats(samples, hz, 0.055f, 0.4f, 0.38f, seed, loop);
        SynthRandom random = new SynthRandom(seed + 1);
        float[] source = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float p = beats.phase[i];
            // Les cordes vocales s'ouvrent doucement et claquent en se refermant...
            float flow = p < 0.42f ? 0.5f * (1f - (float)Math.Cos(Math.PI * p / 0.42f)) : p < 0.6f ? (float)Math.Cos(Math.PI * 0.5f * (p - 0.42f) / 0.18f) : 0f;
            float slap = p < 0.42f ? (float)Math.Sin(Math.PI * p / 0.42f) * 0.42f : p < 0.6f ? -(float)Math.Sin(Math.PI * 0.5f * (p - 0.42f) / 0.18f) * 1.35f : 0f;
            // ... et l'air passe en force entre les deux : c'est le râle.
            float air = random.Bipolar() * (0.16f + 0.84f * flow);
            source[i] = beats.level[i] * (slap * 0.95f + air * 0.55f);
        }

        SynthSound throat = Repeat(source, loop).HighShelf(1500f, 3f);

        // Les résonances de la gorge et de la bouche (formants)
        SynthSound voice = new SynthSound(throat.Length, 1);
        Mouth(voice, throat, open, 390f, 760f, 3.6f, 1f);
        Mouth(voice, throat, open, 820f, 1300f, 4.4f, 1f);
        Mouth(voice, throat, open, 2150f, 2650f, 5f, 0.5f);
        Mouth(voice, throat, open, 3200f, 3600f, 5f, 0.3f);
        Mouth(voice, throat, open, 4300f, 4700f, 4.5f, 0.15f);

        return voice.Add(throat, 0.05f).Normalize()
            .Drive(6f, 0.18f).HighPass(105f).Bell(2600f, 2.5f, 0.9f).LowPass(7000f)
            .Normalize(2.4f).SoftClip(0.4f).Normalize();
    }

    static void Mouth(SynthSound voice, SynthSound throat, Func<float, float> open, float closedHz, float openHz, float q, float gain)
    {
        voice.Add(throat.Copy().BandPass(t => SynthCurve.Lerp(closedHz, openHz, open(t)), q), gain);
    }

    // ---------- Flammes ----------

    /// <summary>Lance-flammes : un grondement qui bat, un souffle aigu, des crépitements.</summary>
    /// <param name="bright">Ouverture au fil du temps : 1 = plein jet, 0 = étouffé.</param>
    public static SynthSound Flames(int samples, Func<float, float> bright, int seed, bool loop)
    {
        float period = (float)samples / SynthSound.Rate;
        Func<float, float> roll = SynthCurve.Wobble(period, Math.Max(4, (int)(period * 13f)), seed + 1);
        Func<float, float> flutter = SynthCurve.Wobble(period, Math.Max(4, (int)(period * 37f)), seed + 2);

        SynthSound roar = Noise(samples, seed + 3, loop, true)
            .BandPass(t => 190f + 260f * bright(t) + 60f * roll(t), 0.55f)
            .Shape(t => 0.68f + 0.32f * roll(t)).Normalize();
        SynthSound hiss = Noise(samples, seed + 4, loop)
            .HighPass(1900f).LowPass(t => 1500f + 6500f * bright(t))
            .Shape(t => 0.62f + 0.26f * flutter(t) + 0.12f * roll(t)).Normalize();

        SynthSound sparks = SynthNoise.Crackle(period, t => 85f, seed + 5);
        float[] once = sparks.Channels[0];
        for (int i = 0; i < 200 && loop; i++)
            once[once.Length - 1 - i] = 0f;
        sparks = Repeat(once, loop).BandPass(2600f, 0.7f).Normalize();

        // Un creux dans le médium : c'est la place de la voix.
        return roar.Add(hiss, 0.42f).Add(sparks, 0.3f).Drive(2.2f).Bell(950f, -9f, 0.7f).Normalize();
    }

    // ---------- Moteur ----------

    /// <summary>Moteur deux-temps : une explosion par tour, le pot d'échappement qui résonne, la chaîne qui grince.</summary>
    /// <param name="load">Effort au fil du temps, de 0 à 1 : plus de chaîne et de saturation.</param>
    public static SynthSound Engine(int samples, Func<float, float> hz, Func<float, float> load, float misfire, int seed, bool loop)
    {
        Beats beats = new Beats(samples, hz, 0.022f, 0.3f + misfire, 0.3f, seed, loop);
        SynthRandom random = new SynthRandom(seed + 1);
        float[] bangs = new float[samples];
        float[] teeth = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float p = beats.phase[i];
            float t = (float)i / SynthSound.Rate;
            // L'explosion pousse les gaz d'un coup, puis aspire
            float bang = (float)(Math.Exp(-p * 7f) - 0.45 * Math.Exp(-p * 2.6f));
            bangs[i] = beats.level[i] * (bang + 0.7f * random.Bipolar() * (float)Math.Exp(-p * 9f));
            // Les maillons accrochent quatre fois par tour
            float link = p * 4f - (int)(p * 4f);
            teeth[i] = random.Bipolar() * (0.25f + 0.75f * (float)Math.Exp(-link * 5f)) * (0.35f + 0.65f * load(t));
        }

        SynthSound raw = Repeat(bangs, loop);
        SynthSound pipe = new SynthSound(raw.Length, 1)
            .Add(raw.Copy().BandPass(230f, 1.4f), 0.32f)
            .Add(raw.Copy().BandPass(560f, 2.2f), 0.9f)
            .Add(raw.Copy().BandPass(1250f, 2.4f), 1.5f)
            .Add(raw.Copy().BandPass(2500f, 2.2f), 1.7f)
            .Normalize().Drive(7f, 0.3f)
            .HighPass(110f).Bell(170f, -4f, 1f).LowPass(6500f).Normalize();
        SynthSound chain = Repeat(teeth, loop).BandPass(4300f, 0.9f).Normalize();

        return pipe.Add(chain, 0.3f).Drive(1.5f).Normalize();
    }
}
