using static SynthNotes;

// Tir, dash, finisher, couteau, explosions.
public static partial class SoundRecipes
{
    // ---------- Tir ----------

    // Détonation courte et sèche, avec un coup de guitare étouffé dedans.
    static SynthSound ShootGood(int v)
    {
        return new SynthSound(0.5f, true)
            .Add(SynthDrums.Click(0.02f, 3000f, 0.0025f, 10 + v), 0.6f)
            .Add(SynthEffects.Blast(0.25f, 8500f, 420f, 0.012f, 0.045f, 20 + v), 0.75f)
            .Add(SynthDrums.Kick(0.2f, 260f, 66f, 0.011f, 0.036f, 0f), 0.8f)
            .Add(SynthGuitar.PowerChord(0.3f, E2, 0.95f, 30 + v).Gate(0.1f, 0.05f), 0.5f)
            .Reverb(0.12f, 0.3f, 0.3f)
            .Finish(0.35f);
    }

    // La même en plus gros : du grave, un éclat brillant, et une harmonique de guitare qui chante par-dessus.
    static SynthSound ShootPerfect(int v)
    {
        float[] cries = { E6, B5, G6, D6 };

        return new SynthSound(1.5f, true)
            .Add(SynthDrums.Click(0.02f, 3600f, 0.003f, 40 + v), 0.7f)
            .Add(SynthEffects.Blast(0.4f, 11500f, 340f, 0.016f, 0.085f, 50 + v), 0.8f)
            .Add(SynthDrums.Kick(0.5f, 300f, 50f, 0.016f, 0.085f, 0.3f), 1f)
            .Add(SynthGuitar.PowerChord(0.5f, E2, 0.8f, 60 + v).Gate(0.2f, 0.1f), 0.52f)
            .Add(SynthGuitar.Squeal(1.2f, cries[v], 70 + v, 0.4f).Shape(t => SynthCurve.Hit(t, 0.006f, 0.24f)), 0.4f, 0.012f)
            .Add(SynthTone.Chime(0.9f, E7, 0.15f), 0.13f, 0.02f, -0.7f)
            .Add(SynthTone.Chime(0.9f, B7, 0.12f), 0.11f, 0.045f, 0.7f)
            .Reverb(0.16f, 0.9f, 0.8f, 0.7f)
            .Finish(0.35f);
    }

    // Le fruit éclate, et deux petites notes montent : la récompense. En mono, comme tous les sons placés dans le monde.
    static SynthSound KillPerfect(int v)
    {
        float[] first = { E6, G6, B5, D6 };
        float[] second = { B6, D7, E6, A6 };

        return new SynthSound(1.4f)
            .Add(SynthEffects.Splat(0.6f, 1.4f, 100 + v), 1f)
            .Add(SynthEffects.Splat(0.5f, 0.7f, 110 + v).HighPass(250f), 0.55f, 0.012f)
            .Add(SynthDrums.Kick(0.5f, 170f, 48f, 0.02f, 0.09f, 0f), 0.4f)
            .Add(SynthTone.Chime(1f, first[v], 0.13f), 0.32f, 0.03f)
            .Add(SynthTone.Chime(1f, second[v], 0.2f), 0.4f, 0.095f)
            .Reverb(0.16f, 0.9f, 0.7f, 0.7f)
            .Finish(0.3f);
    }

    // ---------- Dash ----------

    static SynthSound DashOff(int v)
    {
        return new SynthSound(0.45f, true)
            .Add(SynthEffects.Whoosh(0.4f, 260f, 1300f, 0.045f, 0.28f, 200 + v), 1f)
            .Add(SynthDrums.Kick(0.2f, 120f, 60f, 0.015f, 0.03f, 0f), 0.35f)
            .Finish(0.1f);
    }

    // Le souffle, plus un glissé de corde.
    static SynthSound DashGood(int v)
    {
        float[] from = { E3, D3, G3 };

        SynthSound slide = SynthSound.Wide(
            SynthGuitar.Slide(0.4f, from[v], from[v] * 2f, 0.12f, 230 + v),
            SynthGuitar.Slide(0.4f, from[v] * 1.003f, from[v] * 2.006f, 0.12f, 240 + v));

        return new SynthSound(0.8f, true)
            .Add(SynthDrums.Click(0.02f, 2600f, 0.003f, 210 + v), 0.45f)
            .Add(SynthEffects.Whoosh(0.5f, 260f, 1900f, 0.055f, 0.34f, 220 + v), 0.9f)
            .Add(SynthDrums.Kick(0.25f, 170f, 58f, 0.016f, 0.045f, 0f), 0.75f)
            .Add(slide.Shape(t => SynthCurve.Bump(t, -0.02f, 0.06f, 0.32f)), 0.4f)
            .Reverb(0.13f, 0.5f, 0.5f)
            .Finish(0.25f);
    }

    // Souffle ample, glissé sur deux octaves et décharge électrique : un éclair.
    static SynthSound DashPerfect(int v)
    {
        float[] from = { E3, D3, G3 };

        SynthSound slide = SynthSound.Wide(
            SynthGuitar.Slide(0.9f, from[v], from[v] * 4f, 0.16f, 280 + v),
            SynthGuitar.Slide(0.9f, from[v] * 1.004f, from[v] * 4.016f, 0.165f, 290 + v));

        return new SynthSound(1.5f, true)
            .Add(SynthDrums.Click(0.02f, 3400f, 0.003f, 250 + v), 0.6f)
            .Add(SynthEffects.Zap(0.5f, 7000f, 130f, 0.026f, 260 + v), 0.75f)
            .Add(SynthDrums.Kick(0.6f, 260f, 46f, 0.02f, 0.1f, 0.2f), 1f)
            .Add(SynthEffects.Whoosh(0.8f, 200f, 2600f, 0.08f, 0.6f, 270 + v), 0.62f)
            .Add(slide.Shape(t => SynthCurve.Bump(t, -0.02f, 0.1f, 0.16f) + 0.6f * SynthCurve.Hit(t - 0.13f, 0.03f, 0.16f)), 0.4f)
            .Add(SynthNoise.Wide(0.9f, 300 + v).HighPassSteep(6000f).Fade(0.16f, 0.05f).Normalize(), 0.14f)
            .Reverb(0.18f, 1.1f, 0.9f, 0.7f)
            .Finish(0.3f);
    }

    // « Cla-clac » : un chargeur qu'on enclenche, discret.
    static SynthSound DashReady(int v)
    {
        return new SynthSound(0.2f, true)
            .Add(SynthDrums.Sticks(0.06f, 1500f, 310), 0.6f, 0f, -0.3f)
            .Add(SynthEffects.Blade(0.08f, 2300f, 0.014f, 311), 0.3f, 0.001f, -0.2f)
            .Add(SynthDrums.Sticks(0.08f, 1980f, 312), 0.9f, 0.038f, 0.25f)
            .Add(SynthEffects.Blade(0.12f, 2960f, 0.022f, 313), 0.42f, 0.039f, 0.2f)
            .Finish(0.1f, 0.03f);
    }

    // ---------- Finisher ----------

    // Tout se charge en un quart de seconde, et s'arrête net : l'éclair part.
    static SynthSound FinisherStart(int v)
    {
        const float time = 0.24f;

        SynthSound rise = SynthTone.Sync(0.34f, t => SynthCurve.Glide(t, E3, E4, time), t => SynthCurve.Glide(t, 1.6f, 11f, time))
            .Shape(t => 0.25f + 0.75f * SynthCurve.Smooth(t / time)).HighPass(180f).Normalize();
        SynthSound arcs = SynthNoise.Crackle(0.34f, t => SynthCurve.Glide(t, 250f, 6000f, time), 320 + v).HighPass(1500f).Normalize();
        SynthSound air = SynthDrums.Crash(0.25f, 0.2f, 330 + v).Reverse().Normalize();

        return new SynthSound(0.7f, true)
            .Add(rise.Drive(2.5f).Shape(t => 0.3f + 0.7f * SynthCurve.Smooth(t / time)).Normalize(), 0.6f)
            .Add(arcs, 0.5f)
            .Add(air, 0.45f)
            .Gate(time, 0.018f)
            .Add(SynthDrums.Click(0.02f, 2800f, 0.003f, 340 + v), 0.45f)
            .Reverb(0.16f, 0.5f, 0.6f, 0.8f)
            .Finish(0.2f);
    }

    // Le craquement du tonnerre : plusieurs déflagrations qui se bousculent.
    static SynthSound ThunderCrack(float seconds, int hits, float spread, float bright, int seed)
    {
        SynthRandom random = new SynthRandom(seed);
        SynthSound crack = new SynthSound(seconds, true);
        float at = 0f;
        for (int i = 0; i < hits; i++)
        {
            float level = i == 0 ? 1f : 0.8f * (float)System.Math.Pow(0.8, i);
            crack.Add(SynthEffects.Blast(0.35f, bright * random.Range(0.75f, 1.1f), 450f, 0.011f, 0.05f, seed + 11 * i),
                level, at, i == 0 ? 0f : random.Bipolar() * 0.8f);
            at += spread * random.Range(0.5f, 1.5f);
        }

        return crack.Normalize();
    }

    // Coup de tonnerre court.
    static SynthSound FinisherGood(int v)
    {
        return new SynthSound(1.6f, true)
            .Add(ThunderCrack(0.7f, 4, 0.024f, 9500f, 350 + v), 1f)
            .Add(SynthEffects.Zap(0.4f, 5200f, 110f, 0.028f, 360 + v), 0.45f)
            .Add(SynthDrums.Kick(0.8f, 190f, 42f, 0.028f, 0.15f, 0.3f), 1f)
            .Add(SynthEffects.Rumble(1.2f, 150f, 0.01f, 0.22f, 370 + v), 0.4f)
            .Add(SynthGuitar.PowerChord(0.9f, E2, 0.5f, 380 + v).Gate(0.45f, 0.2f), 0.55f)
            .Reverb(0.17f, 1f, 0.9f)
            .Finish(0.35f);
    }

    // Le tonnerre énorme, et la guitare qui hurle dedans.
    static SynthSound FinisherPerfect(int v)
    {
        float[] cries = { E6, G6, B5 };

        SynthSound cry = SynthSound.Wide(
            SynthGuitar.Squeal(2f, cries[v], 400 + v, 0.75f, -4f),
            SynthGuitar.Squeal(2f, cries[v] * 1.004f, 410 + v, 0.7f, -4f)).Shape(t => SynthCurve.Hit(t, 0.02f, 0.45f));

        return new SynthSound(3.2f, true)
            .Add(ThunderCrack(1f, 9, 0.028f, 11500f, 420 + v), 1f)
            .Add(SynthEffects.Zap(0.7f, 9000f, 82f, 0.045f, 430 + v, 7f), 0.5f)
            .Add(SynthDrums.Kick(1.6f, 240f, 33f, 0.045f, 0.32f, 0.4f), 1f)
            .Add(SynthEffects.Rumble(2.4f, 125f, 0.02f, 0.55f, 440 + v), 0.5f)
            .Add(SynthDrums.Crash(2f, 0.45f, 450 + v), 0.26f)
            .Add(SynthGuitar.PowerChord(2.2f, E2, 0.25f, 460 + v), 0.48f)
            .Add(cry, 0.5f, 0.06f)
            .Reverb(0.2f, 1.9f, 1.1f, 0.6f)
            .Finish(0.4f, 0.15f);
    }

    // ---------- Couteau ----------

    // La lame tourne sur elle-même : le souffle bat une quinzaine de fois par seconde.
    static SynthSound KnifeThrow(int v)
    {
        float spin = 21f + 2f * v;

        SynthSound air = SynthEffects.Whoosh(0.4f, 900f, 3400f, 0.045f, 0.3f, 500 + v, 1.6f)
            .Shape(t => 0.45f + 0.55f * SynthCurve.Sin(spin * t + 0.1f) * SynthCurve.Sin(spin * t + 0.1f)).Normalize();
        SynthSound ring = SynthEffects.Blade(0.45f, 2450f + 130f * v, 0.07f, 510 + v).Shape(t => SynthCurve.Hit(t, 0.004f, 0.09f)).Normalize();

        return new SynthSound(0.6f, true)
            .Add(air, 0.9f)
            .Add(ring, 0.3f)
            .Add(SynthDrums.Kick(0.15f, 190f, 90f, 0.01f, 0.02f, 0f), 0.3f)
            .Reverb(0.08f, 0.4f, 0.5f, 0.8f)
            .Finish(0.3f);
    }

    // Le métal d'abord, la pulpe ensuite.
    static SynthSound KnifeHit(int v)
    {
        return new SynthSound(0.7f)
            .Add(SynthDrums.Click(0.02f, 3800f, 0.002f, 520 + v), 0.8f)
            .Add(SynthEffects.Blade(0.45f, 1480f + 80f * v, 0.085f, 540 + v), 0.5f)
            .Add(SynthEffects.Splat(0.5f, 0.8f, 530 + v), 1f)
            .Add(SynthDrums.Kick(0.3f, 220f, 74f, 0.01f, 0.035f, 0f), 0.4f)
            .Reverb(0.09f, 0.4f, 0.5f)
            .Finish(0.45f);
    }

    // « Tchac ! » dans le mur, puis la lame qui vibre.
    static SynthSound KnifeStick(int v)
    {
        SynthSound wood = SynthTone.Struck(0.2f, 215f + 14f * v,
            new[] { 1f, 1.83f, 2.71f, 4.13f },
            new[] { 1f, 0.7f, 0.5f, 0.3f },
            new[] { 0.028f, 0.018f, 0.011f, 0.006f }).Normalize();
        SynthSound chop = SynthNoise.White(0.1f, 550 + v).BandPass(1900f, 0.6f).Fade(0.009f).Normalize();
        SynthSound twang = SynthEffects.Blade(0.6f, 640f + 30f * v, 0.1f, 560 + v)
            .Shape(t => 0.55f + 0.45f * SynthCurve.Sin(31f * t)).Normalize();

        return new SynthSound(0.8f)
            .Add(SynthDrums.Click(0.02f, 4200f, 0.002f, 570 + v), 0.7f)
            .Add(chop, 0.8f)
            .Add(wood, 0.8f)
            .Add(twang, 0.24f, 0.006f)
            .Reverb(0.07f, 0.35f, 0.5f)
            .Finish(0.45f);
    }

    static SynthSound KnifeExplodeGood(int v)
    {
        return new SynthSound(1.3f)
            .Add(SynthEffects.Blade(0.5f, 1950f + 110f * v, 0.09f, 580 + v), 0.42f)
            .Add(SynthEffects.Blast(0.9f, 9000f, 280f, 0.03f, 0.18f, 590 + v), 1f)
            .Add(SynthDrums.Kick(0.7f, 180f, 49f, 0.026f, 0.12f, 0.3f), 0.8f)
            .Add(SynthEffects.Splat(0.6f, 1.2f, 600 + v), 0.55f, 0.02f)
            .Reverb(0.13f, 0.8f, 0.8f)
            .Finish(0.4f);
    }

    // Plus large, plus longue, et le métal qui chante au milieu du feu.
    static SynthSound KnifeExplodePerfect(int v)
    {
        float[] cries = { B5, E6 };

        return new SynthSound(2.2f)
            .Add(SynthEffects.Blade(0.9f, 1950f + 110f * v, 0.2f, 610 + v), 0.5f)
            .Add(SynthEffects.Blast(1.4f, 11500f, 230f, 0.045f, 0.32f, 620 + v), 1f)
            .Add(SynthDrums.Kick(1.2f, 230f, E1, 0.04f, 0.22f, 0.4f), 0.85f)
            .Add(SynthEffects.Splat(0.7f, 1.8f, 630 + v), 0.55f, 0.02f)
            .Add(SynthGuitar.Squeal(1.3f, cries[v], 640 + v, 0.5f, -2f).Shape(t => SynthCurve.Hit(t, 0.006f, 0.3f)), 0.42f, 0.03f)
            .Add(SynthEffects.Debris(1.5f, 150f, 0.35f, 650 + v), 0.35f)
            .Reverb(0.18f, 1.4f, 1f, 0.6f)
            .Finish(0.45f, 0.08f);
    }

    // ---------- Fruits explosifs ----------

    // Grave profond, craquements, et du jus qui retombe.
    static SynthSound Explosion(int v)
    {
        SynthRandom random = new SynthRandom(700 + v);

        return new SynthSound(2.4f)
            .Add(SynthEffects.Blast(1.6f, random.Range(7500f, 9500f), 200f, 0.05f, 0.36f, 710 + v, 5f), 1f)
            .Add(SynthDrums.Kick(1.4f, random.Range(165f, 200f), E1, 0.05f, 0.24f, 0.4f), 0.85f)
            .Add(SynthEffects.Rumble(2f, 150f, 0.02f, 0.42f, 720 + v), 0.5f)
            .Add(SynthEffects.Splat(0.8f, 2f, 730 + v), 0.6f, 0.015f)
            .Add(SynthEffects.Debris(1.9f, 190f, 0.4f, 740 + v), 0.42f)
            .Reverb(0.16f, 1.4f, 1f, 0.45f)
            .Finish(0.45f, 0.12f);
    }

    // Plus court et surtout plus « chanté » : le jeu le monte d'un cran à chaque maillon de la chaîne.
    static SynthSound ChainExplosion(int v)
    {
        return new SynthSound(1f)
            .Add(SynthDrums.Click(0.02f, 3200f, 0.003f, 750 + v), 0.5f)
            .Add(SynthEffects.Blast(0.5f, 8500f, 300f, 0.022f, 0.1f, 760 + v), 0.85f)
            .Add(SynthDrums.Tom(0.7f, E2, 0.12f, 770 + v), 0.9f)
            .Add(SynthGuitar.PowerChord(0.5f, E3, 0.65f, 780 + v, false), 0.65f)
            .Add(SynthEffects.Splat(0.5f, 1.1f, 790 + v), 0.4f, 0.01f)
            .Reverb(0.1f, 0.6f, 0.7f)
            .Finish(0.5f);
    }

    // Deux gros fruits se cognent : mat, élastique.
    static SynthSound Bounce(int v)
    {
        float low = 124f + 10f * v;
        SynthSound rubber = SynthTone.Sine(0.35f, t => low * (1f + 0.9f * SynthCurve.Decay(t, 0.012f) + 0.16f * SynthCurve.Sin(17f * t) * SynthCurve.Decay(t, 0.06f)))
            .Fade(0.045f, 0.001f).Drive(2.6f, 0.2f).Normalize();
        SynthSound slap = SynthNoise.White(0.1f, 800 + v).LowPass(2400f).HighPass(260f).Fade(0.012f).Normalize();
        // La peau tendue qui fait « boïnk »
        SynthSound skin = SynthTone.Harmonics(0.25f, t => low * 3.1f * (1f + 0.35f * SynthCurve.Decay(t, 0.02f)), new[] { 1f, 0.5f, 0.3f, 0.15f })
            .Fade(0.03f, 0.001f).Normalize();

        return new SynthSound(0.5f)
            .Add(rubber, 0.9f)
            .Add(slap, 0.8f)
            .Add(skin, 0.45f)
            .Reverb(0.05f, 0.25f, 0.4f)
            .Finish(0.35f);
    }
}
