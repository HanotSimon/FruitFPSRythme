using System;

/// <summary>
/// La guitare électrique : des cordes simulées (algorithme de Karplus-Strong : une vibration qui tourne en rond
/// et s'use un peu à chaque tour), un ampli saturé et son baffle.
/// </summary>
public static class SynthGuitar
{
    /// <summary>
    /// Une corde pincée, telle qu'elle sort du micro (son clair).
    /// </summary>
    /// <param name="hz">Hauteur au fil du temps : la faire bouger donne un glissé.</param>
    /// <param name="ring">Durée de la résonance, en secondes (courte = étouffée avec la paume).</param>
    /// <param name="bright">0,3 = étouffée et sourde, 0,95 = corde neuve.</param>
    /// <param name="pick">Endroit du médiator sur la corde (0,08 = près du chevalet, mordant).</param>
    public static SynthSound String(float seconds, Func<float, float> hz, float ring, float bright, int seed, float pick = 0.12f)
    {
        SynthSound sound = new SynthSound(seconds);
        float[] y = sound.Channels[0];
        SynthRandom random = new SynthRandom(seed);

        const int size = 8192;
        float[] line = new float[size];

        float first = hz(0f);
        int period = Math.Max(4, (int)(SynthSound.Rate / first));
        float[] pluck = Pluck(period, Math.Max(1, (int)(period * pick)), random);

        float open = SynthCurve.Clamp(bright, 0.05f, 0.999f);
        float state = 0f, gain = 1f;
        double delay = period, target = period;

        for (int i = 0; i < y.Length; i++)
        {
            if ((i & 15) == 0)
            {
                float f = Math.Max(12f, hz((float)i / SynthSound.Rate));
                // Le filtre de la corde retarde déjà un peu le son : on le retire pour rester juste.
                target = SynthSound.Rate / f - (1f - open) / open;
                if (i == 0)
                    delay = target;
                gain = (float)Math.Pow(10, -3.0 / (Math.Max(0.02f, ring) * f));
            }

            delay += (target - delay) * 0.06;

            float v = Read(line, i, Math.Max(2.0, Math.Min(delay, size - 8)));
            state += (v - state) * open;
            float next = state * gain + (i < pluck.Length ? pluck[i] : 0f);
            line[i & (size - 1)] = next;
            y[i] = next;
        }

        return sound.HighPass(35f).Normalize();
    }

    // Le coup de médiator : une impulsion et un peu de frottement, avec son reflet sur le chevalet.
    static float[] Pluck(int period, int pick, SynthRandom random)
    {
        float[] raw = new float[period + pick + 1];
        for (int i = 0; i < period; i++)
        {
            float v = random.Bipolar() * 0.16f;
            if (i < 3)
                v += 1f;
            raw[i] += v;
            raw[i + pick] -= v;
        }

        float state = 0f, mean = 0f;
        for (int i = 0; i < raw.Length; i++)
        {
            state += (raw[i] - state) * 0.16f;
            raw[i] = state;
            mean += state / raw.Length;
        }

        for (int i = 0; i < raw.Length; i++)
            raw[i] -= mean;
        return raw;
    }

    // Lecture entre deux échantillons (courbe d'Hermite), pour une hauteur exacte.
    static float Read(float[] line, int now, double delay)
    {
        int mask = line.Length - 1;
        double position = now - delay;
        int i = (int)Math.Floor(position);
        float f = (float)(position - i);
        float a = line[(i - 1) & mask], b = line[i & mask], c = line[(i + 1) & mask], d = line[(i + 2) & mask];
        float c1 = 0.5f * (c - a);
        float c2 = a - 2.5f * b + 2f * c - 0.5f * d;
        float c3 = 0.5f * (d - a) + 1.5f * (b - c);
        return ((c3 * f + c2) * f + c1) * f + b;
    }

    /// <summary>Plusieurs cordes grattées ensemble (son clair, avant l'ampli).</summary>
    public static SynthSound Strum(float seconds, float[] notes, float ring, float bright, int seed, float strum = 0.004f, Func<float, float> bend = null)
    {
        SynthSound chord = new SynthSound(seconds);
        for (int i = 0; i < notes.Length; i++)
        {
            float note = notes[i];
            SynthSound one = String(seconds, bend == null ? (Func<float, float>)(t => note) : t => note * bend(t), ring, bright, seed * 31 + i * 7);
            chord.Add(one, i == 0 ? 1f : 0.85f, strum * i);
        }

        return chord;
    }

    /// <summary>
    /// Accord de puissance saturé (fondamentale, quinte, octave) : LE son du metal.
    /// </summary>
    /// <param name="mute">0 = laissé sonner, 1 = étouffé avec la paume (« djent »).</param>
    /// <param name="wide">Deux guitares différentes, une par oreille.</param>
    public static SynthSound PowerChord(float seconds, float root, float mute, int seed, bool wide = true, float gain = 40f, Func<float, float> bend = null)
    {
        SynthSound left = OneChord(seconds, root * SynthCurve.Semitones(-0.05f), mute, seed, gain, bend);
        return wide
            ? SynthSound.Wide(left, OneChord(seconds, root * SynthCurve.Semitones(0.05f), mute, seed + 97, gain, bend))
            : left;
    }

    static SynthSound OneChord(float seconds, float root, float mute, int seed, float gain, Func<float, float> bend)
    {
        float ring = SynthCurve.Lerp(4f, 0.22f, mute);
        float bright = SynthCurve.Lerp(0.93f, 0.42f, mute);
        float[] notes = { root, root * 1.4983f, root * 2f };

        // L'ampli écrase les nuances : on redonne au coup son relief, d'autant plus bref qu'il est étouffé.
        // Puis la main se pose doucement sur les cordes : la note ne s'arrête jamais net.
        float decay = SynthCurve.Glide(mute, 0.9f, 0.05f, 1f);
        return Strum(seconds, notes, ring, bright, seed, 0.0025f, bend).Amp(gain).Fade(decay)
            .Shape(t => 1f - SynthCurve.Smooth((t / seconds - 0.55f) / 0.45f)).Normalize();
    }

    /// <summary>
    /// Ampli à fond et baffle 4x12 : le grave est resserré avant la saturation (sinon ça bave),
    /// et le haut-parleur coupe tout ce qui siffle au-dessus de 5 kHz.
    /// </summary>
    public static SynthSound Amp(this SynthSound sound, float gain = 40f, float presence = 3f)
    {
        return sound.Normalize()
            .HighPass(90f).Bell(800f, 5f, 0.6f)
            .Drive(gain, 0.22f).HighPass(62f).LowPass(6500f)
            .Drive(2.6f, 0.08f)
            .Cabinet(presence);
    }

    public static SynthSound Cabinet(this SynthSound sound, float presence = 3f)
    {
        return sound
            .HighPass(72f, 0.9f).Bell(120f, 6f, 1.1f).Bell(400f, -2f, 0.9f)
            .Bell(2500f, presence, 0.9f).LowPassSteep(5000f)
            .Echo(0.00037f, 0.28f);     // reflet sur le bord du baffle
    }

    /// <summary>
    /// Harmonique artificielle (« pinch harmonic ») : la guitare qui crie. Le vibrato large est la signature du metal.
    /// </summary>
    public static SynthSound Squeal(float seconds, float hz, int seed, float vibrato = 0.45f, float bendFrom = -1.2f, float gain = 9f)
    {
        SynthRandom random = new SynthRandom(seed);
        float rate = random.Range(5.6f, 6.6f);
        float phase = random.Next();

        Func<float, float> pitch = t =>
        {
            float bend = bendFrom * SynthCurve.Decay(t, 0.022f);
            float shake = vibrato * SynthCurve.Smooth((t - 0.07f) / 0.16f) * SynthCurve.Sin(rate * t + phase);
            return hz * SynthCurve.Semitones(bend + shake);
        };

        // Les harmoniques se relaient au fil du temps : c'est ce qui donne ce « wiii » presque vocal.
        SynthSound tone = new SynthSound(seconds);
        float[] levels = { 1f, 0.75f, 0.5f, 0.34f, 0.2f };
        for (int h = 0; h < levels.Length; h++)
        {
            int harmonic = h + 1;
            float speed = random.Range(1.2f, 3.4f), offset = random.Next(), level = levels[h];
            tone.Add(SynthTone.Sine(seconds, t => pitch(t) * harmonic, random.Next())
                .Shape(t => level * (0.72f + 0.28f * SynthCurve.Sin(speed * t + offset))));
        }

        // La corde grave gronde encore un peu dessous, et le médiator gratte à l'attaque.
        SynthSound low = String(seconds, t => hz / 8f, 0.6f, 0.8f, seed + 5);
        SynthSound scratch = SynthNoise.White(seconds, seed + 9).BandPass(3200f, 1.2f).Fade(0.008f).Normalize(0.8f);
        SynthSound breath = SynthNoise.White(seconds, seed + 15).BandPass(t => pitch(t) * 1.5f, 1.5f).Normalize(0.12f);

        // Un filtre qui s'ouvre lentement, comme une bouche : « ouiii ».
        SynthSound cry = tone.Normalize().Add(low, 0.55f).Add(scratch).Add(breath)
            .Drive(gain, 0.2f).HighPass(330f, 0.8f);
        SynthSound mouth = cry.Copy().BandPass(t => SynthCurve.Glide(t, hz * 1.1f, hz * 2.4f, seconds * 0.45f), 2.2f);
        return cry.Gain(0.55f).Add(mouth, 0.9f).LowPass(6800f).LowPass(7800f)
            .Echo(0.00031f, 0.22f);
    }

    /// <summary>Glissé : la main court sur le manche, avec le frottement des doigts sur la corde filée.</summary>
    public static SynthSound Slide(float seconds, float from, float to, float slideTime, int seed, float gain = 30f)
    {
        Func<float, float> pitch = t => SynthCurve.Glide(t - 0.01f, from, to, slideTime);
        SynthSound strings = new SynthSound(seconds)
            .Add(String(seconds, pitch, 2.5f, 0.92f, seed))
            .Add(String(seconds, t => pitch(t) * 1.4983f, 2.5f, 0.92f, seed + 3), 0.8f);

        // Le frottement monte avec la main : chaque spire de la corde fait un petit choc.
        SynthSound scrape = SynthNoise.White(seconds, seed + 11)
            .BandPass(t => SynthCurve.Glide(t, 1400f, 1400f * to / from, slideTime), 2.5f)
            .Shape(t => 1f - SynthCurve.Smooth((t - slideTime * 0.85f) / 0.03f))
            .Normalize(0.35f);

        return strings.Add(scrape).Amp(gain);
    }
}
