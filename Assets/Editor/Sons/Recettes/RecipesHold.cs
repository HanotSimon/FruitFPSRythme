using System;
using static SynthNotes;

// Actions longues : cri et lance-flammes (Scream), tronçonneuse (Chainsaw).
// Le jeu lance « Start » et la boucle en même temps, puis « End » quand la touche est relâchée.
public static partial class SoundRecipes
{
    const int ScreamSamples = SynthSound.Rate * 3;
    const int SawSamples = SynthSound.Rate * 5 / 2;

    static SynthSound Track(SynthSound center, SynthSound left, SynthSound right, float sides)
    {
        return new SynthSound(center.Length, 2)
            .Add(center)
            .Add(SynthSound.Wide(left, right), sides);
    }

    // ---------- Cri et flammes ----------

    // « Rrrr-WAAAH ! » et l'allumage du lance-flammes.
    static SynthSound ScreamStart(int v)
    {
        int n = (int)(0.85f * SynthSound.Rate);
        Func<float, float> pitch = t => SynthCurve.Glide(t, 55f, E2 * 1.08f, 0.13f) * (1f - 0.07f * SynthCurve.Smooth((t - 0.15f) / 0.4f));
        Func<float, float> mouth = t => SynthCurve.Smooth(t / 0.15f);
        Func<float, float> volume = t => SynthCurve.Smooth(t / 0.05f) * (1f - SynthCurve.Smooth((t - 0.3f) / 0.5f));

        SynthSound voice = Track(
            SynthVoices.Growl(n, pitch, mouth, 2000 + v, false),
            SynthVoices.Growl(n, t => pitch(t) * 1.02f, mouth, 2010 + v, false),
            SynthVoices.Growl(n, t => pitch(t) * 1.98f, mouth, 2020 + v, false), 0.5f).Shape(volume);
        SynthSound fire = Track(
            SynthVoices.Flames(n, t => SynthCurve.Smooth(t / 0.12f), 2030 + v, false),
            SynthVoices.Flames(n, t => SynthCurve.Smooth(t / 0.12f), 2031 + v, false),
            SynthVoices.Flames(n, t => SynthCurve.Smooth(t / 0.12f), 2032 + v, false), 0.7f).Shape(volume);

        return new SynthSound(1.2f, true)
            .Add(voice, 0.6f)
            .Add(fire, 0.36f)
            .Add(SynthDrums.Kick(0.6f, 150f, 49f, 0.026f, 0.1f, 0.3f), 0.8f)
            .Add(SynthEffects.Blast(0.5f, 6000f, 300f, 0.03f, 0.12f, 2040 + v), 0.6f)
            .Reverb(0.12f, 0.9f, 0.8f, 0.5f)
            .Finish(0.3f, 0.06f);
    }

    static SynthSound ScreamLoop(int v)
    {
        const float period = (float)ScreamSamples / SynthSound.Rate;
        Func<float, float> drift = SynthCurve.Wobble(period, 9, 2050);
        Func<float, float> shake = SynthCurve.Wobble(period, 26, 2051);
        Func<float, float> pitch = t => E2 * (1f + 0.035f * drift(t) + 0.02f * shake(t));
        Func<float, float> mouth = t => 0.8f + 0.2f * SynthCurve.Clamp(drift(t + 0.7f), -1f, 1f);
        Func<float, float> full = t => 1f;

        SynthSound voice = Track(
            SynthVoices.Growl(ScreamSamples, pitch, mouth, 2060, true),
            SynthVoices.Growl(ScreamSamples, t => pitch(t) * 1.02f, mouth, 2061, true),
            SynthVoices.Growl(ScreamSamples, t => pitch(t) * 1.98f, mouth, 2062, true), 0.5f)
            .Shape(t => 0.88f + 0.12f * shake(t));
        SynthSound fire = Track(
            SynthVoices.Flames(ScreamSamples, full, 2063, true),
            SynthVoices.Flames(ScreamSamples, full, 2064, true),
            SynthVoices.Flames(ScreamSamples, full, 2065, true), 0.7f);

        return new SynthSound(voice.Length, 2)
            .Add(voice, 0.6f).Add(fire, 0.36f)
            .Reverb(0.1f, 0.6f, 0.7f, 0.5f)
            .HighPass(40f).CenterBass()
            .MiddleTurn().FinishLoop();
    }

    // Le cri retombe, la flamme s'étouffe.
    static SynthSound ScreamEnd(int v)
    {
        int n = (int)(0.75f * SynthSound.Rate);
        Func<float, float> pitch = t => SynthCurve.Glide(t, E2, 48f, 0.4f);
        Func<float, float> mouth = t => 1f - SynthCurve.Smooth(t / 0.3f);
        Func<float, float> fade = t => 1f - SynthCurve.Smooth(t / 0.38f);

        SynthSound voice = Track(
            SynthVoices.Growl(n, pitch, mouth, 2070 + v, false),
            SynthVoices.Growl(n, t => pitch(t) * 1.02f, mouth, 2071 + v, false),
            SynthVoices.Growl(n, t => pitch(t) * 1.98f, mouth, 2072 + v, false), 0.5f).Shape(fade);
        SynthSound fire = Track(
            SynthVoices.Flames(n, t => 1f - SynthCurve.Smooth(t / 0.4f), 2073 + v, false),
            SynthVoices.Flames(n, t => 1f - SynthCurve.Smooth(t / 0.4f), 2074 + v, false),
            SynthVoices.Flames(n, t => 1f - SynthCurve.Smooth(t / 0.4f), 2075 + v, false), 0.7f).Shape(t => 1f - SynthCurve.Smooth(t / 0.65f));

        return new SynthSound(1.4f, true)
            .Add(voice, 0.6f)
            .Add(fire, 0.42f)
            .Reverb(0.2f, 1.1f, 0.9f, 0.4f)
            .Finish(0.2f, 0.08f);
    }

    // ---------- Tronçonneuse ----------

    // Un coup de lanceur, et le moteur monte dans les tours.
    static SynthSound ChainsawStart(int v)
    {
        int n = (int)(0.95f * SynthSound.Rate);
        Func<float, float> revs = t => t < 0.1f
            ? SynthCurve.Glide(t, 38f, 62f, 0.1f)
            : SynthCurve.Glide(t - 0.1f, 62f, E3 * 1.16f, 0.24f) * (1f - 0.14f * SynthCurve.Smooth((t - 0.38f) / 0.3f));
        Func<float, float> effort = t => SynthCurve.Smooth((t - 0.08f) / 0.25f);
        Func<float, float> volume = t => (0.6f + 0.4f * SynthCurve.Smooth((t - 0.05f) / 0.2f)) * SynthCurve.Smooth(t / 0.004f) * (1f - SynthCurve.Smooth((t - 0.45f) / 0.48f));

        return new SynthSound(1.2f, true)
            .Add(Track(
                SynthVoices.Engine(n, revs, effort, 0.2f, 2100 + v, false),
                SynthVoices.Engine(n, revs, effort, 0.2f, 2110 + v, false),
                SynthVoices.Engine(n, revs, effort, 0.2f, 2120 + v, false), 0.5f).Shape(volume), 0.8f)
            .Add(SynthDrums.Click(0.02f, 2400f, 0.003f, 2130 + v), 0.4f)
            .Reverb(0.1f, 0.6f, 0.7f, 0.5f)
            .Finish(0.25f, 0.06f);
    }

    static SynthSound ChainsawLoop(int v)
    {
        const float period = (float)SawSamples / SynthSound.Rate;
        Func<float, float> drift = SynthCurve.Wobble(period, 7, 2140);
        Func<float, float> bite = SynthCurve.Wobble(period, 19, 2141);
        Func<float, float> revs = t => E3 * (1f + 0.018f * drift(t) + 0.012f * bite(t));
        Func<float, float> effort = t => 0.8f + 0.2f * bite(t);

        return Track(
                SynthVoices.Engine(SawSamples, revs, effort, 0f, 2150, true),
                SynthVoices.Engine(SawSamples, revs, effort, 0f, 2151, true),
                SynthVoices.Engine(SawSamples, revs, effort, 0f, 2152, true), 0.5f)
            .Shape(t => 0.9f + 0.1f * bite(t))
            .Reverb(0.08f, 0.4f, 0.6f, 0.5f)
            .HighPass(40f).CenterBass()
            .MiddleTurn().FinishLoop();
    }

    // Le moteur retombe, tousse, et cale.
    static SynthSound ChainsawEnd(int v)
    {
        int n = (int)(0.8f * SynthSound.Rate);
        Func<float, float> revs = t => SynthCurve.Glide(t, E3, 36f, 0.62f);
        Func<float, float> effort = t => 1f - SynthCurve.Smooth(t / 0.2f);
        Func<float, float> volume = t => (1f - 0.35f * SynthCurve.Smooth(t / 0.2f)) * (1f - SynthCurve.Smooth((t - 0.42f) / 0.33f));

        return new SynthSound(1.2f, true)
            .Add(Track(
                SynthVoices.Engine(n, revs, effort, 0.45f, 2160 + v, false),
                SynthVoices.Engine(n, revs, effort, 0.45f, 2170 + v, false),
                SynthVoices.Engine(n, revs, effort, 0.45f, 2180 + v, false), 0.5f).Shape(volume), 0.9f)
            .Reverb(0.14f, 0.7f, 0.8f, 0.4f)
            .Finish(0.2f, 0.06f);
    }

    // ---------- Action longue réussie ----------

    // Ré, puis mi : l'accord qui met les poings en l'air.
    static SynthSound HoldPerfect(int v)
    {
        SynthSound cry = SynthSound.Wide(
            SynthGuitar.Squeal(1.3f, B5, 2200, 0.45f, -3f),
            SynthGuitar.Squeal(1.3f, E6, 2201, 0.45f, -3f)).Shape(t => SynthCurve.Hit(t, 0.012f, 0.38f));

        return new SynthSound(2.2f, true)
            .Add(SynthGuitar.PowerChord(0.3f, D2, 0.4f, 2210).Gate(0.095f, 0.02f), 0.6f)
            .Add(SynthDrums.Kick(0.3f, 190f, 52f, 0.018f, 0.06f, 0.5f), 0.7f)
            .Add(SynthGuitar.PowerChord(1.7f, E2, 0.18f, 2220), 0.72f, 0.12f)
            .Add(SynthDrums.Kick(0.5f, 200f, 50f, 0.018f, 0.1f, 0.5f), 0.9f, 0.12f)
            .Add(SynthDrums.Crash(1.7f, 0.42f, 2230), 0.3f, 0.12f)
            .Add(cry, 0.34f, 0.135f)
            .Reverb(0.16f, 1.2f, 1f, 0.65f)
            .Finish(0.35f, 0.12f);
    }
}
