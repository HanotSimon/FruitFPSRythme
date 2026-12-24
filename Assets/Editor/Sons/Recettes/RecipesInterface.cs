using static SynthNotes;

// Menus et créateur de maps : petits, nets, agréables à répéter.
public static partial class SoundRecipes
{
    // Corde étouffée, comme un guitariste qui gratte à vide.
    static SynthSound DeadNote(float seconds, float hz, float ring, int seed, float gain = 6f)
    {
        return SynthGuitar.String(seconds, t => hz, ring, 0.55f, seed, 0.16f).Amp(gain, 2f).Fade(ring).Normalize();
    }

    // ---------- Interface ----------

    static SynthSound UiHover(int v)
    {
        return new SynthSound(0.06f, true)
            .Add(SynthTone.Struck(0.05f, v == 0 ? B5 : A5, new[] { 1f, 2.76f }, new[] { 1f, 0.4f }, new[] { 0.007f, 0.003f }), 0.8f)
            .Add(SynthNoise.White(0.02f, 1600 + v).BandPass(3000f, 0.8f).Fade(0.0015f).Normalize(), 0.3f)
            .Finish(0f, 0.015f);
    }

    static SynthSound UiClick(int v)
    {
        return new SynthSound(0.35f, true)
            .Add(DeadNote(0.3f, v == 0 ? E3 : E3 * 1.001f, 0.07f, 1610 + v), 0.85f)
            .Add(SynthDrums.Click(0.02f, 2900f, 0.002f, 1620 + v), 0.45f)
            .Add(SynthDrums.Kick(0.12f, 190f, 95f, 0.008f, 0.02f, 0f), 0.45f)
            .Reverb(0.06f, 0.3f, 0.4f)
            .Finish(0.3f);
    }

    static SynthSound UiBack(int v)
    {
        return new SynthSound(0.4f, true)
            .Add(DeadNote(0.35f, B2, 0.075f, 1630), 0.85f)
            .Add(DeadNote(0.3f, E2, 0.075f, 1631), 0.7f, 0.055f)
            .Add(SynthDrums.Click(0.02f, 1800f, 0.002f, 1632), 0.3f)
            .Reverb(0.06f, 0.3f, 0.4f)
            .Finish(0.3f);
    }

    // Une page s'ouvre : souffle, et trois cordes à vide.
    static SynthSound UiOpen(int v)
    {
        SynthSound chord = SynthSound.Wide(
            SynthGuitar.Strum(0.7f, new[] { E3, B3, E4 }, 0.6f, 0.75f, 1640, 0.022f).Amp(9f, 3f).Fade(0.16f),
            SynthGuitar.Strum(0.7f, new[] { E3 * 1.003f, B3, E4 * 1.002f }, 0.6f, 0.75f, 1650, 0.024f).Amp(9f, 3f).Fade(0.16f));

        return new SynthSound(0.9f, true)
            .Add(chord, 0.6f)
            .Add(SynthEffects.Whoosh(0.4f, 400f, 2600f, 0.08f, 0.32f, 1660), 0.4f)
            .Reverb(0.12f, 0.7f, 0.7f, 0.6f)
            .Finish(0.3f);
    }

    // Deux coups dissonants : « non ».
    static SynthSound UiError(int v)
    {
        SynthSound no = SynthGuitar.Strum(0.2f, new[] { E2, E2 * SynthCurve.Semitones(1f), E3 * SynthCurve.Semitones(-1f) }, 0.3f, 0.6f, 1670, 0f).Amp(22f).Gate(0.06f, 0.025f).Normalize();

        return new SynthSound(0.45f, true)
            .Add(no, 0.8f)
            .Add(no, 0.8f, 0.11f)
            .Reverb(0.06f, 0.3f, 0.5f)
            .Finish(0.35f);
    }

    // ---------- Créateur de maps ----------

    // Un bloc qui se pose : un « tok » plein, et une petite note différente à chaque fois.
    static SynthSound CreatorPlace(int v)
    {
        float[] notes = { E4, G4, A4, B4 };

        SynthSound block = SynthTone.Struck(0.25f, notes[v] * 0.5f,
            new[] { 1f, 2.02f, 3.4f, 5.1f },
            new[] { 1f, 0.6f, 0.35f, 0.2f },
            new[] { 0.05f, 0.028f, 0.014f, 0.007f }).Normalize();

        return new SynthSound(0.6f, true)
            .Add(SynthDrums.Kick(0.2f, 230f, 82f, 0.01f, 0.035f, 0.2f), 0.85f)
            .Add(block, 0.6f)
            .Add(SynthTone.Chime(0.5f, notes[v] * 2f, 0.07f, 0.7f), 0.24f, 0.004f)
            .Add(SynthDrums.Click(0.02f, 3000f, 0.002f, 1700 + v), 0.4f)
            .Reverb(0.08f, 0.4f, 0.5f, 0.6f)
            .Finish(0.35f);
    }

    // Le bloc est aspiré, et « plop ».
    static SynthSound CreatorDelete(int v)
    {
        SynthSound suck = SynthEffects.Whoosh(0.13f, 700f, 2600f, 0.07f, 0.1f, 1710 + v);
        SynthSound pop = SynthTone.Sine(0.15f, t => SynthCurve.Glide(t, 640f - 60f * v, 190f, 0.07f)).Fade(0.032f, 0.002f).Normalize();

        return new SynthSound(0.4f, true)
            .Add(SynthDrums.Click(0.02f, 2200f, 0.002f, 1705 + v), 0.3f)
            .Add(suck, 0.5f)
            .Add(pop, 0.9f, 0.062f)
            .Add(SynthEffects.Bubbles(0.2f, 5, 500f, 1500f, 0.05f, 1720 + v), 0.4f, 0.072f)
            .Finish(0.25f);
    }

    // Cran de la grille.
    static SynthSound CreatorMove(int v)
    {
        return new SynthSound(0.07f, true)
            .Add(SynthDrums.Sticks(0.05f, 1250f + 140f * v, 1730 + v), 0.8f)
            .Add(SynthTone.Sine(0.05f, 330f).Fade(0.008f, 0.001f), 0.5f)
            .Finish(0.1f, 0.015f);
    }

    // On rembobine : la note arrive à l'envers et s'arrête net.
    static SynthSound CreatorUndo(int v)
    {
        SynthSound rewind = SynthSound.Wide(ClearNote(0.12f, B4, A4, 0.3f, 1740), ClearNote(0.12f, B4, A4, 0.3f, 1741))
            .Reverse().Shape(t => SynthCurve.Smooth(t / 0.1f)).Normalize();

        return new SynthSound(0.6f, true)
            .Add(rewind, 0.5f)
            .Add(DeadNote(0.3f, E3, 0.08f, 1742), 0.65f, 0.115f)
            .Add(SynthDrums.Click(0.02f, 2300f, 0.002f, 1743), 0.35f, 0.115f)
            .Reverb(0.08f, 0.4f, 0.5f)
            .Finish(0.3f);
    }

    // Des dés qui roulent, puis un accord : surprise !
    static SynthSound CreatorSurprise(int v)
    {
        SynthRandom random = new SynthRandom(1750 + v);
        SynthSound sound = new SynthSound(1.8f, true);

        // Les rebonds se resserrent, comme de vrais dés.
        float at = 0f, gap = 0.085f;
        for (int i = 0; i < 9; i++)
        {
            sound.Add(SynthTone.Struck(0.06f, random.Range(1300f, 2100f),
                new[] { 1f, 1.7f, 2.9f }, new[] { 1f, 0.6f, 0.4f }, new[] { 0.007f, 0.005f, 0.003f }).Normalize(),
                0.55f * (1f - 0.05f * i), at, random.Bipolar() * 0.8f);
            sound.Add(SynthDrums.Click(0.012f, 2600f, 0.0015f, 1760 + i), 0.3f, at, random.Bipolar() * 0.8f);
            at += gap * random.Range(0.75f, 1.2f);
            gap *= 0.84f;
        }

        float[] notes = v == 0 ? new[] { E3, B3, E4, G4, B4 } : new[] { G3, D4, G4, B4, D5 };
        for (int i = 0; i < notes.Length; i++)
        {
            sound.Add(ClearNote(1f, notes[i] * 0.97f, notes[i], 0.8f, 1780 + i + v * 10), 0.4f, at + 0.022f * i, -0.6f + 0.3f * i);
            sound.Add(SynthTone.Chime(0.9f, notes[i] * 4f, 0.12f), 0.07f, at + 0.022f * i, 0.6f - 0.3f * i);
        }

        return sound.Reverb(0.18f, 1.1f, 0.9f, 0.7f).Finish(0.35f, 0.08f);
    }
}
