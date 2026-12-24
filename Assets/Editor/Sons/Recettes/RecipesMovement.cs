using static SynthNotes;

// Sauts, réceptions, terrain, wall dash.
public static partial class SoundRecipes
{
    // ---------- Sauts ----------

    // Une poussée, du tissu, de l'air. Discret : on saute sans arrêt.
    static SynthSound Jump(int v)
    {
        float low = 105f + 9f * v;
        SynthSound push = SynthTone.Sine(0.2f, t => SynthCurve.Glide(t, low, low * 1.7f, 0.1f)).Fade(0.035f, 0.003f).Normalize();

        return new SynthSound(0.35f, true)
            .Add(push, 0.55f)
            .Add(SynthEffects.Whoosh(0.28f, 500f, 1700f, 0.035f, 0.2f, 1000 + v), 0.75f)
            .Add(SynthNoise.White(0.06f, 1010 + v).BandPass(1100f, 0.6f).Fade(0.01f).Normalize(), 0.6f)
            .Finish(0.1f);
    }

    static SynthSound Land(int v)
    {
        SynthRandom random = new SynthRandom(1020 + v);
        return new SynthSound(0.35f, true)
            .Add(SynthDrums.Kick(0.25f, random.Range(140f, 165f), random.Range(60f, 70f), 0.013f, 0.028f, 0f), 0.85f)
            .Add(SynthNoise.White(0.12f, 1030 + v).LowPass(2000f).HighPass(180f).Fade(0.016f).Normalize(), 0.85f)
            .Add(SynthEffects.Debris(0.25f, 420f, 0.05f, 1040 + v), 0.25f, 0f, random.Range(-0.4f, 0.4f))
            .Finish(0.25f);
    }

    // Note claire de guitare, sans ampli saturé : la corde sonne et file vers l'aigu.
    static SynthSound ClearNote(float seconds, float from, float to, float ring, int seed)
    {
        return SynthGuitar.String(seconds, t => SynthCurve.Glide(t - 0.03f, from, to, 0.05f), ring, 0.9f, seed, 0.21f)
            .Add(SynthTone.Chime(seconds, to, ring * 0.35f).Shape(t => SynthCurve.Smooth((t - 0.02f) / 0.05f)), 0.4f)
            .Drive(1.6f, 0.1f).HighPass(180f).LowPass(6500f).Normalize();
    }

    // Une note claire qui monte.
    static SynthSound AirJumpGood(int v)
    {
        float[] from = { B4, A4 };
        float[] to = { E5, D5 };

        return new SynthSound(0.8f, true)
            .Add(ClearNote(0.7f, from[v], to[v], 0.55f, 1050 + v), 0.8f)
            .Add(SynthEffects.Whoosh(0.35f, 500f, 2400f, 0.06f, 0.27f, 1060 + v), 0.45f)
            .Add(SynthDrums.Kick(0.2f, 170f, 95f, 0.012f, 0.03f, 0f), 0.4f)
            .Reverb(0.13f, 0.6f, 0.6f, 0.7f)
            .Finish(0.3f);
    }

    // Trois notes qui s'envolent, avec de la poussière d'étoiles.
    static SynthSound AirJumpPerfect(int v)
    {
        float[][] steps =
        {
            new[] { E5, B5, E6 },
            new[] { G5, D6, G6 },
            new[] { D5, A5, D6 },
        };
        float[] notes = steps[v];

        SynthSound sound = new SynthSound(1.4f, true);
        for (int i = 0; i < 3; i++)
        {
            sound.Add(ClearNote(1f, notes[i] * 0.944f, notes[i], 0.7f, 1070 + v * 5 + i), 0.55f + 0.12f * i, 0.05f * i, (i - 1) * 0.5f);
            sound.Add(SynthTone.Chime(1f, notes[i] * 2f, 0.16f), 0.13f, 0.05f * i + 0.01f, (1 - i) * 0.6f);
        }

        return sound
            .Add(SynthEffects.Whoosh(0.55f, 500f, 3600f, 0.09f, 0.42f, 1090 + v), 0.5f)
            .Add(SynthDrums.Kick(0.3f, 210f, 80f, 0.015f, 0.05f, 0.15f), 0.55f)
            .Reverb(0.2f, 1f, 0.9f, 0.8f)
            .Finish(0.35f);
    }

    // ---------- Terrain ----------

    // Gros tom, puis un ressort géant qui se détend vers le haut.
    static SynthSound JumpPad(int v)
    {
        float low = v == 0 ? E2 : G2;

        SynthSound spring = SynthTone.Sync(0.7f,
                t => SynthCurve.Glide(t, low, low * 2f, 0.3f) * (1f + 0.05f * SynthCurve.Decay(t, 0.18f) * SynthCurve.Sin(19f * t)),
                t => 2.2f + 5f * SynthCurve.Smooth(t / 0.3f) + 1.3f * SynthCurve.Decay(t, 0.16f) * SynthCurve.Sin(19f * t))
            .BandPass(t => SynthCurve.Glide(t, 380f, 2600f, 0.32f), 1.3f)
            .Drive(2.5f).Fade(0.19f, 0.004f).Normalize();

        return new SynthSound(1.2f, true)
            .Add(SynthDrums.Tom(0.7f, low, 0.1f, 1100 + v), 0.95f)
            .Add(SynthDrums.Click(0.02f, 2400f, 0.003f, 1105 + v), 0.55f)
            .Add(spring, 0.75f, 0.012f)
            .Add(SynthEffects.Whoosh(0.6f, 300f, 2600f, 0.13f, 0.5f, 1110 + v), 0.45f, 0.02f)
            .Reverb(0.13f, 0.8f, 0.8f)
            .Finish(0.25f);
    }

    // La puissance monte d'un coup, comme un ampli qu'on pousse à fond.
    static SynthSound SpeedFloor(int v)
    {
        float low = v == 0 ? E2 : G2;
        const float time = 0.3f;

        SynthSound engine = SynthTone.Sync(0.6f, t => SynthCurve.Glide(t, low, low * 4f, time), t => 1.5f + 2.5f * SynthCurve.Smooth(t / time))
            .Shape(t => (0.4f + 0.6f * SynthCurve.Smooth(t / 0.15f)) * (1f - SynthCurve.Smooth((t - time) / 0.2f)))
            .Normalize().Drive(5f, 0.15f).Cabinet().Normalize();
        SynthSound arcs = SynthNoise.Crackle(0.7f, t => 2200f * SynthCurve.Bump(t, 0f, 0.2f, 0.6f), 1120 + v).HighPass(2200f).Normalize();

        return new SynthSound(1f, true)
            .Add(SynthDrums.Click(0.02f, 2800f, 0.003f, 1125 + v), 0.35f)
            .Add(engine, 0.6f)
            .Add(arcs, 0.32f)
            .Add(SynthEffects.Whoosh(0.75f, 300f, 3000f, 0.2f, 0.62f, 1130 + v), 0.65f)
            .Reverb(0.12f, 0.7f, 0.8f, 0.7f)
            .Finish(0.2f);
    }

    // ---------- Wall dash ----------

    static SynthSound WallHit(int seed, float weight)
    {
        return new SynthSound(0.4f)
            .Add(SynthDrums.Kick(0.35f, 165f, 58f, 0.016f, 0.05f * weight, 0.3f, seed), 1f)
            .Add(SynthNoise.White(0.12f, seed + 1).BandPass(750f, 0.6f).Fade(0.014f).Normalize(), 0.6f)
            .Normalize();
    }

    static SynthSound WallDashOff(int v)
    {
        return new SynthSound(0.5f, true)
            .Add(WallHit(1200 + v, 0.8f), 0.85f)
            .Add(SynthEffects.Whoosh(0.4f, 280f, 1500f, 0.07f, 0.3f, 1210 + v), 0.7f)
            .Finish(0.3f);
    }

    static SynthSound WallDashGood(int v)
    {
        float note = v == 0 ? E2 : G2;

        return new SynthSound(0.9f, true)
            .Add(WallHit(1220 + v, 1.1f), 0.9f)
            .Add(SynthEffects.Whoosh(0.5f, 280f, 2100f, 0.08f, 0.38f, 1230 + v), 0.75f)
            .Add(SynthGuitar.PowerChord(0.4f, note, 0.85f, 1240 + v), 0.55f)
            .Reverb(0.12f, 0.5f, 0.6f)
            .Finish(0.3f);
    }

    static SynthSound WallDashPerfect(int v)
    {
        float[] cries = { B5, D6 };
        float note = v == 0 ? E2 : G2;

        return new SynthSound(1.6f, true)
            .Add(WallHit(1250 + v, 1.8f), 1f)
            .Add(SynthDrums.Click(0.02f, 3500f, 0.003f, 1255 + v), 0.45f)
            .Add(SynthEffects.Zap(0.4f, 6200f, 140f, 0.028f, 1260 + v), 0.45f)
            .Add(SynthEffects.Whoosh(0.75f, 240f, 2900f, 0.09f, 0.58f, 1270 + v), 0.8f)
            .Add(SynthGuitar.PowerChord(0.7f, note, 0.65f, 1280 + v), 0.52f)
            .Add(SynthGuitar.Squeal(1f, cries[v], 1290 + v, 0.45f, -3f).Shape(t => SynthCurve.Hit(t, 0.006f, 0.22f)), 0.38f, 0.02f)
            .Reverb(0.17f, 1f, 0.9f, 0.65f)
            .Finish(0.35f);
    }

    // Un ampli qui part en larsen, et un grand coup dans la poitrine.
    static SynthSound WallBoost(int v)
    {
        float note = v == 0 ? E6 : B5;

        SynthSound feedback = SynthSound.Wide(
                SynthGuitar.Squeal(1.5f, note, 1300 + v, 0.3f, -0.3f),
                SynthGuitar.Squeal(1.5f, note * 1.005f, 1310 + v, 0.35f, -0.3f))
            .Shape(t => SynthCurve.Smooth(t / 0.16f) * SynthCurve.Decay(t - 0.2f, 0.3f));

        return new SynthSound(2f, true)
            .Add(SynthEffects.Blast(0.8f, 9000f, 260f, 0.026f, 0.15f, 1320 + v), 0.9f)
            .Add(SynthDrums.Kick(1f, 210f, E1, 0.032f, 0.18f, 0.4f), 0.95f)
            .Add(SynthGuitar.PowerChord(0.9f, E2, 0.55f, 1330 + v), 0.5f)
            .Add(feedback, 0.42f)
            .Add(SynthEffects.Whoosh(0.9f, 220f, 2500f, 0.12f, 0.7f, 1340 + v), 0.6f)
            .Reverb(0.17f, 1.2f, 1f, 0.6f)
            .Finish(0.35f, 0.08f);
    }
}
