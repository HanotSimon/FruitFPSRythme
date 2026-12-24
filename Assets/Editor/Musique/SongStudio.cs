using System;
using System.Collections.Generic;

/// <summary>
/// Le studio : fait jouer la partition à chaque instrument, puis mixe le tout.
/// Les volumes sont donnés en LUFS (volume perçu), instrument par instrument : pour en monter un, il suffit
/// d'augmenter son chiffre.
/// </summary>
public static class SongStudio
{
    /// <summary>Reçoit chaque piste avant le mixage. Sert seulement à l'outil d'analyse.</summary>
    public static Action<string, SongStereo> Listen;

    // Volume de chaque instrument.
    const double KickLevel = -21.5, SnareLevel = -19.5, TomLevel = -19.5, CymbalLevel = -25.0;
    const double GuitarLevel = -16.5, BassLevel = -20.5, LeadLevel = -19.0;
    const double ScreamLevel = -15.5, ChainsawLevel = -16.5, EffectLevel = -23.0;

    // Volume final du morceau et plafond des crêtes.
    const double MasterLoudness = -9.5, Ceiling = -1.2;

    public static SongStereo Render(SongScore score, Action<string, float> progress = null)
    {
        Action<string, float> step = progress ?? ((text, done) => { });
        int length = SongDsp.Samples(score.TimeOf(score.Bars * SongScore.Cells));
        SongStereo mix = new SongStereo(length), room = new SongStereo(length), hall = new SongStereo(length);

        step("Batterie", 0.02f);
        SongDrumStems drums = SongDrummer.Play(score.Drums, length, 21);
        SongStereo kick = MixDrums(score, drums, mix, room, hall);

        step("Guitares", 0.15f);
        SongStereo guitars = Guitars(score, length);
        Automate(guitars, score, s => s.GuitarDb);
        Add("guitares", guitars, GuitarLevel, mix, room, 0.10);
        guitars = null;

        step("Basse", 0.45f);
        SongStereo bass = Bass(score, length);
        // La basse s'efface un instant à chaque coup de grosse caisse : le grave reste net.
        SongMix.Compress(bass, -30, 4, 1, 90, 0, kick, 0.75);
        Add("basse", bass, BassLevel, mix);
        bass = null;

        step("Solo", 0.55f);
        SongStereo lead = Lead(score, length);
        Add("solo", lead, LeadLevel, mix);
        hall.Add(lead, 0, 0.16);
        mix.Add(SongMix.Echo(lead, score.Step * 3, 0.32, 3200), 0, 0.26);
        lead = null;

        step("Cri et tronçonneuse", 0.70f);
        Voices(score, mix, hall);

        step("Réverbération", 0.78f);
        mix.Add(new SongReverb { Seconds = 0.55, PreDelay = 0.004, Damping = 6500, LowCut = 180, Size = 0.55 }.Run(room), 0, 0.50);
        mix.Add(new SongReverb { Seconds = 1.7, PreDelay = 0.022, Damping = 4800, LowCut = 320, Size = 1.25 }.Run(hall), 0, 0.55);

        step("Mastering", 0.88f);
        Finish(mix);
        return mix;
    }

    // ---------- Instruments ----------

    static SongStereo MixDrums(SongScore score, SongDrumStems drums, SongStereo mix, SongStereo room, SongStereo hall)
    {
        drums.Kick.Filter(() => SongFilter.HighPass(34)).Filter(() => SongFilter.Peak(62, 2.5, 1.1)).Filter(() => SongFilter.Peak(330, -5, 0.9)).Filter(() => SongFilter.Peak(4200, 3, 0.9));
        drums.Snare.Filter(() => SongFilter.HighPass(95)).Filter(() => SongFilter.Peak(200, 1.5, 1.2)).Filter(() => SongFilter.Peak(480, -3, 1.2)).Filter(() => SongFilter.Peak(5200, 2.5, 0.8));
        drums.Toms.Filter(() => SongFilter.HighPass(55)).Filter(() => SongFilter.Peak(420, -5, 0.9)).Filter(() => SongFilter.Peak(4000, 3, 0.9));
        drums.Cymbals.Filter(() => SongFilter.HighPass(420)).Filter(() => SongFilter.Peak(3200, -2.5, 0.9));

        SongStereo bus = new SongStereo(mix.Length);
        Add("grosse caisse", drums.Kick, KickLevel, bus);
        Add("caisse claire", drums.Snare, SnareLevel, bus, room, 0.45);
        hall.Add(drums.Snare, 0, 0.10);
        Add("toms", drums.Toms, TomLevel, bus, room, 0.35);
        hall.Add(drums.Toms, 0, 0.08);
        Add("cymbales", drums.Cymbals, CymbalLevel, bus, room, 0.15);

        // Compression parallèle : une copie écrasée donne du corps, l'original garde le claquant.
        SongStereo crushed = new SongStereo((float[])bus.L.Clone(), (float[])bus.R.Clone());
        SongMix.Compress(crushed, -26, 8, 4, 70, 9);
        bus.Add(crushed, 0, 0.22);
        SongMix.Warm(bus, 2);

        Automate(bus, score, s => s.DrumDb);
        if (Listen != null) Listen("batterie", bus);
        mix.Add(bus, 0, 1);
        return drums.Kick;
    }

    /// <summary>
    /// Deux guitares jouées séparément, une de chaque côté : le « mur » de guitares. Dans les refrains,
    /// deux autres s'ajoutent un peu plus près du centre, avec un autre ampli.
    /// </summary>
    static SongStereo Guitars(SongScore score, int length)
    {
        SongStereo all = new SongStereo(length);
        all.Add(Guitar(score.Guitar, length, 11, 27, SongCabinet.MetalImpulse(5)), 0, 1, -0.96);
        all.Add(Guitar(score.Guitar2, length, 12, 28.5, SongCabinet.MetalImpulse(6)), 0, 1, 0.96);
        all.Add(Guitar(InWall(score, score.Guitar), length, 13, 23, SongCabinet.ThickImpulse(7)), 0, 0.62, -0.7);
        all.Add(Guitar(InWall(score, score.Guitar2), length, 14, 24, SongCabinet.ThickImpulse(8)), 0, 0.62, 0.7);
        return all;
    }

    public static float[] Guitar(List<SongStrum> part, int length, int seed, double drive, float[] cabinet)
    {
        // Une guitare tombe pile sur la grille, sa doublure peut avoir une ou deux millisecondes de retard.
        float[] sound = new SongPlayer { Seed = seed, Detune = 4, Looseness = seed == 11 ? 0.3 : 1.5 }.Play(part, length);
        new SongAmp { Drive = drive, Tight = 125 }.Run(sound);
        sound = SongFft.Convolve(sound, cabinet);
        SongFilter.HighPass(82, 0.8).Run(sound);
        return sound;
    }

    static List<SongStrum> InWall(SongScore score, List<SongStrum> part)
    {
        List<SongStrum> kept = new List<SongStrum>();
        for (int i = 0; i < score.Sections.Length; i++)
        {
            if (!score.Sections[i].Wall) continue;
            double from = score.StartOf(i) - 0.001, to = score.StartOf(i + 1) - 0.001;
            foreach (SongStrum strum in part)
                if (strum.Time >= from && strum.Time < to) kept.Add(strum);
        }
        return kept;
    }

    static SongStereo Bass(SongScore score, int length)
    {
        float[] low = new SongPlayer { Seed = 31, Detune = 1, Looseness = 0.2, OpenString = 28, Open = SongPluck.Bass, Muted = SongPluck.BassMuted }.Play(score.Bass, length);
        float[] grit = (float[])low.Clone();

        // Le grave reste propre et régulier...
        SongFilter.LowPass(190).Run(low);
        SongFilter.LowPass(260).Run(low);
        SongStereo clean = new SongStereo(low, (float[])low.Clone());
        SongMix.Compress(clean, -16, 5, 6, 120, 0);

        // ... et le haut de la basse grogne pour qu'on l'entende entre les guitares.
        new SongAmp { Drive = 17, Tight = 200, Push = 3, Smooth = 4200 }.Run(grit);
        SongFilter.HighPass(230).Run(grit);
        SongFilter.Peak(900, 3, 0.9).Run(grit);
        SongFilter.LowPass(4200).Run(grit);

        SongMix.SetLoudness(clean, -20);
        SongStereo dirt = SongMix.SetLoudness(new SongStereo(grit, (float[])grit.Clone()), -24.5);
        clean.Add(dirt, 0, 1);
        clean.Filter(() => SongFilter.HighPass(33));
        return clean;
    }

    static SongStereo Lead(SongScore score, int length)
    {
        float[] first = new SongSoloist { Seed = 41 }.Play(score.Lead, length);
        float[] second = new SongSoloist { Seed = 42, VibratoHz = 5.3 }.Play(score.Lead2, length);
        SongStereo both = new SongStereo(length);

        foreach (float[] part in new[] { first, second })
            new SongAmp { Drive = 25, Tight = 220, Push = 5, Smooth = 4600 }.Run(part);

        both.Add(SongFft.Convolve(first, SongCabinet.LeadImpulse(61)), 0, 1.0, -0.25);
        both.Add(SongFft.Convolve(second, SongCabinet.LeadImpulse(62)), 0, 0.72, 0.35);
        return both;
    }

    static void Voices(SongScore score, SongStereo mix, SongStereo hall)
    {
        SongStereo screams = new SongStereo(mix.Length), saws = new SongStereo(mix.Length), effects = new SongStereo(mix.Length);
        int screamCount = 0, sawCount = 0;

        foreach (SongSpan v in score.Voices)
        {
            int at = SongDsp.Samples(v.Time);
            if (v.Kind == 'S') { screams.Add(SongVoices.Scream(v.Length, screamCount, 3 + screamCount * 6), at, 1); screamCount++; }
            else { saws.Add(SongVoices.Chainsaw(v.Length, score.Step * (sawCount == 0 ? 8 : 4), 3 + sawCount * 4), at, 1); sawCount++; }
        }

        for (int i = 0; i < score.Effects.Count; i++)
            effects.Add(SongEffects.Make(score.Effects[i].Kind, score.Effects[i].Length, i), SongDsp.Samples(score.Effects[i].Time), 1);

        Add("cri", screams, ScreamLevel, mix);
        hall.Add(screams, 0, 0.16);
        mix.Add(SongMix.Echo(screams, score.Step * 2, 0.25, 3000), 0, 0.16);
        Add("tronçonneuse", saws, ChainsawLevel, mix);
        hall.Add(saws, 0, 0.05);
        Add("effets", effects, EffectLevel, mix);
        hall.Add(effects, 0, 0.12);
    }

    // ---------- Console ----------

    /// <summary>Règle une piste à son volume, l'ajoute au mixage et en envoie une part à la réverbération.</summary>
    public static void Add(string name, SongStereo stem, double lufs, SongStereo bus, SongStereo send = null, double amount = 0)
    {
        SongMix.SetLoudness(stem, lufs);
        if (Listen != null) Listen(name, stem);
        bus.Add(stem, 0, 1);
        if (send != null) send.Add(stem, 0, amount);
    }

    /// <summary>Applique le volume propre à chaque passage, avec une transition de 30 ms.</summary>
    static void Automate(SongStereo stem, SongScore score, Func<SongSection, double> db)
    {
        double gain = SongDsp.Gain(db(score.Sections[0])), glide = 1.0 / (0.03 * SongDsp.Rate);
        int section = 0, next = SongDsp.Samples(score.StartOf(1));

        for (int i = 0; i < stem.Length; i++)
        {
            while (i >= next && section + 1 < score.Sections.Length)
            {
                section++;
                next = section + 1 < score.Sections.Length ? SongDsp.Samples(score.StartOf(section + 1)) : int.MaxValue;
            }
            gain += (SongDsp.Gain(db(score.Sections[section])) - gain) * glide;
            stem.L[i] = (float)(stem.L[i] * gain);
            stem.R[i] = (float)(stem.R[i] * gain);
        }
    }

    static void Finish(SongStereo mix)
    {
        mix.Filter(() => SongFilter.HighPass(28));
        SongMix.Compress(mix, -14, 2, 25, 160, 1);
        SongMix.Warm(mix, 1.5);
        FadeOut(mix, 2.4);
        SongMix.Master(mix, MasterLoudness, Ceiling);
    }

    static void FadeOut(SongStereo mix, double seconds)
    {
        int fade = SongDsp.Samples(seconds);
        for (int i = 0; i < fade; i++)
        {
            double t = i / (double)fade, gain = t * t * (3 - 2 * t);
            int at = mix.Length - 1 - i;
            if (at < 0) break;
            mix.L[at] = (float)(mix.L[at] * gain);
            mix.R[at] = (float)(mix.R[at] * gain);
        }
    }
}
