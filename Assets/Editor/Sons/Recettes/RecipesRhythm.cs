using static SynthNotes;

// Rythme, partie, victoire et défaite.
public static partial class SoundRecipes
{
    // ---------- Pendant la partie ----------

    // Une corde étouffée qui retombe d'une tierce : triste, mais douce, car on l'entend souvent.
    static SynthSound BeatMiss(int v)
    {
        float[] from = { G3, D4, B3 };
        float[] to = { E3, B3, G3 };

        SynthSound note = SynthGuitar.String(0.4f, t => SynthCurve.Glide(t - 0.04f, from[v], to[v], 0.09f), 0.32f, 0.35f, 1400 + v, 0.3f)
            .Drive(1.5f, 0.1f).LowPass(1500f).Normalize();

        return new SynthSound(0.5f, true)
            .Add(note, 1f)
            .Add(SynthDrums.Kick(0.15f, 130f, 75f, 0.012f, 0.025f, 0f), 0.4f)
            .Reverb(0.08f, 0.4f, 0.5f, 0.3f)
            .Finish(0.15f);
    }

    // « Tk » : la porte est fermée.
    static SynthSound Refused(int v)
    {
        return new SynthSound(0.12f, true)
            .Add(SynthTone.Sine(0.08f, t => SynthCurve.Drop(t, 260f, 150f, 0.006f)).Fade(0.013f, 0.001f), 1f)
            .Add(SynthNoise.White(0.04f, 1410 + v).BandPass(820f + 90f * v, 1.1f).Fade(0.005f).Normalize(), 0.65f)
            .Finish(0.1f, 0.02f);
    }

    static SynthSound LeadNote(float seconds, float hz, int seed)
    {
        return SynthGuitar.String(seconds, t => hz, 2f, 0.93f, seed).Amp(16f, 4f).Fade(0.22f).Normalize();
    }

    // Trois notes de guitare qui grimpent.
    static SynthSound ComboUp(int v)
    {
        float[] notes = { E5, G5, B5 };
        SynthSound sound = new SynthSound(1.1f, true);
        for (int i = 0; i < 3; i++)
        {
            float length = i < 2 ? 0.05f : 0.2f;
            sound.Add(LeadNote(0.7f, notes[i], 1420 + i).Gate(length, i < 2 ? 0.02f : 0.18f), 0.7f, 0.06f * i, (i - 1) * 0.25f);
        }

        return sound
            .Add(SynthTone.Chime(0.9f, B6, 0.16f), 0.22f, 0.125f)
            .Reverb(0.16f, 0.8f, 0.8f, 0.7f)
            .Finish(0.35f);
    }

    // Le compte-tours grimpe : ça accélère.
    static SynthSound MultiplierUp(int v)
    {
        const float time = 0.16f;
        SynthSound rise = SynthTone.Sync(0.4f, t => SynthCurve.Glide(t, A3, A4, time), t => 2f + 3f * SynthCurve.Smooth(t / time))
            .Shape(t => (0.35f + 0.65f * SynthCurve.Smooth(t / time)) * (1f - SynthCurve.Smooth((t - time) / 0.1f)))
            .Normalize().Drive(3f).Cabinet().Normalize();

        return new SynthSound(0.9f, true)
            .Add(rise, 0.6f)
            .Add(SynthEffects.Whoosh(0.35f, 700f, 4200f, 0.15f, 0.29f, 1430), 0.4f)
            .Add(SynthTone.Chime(0.7f, E6, 0.12f), 0.4f, 0.13f, -0.3f)
            .Add(SynthTone.Chime(0.7f, A6, 0.14f), 0.34f, 0.17f, 0.3f)
            .Reverb(0.14f, 0.7f, 0.7f, 0.7f)
            .Finish(0.35f);
    }

    // Les baguettes du batteur : un, deux, trois...
    static SynthSound CountTick(int v)
    {
        return new SynthSound(0.5f, true)
            .Add(SynthDrums.Sticks(0.2f, 1980f, 1440), 1f, 0f, -0.12f)
            .Add(SynthDrums.Sticks(0.2f, 2130f, 1441), 0.6f, 0.0011f, 0.12f)
            .Reverb(0.12f, 0.45f, 0.7f, 0.7f)
            .Finish(0.35f);
    }

    // ... quatre ! Cymbale et accord.
    static SynthSound CountGo(int v)
    {
        return new SynthSound(2.4f, true)
            .Add(SynthDrums.Kick(0.6f, 190f, 47f, 0.02f, 0.12f, 0.5f), 1f)
            .Add(SynthDrums.Crash(2f, 0.55f, 1450), 0.42f)
            .Add(SynthGuitar.PowerChord(2.1f, E2, 0.2f, 1455), 0.75f)
            .Reverb(0.13f, 1.2f, 1f)
            .Finish(0.35f, 0.12f);
    }

    // Un choc sourd, et deux notes qui se frottent.
    static SynthSound Hurt(int v)
    {
        float[] low = { E2, G2, A2 };
        SynthSound clash = SynthSound.Wide(
            SynthGuitar.Strum(0.5f, new[] { low[v], low[v] * SynthCurve.Semitones(6f), low[v] * SynthCurve.Semitones(13f) }, 0.5f, 0.6f, 1460 + v, 0.001f, t => 1f - 0.06f * SynthCurve.Smooth(t / 0.25f)).Amp(30f),
            SynthGuitar.Strum(0.5f, new[] { low[v], low[v] * SynthCurve.Semitones(6f), low[v] * SynthCurve.Semitones(13f) }, 0.5f, 0.6f, 1470 + v, 0.001f, t => 1f - 0.07f * SynthCurve.Smooth(t / 0.25f)).Amp(30f));

        return new SynthSound(1f, true)
            .Add(SynthDrums.Kick(0.5f, 150f, 48f, 0.02f, 0.09f, 0.25f), 1f)
            .Add(SynthNoise.White(0.2f, 1480 + v).LowPass(1700f).Fade(0.02f).Normalize(), 0.7f)
            .Add(clash.Gate(0.16f, 0.14f), 0.55f)
            .Reverb(0.12f, 0.6f, 0.6f, 0.3f)
            .Finish(0.45f);
    }

    static SynthSound ScoreTick(int v)
    {
        return new SynthSound(0.05f, true)
            .Add(SynthTone.Chime(0.05f, B6, 0.006f), 0.8f)
            .Add(SynthDrums.Click(0.01f, 4200f, 0.001f, 1490), 0.35f)
            .Finish(0f, 0.012f);
    }

    // ---------- Fin de partie ----------

    // Le mi grave se détend, la corde claque contre le manche, tout tombe.
    static SynthSound Death(int v)
    {
        System.Func<float, float> slack = t => SynthCurve.Semitones(-19f * SynthCurve.Smooth((t - 0.12f) / 1.5f) + 0.35f * SynthCurve.Sin(4.6f * t) * SynthCurve.Smooth(t / 0.6f));

        SynthSound strings = SynthGuitar.PowerChord(2.4f, E2, 0f, 1500, true, 32f, slack)
            .LowPass(t => 6000f * SynthCurve.Decay(t, 0.7f) + 350f)
            .Shape(t => 1f - SynthCurve.Smooth((t - 1.3f) / 0.9f));
        SynthSound rattle = SynthNoise.Crackle(2.2f, t => 70f * SynthCurve.Bump(t, 0.2f, 0.9f, 1.9f), 1510).BandPass(1500f, 0.8f).Normalize();

        return new SynthSound(3.2f, true)
            .Add(SynthDrums.Kick(1.6f, 140f, 34f, 0.05f, 0.4f, 0.3f), 1f)
            .Add(strings, 0.75f)
            .Add(rattle, 0.16f)
            .Add(SynthEffects.Rumble(2.6f, 110f, 0.05f, 0.7f, 1520), 0.4f)
            .Reverb(0.2f, 1.7f, 1.1f, 0.3f)
            .Finish(0.35f, 0.25f);
    }

    // Petit outil pour écrire un riff : des accords de puissance posés sur une grille.
    class Riff
    {
        readonly SynthSound sound;
        readonly float step;
        int seed;

        public Riff(float seconds, float beatsPerMinute, int seed)
        {
            sound = new SynthSound(seconds, true);
            step = 60f / beatsPerMinute / 4f;       // une double croche
            this.seed = seed;
        }

        /// <summary>Accord : à quelle double croche, quelle note, combien de temps, étouffé ou non.</summary>
        public Riff Chord(float at, float root, float length, float mute = 0f, float level = 0.62f)
        {
            float time = length * step;
            sound.Add(SynthGuitar.PowerChord(time + 0.35f, root, mute, seed++).Gate(time, 0.03f), level, at * step);
            return this;
        }

        public Riff Kick(float at, float level = 0.85f)
        {
            sound.Add(SynthDrums.Kick(0.4f, 185f, 50f, 0.018f, 0.08f, 0.5f), level, at * step);
            return this;
        }

        public Riff Snare(float at, float level = 0.6f)
        {
            sound.Add(SynthDrums.Snare(0.35f, 185f, 0.07f, seed++), level, at * step);
            return this;
        }

        public Riff Crash(float at, float level = 0.34f)
        {
            sound.Add(SynthDrums.Crash(2f, 0.5f, seed++), level, at * step);
            return this;
        }

        public Riff Layer(float at, SynthSound layer, float level)
        {
            sound.Add(layer, level, at * step);
            return this;
        }

        public SynthSound Done()
        {
            return sound;
        }
    }

    // « Ta-ta ta-ta, ré, mi ! » et la guitare s'envole sur le dernier accord.
    static SynthSound Victory(int v)
    {
        SynthSound cry = SynthSound.Wide(
            SynthGuitar.Squeal(1.7f, B5, 1530, 0.5f, -3f),
            SynthGuitar.Squeal(1.7f, E6 * 1.002f, 1531, 0.5f, -3f)).Shape(t => SynthCurve.Hit(t, 0.02f, 0.75f));

        return new Riff(3.4f, 150f, 1540)
            .Crash(0).Kick(0).Chord(0, E2, 1.6f, 0.35f)
            .Kick(2).Chord(2, E2, 0.8f, 0.9f).Chord(3, E2, 0.8f, 0.9f)
            .Snare(4).Chord(4, G2, 1.7f, 0.1f)
            .Kick(6).Chord(6, A2, 1.7f, 0.1f)
            .Kick(8).Snare(8).Chord(8, D2, 1.7f, 0.1f)
            .Snare(10, 0.45f).Snare(11, 0.55f).Chord(10, D2, 0.8f, 0.8f).Chord(11, D2, 0.8f, 0.8f)
            .Crash(12, 0.45f).Kick(12, 1f).Chord(12, E2, 20f, 0f, 0.7f)
            .Layer(12.4f, cry, 0.32f)
            .Done()
            .Shape(t => 1f - SynthCurve.Smooth((t - 2.1f) / 1.1f))
            .Reverb(0.15f, 1.4f, 1f, 0.6f)
            .Finish(0.35f, 0.3f);
    }

    // Le riff descend les marches, ralentit, et s'écroule comme un disque qu'on arrête.
    static SynthSound Defeat(int v)
    {
        System.Func<float, float> fall = t => SynthCurve.Semitones(-14f * SynthCurve.Smooth((t - 0.25f) / 1.3f));
        SynthSound last = SynthGuitar.PowerChord(2f, E2, 0f, 1560, true, 34f, fall)
            .LowPass(t => 5500f * SynthCurve.Decay(t, 0.55f) + 300f)
            .Shape(t => 1f - SynthCurve.Smooth((t - 0.7f) / 1.1f));

        return new Riff(3.8f, 112f, 1570)
            .Kick(0).Chord(0, A2, 1.8f, 0.1f)
            .Kick(2.1f).Chord(2.1f, G2, 1.9f, 0.1f)
            .Kick(4.4f).Chord(4.4f, E2, 2.1f, 0.1f)
            .Kick(7f, 1f).Snare(7f, 0.4f).Layer(7f, last, 0.75f)
            .Layer(7f, SynthEffects.Rumble(2.4f, 120f, 0.03f, 0.6f, 1580), 0.45f)
            .Done()
            .Reverb(0.16f, 1.4f, 1f, 0.35f)
            .Finish(0.35f, 0.3f);
    }
}
