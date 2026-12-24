using System;

/// <summary>
/// La boucle des menus : même univers que « Pulp Riff », en plus lent et plus sombre. 100 à la noire, 16 mesures.
/// Elle est jouée deux fois de suite et on garde la deuxième : les notes et les échos de la fin
/// débordent donc naturellement sur le début, et la reprise ne s'entend pas.
/// </summary>
public static class SongMenuLoop
{
    const double Bpm = 100;
    const double Loudness = -17, Ceiling = -2;

    // Volume de chaque instrument, en LUFS.
    const double PadLevel = -24.5, BassLevel = -20.5, PluckLevel = -26.5, GuitarLevel = -24.0, LeadLevel = -25.0;
    const double KickLevel = -23.5, SnareLevel = -26.5, CymbalLevel = -31.5;

    // Une ligne par mesure : note de la basse, puis accord de la nappe (l'arpège pioche dedans).
    static readonly string[] Chords =
    {
        "E1 E3 G3 B3 F#4", "E1 E3 G3 B3 F#4", "C2 E3 G3 C4 D4", "D2 F#3 A3 D4 E4",
        "E1 E3 G3 B3 F#4", "G1 D3 G3 B3 F#4", "A1 E3 A3 C4 G4", "B1 F#3 A3 B3 D#4",
        "E1 E3 G3 B3 F#4", "G1 D3 G3 B3 F#4", "C2 E3 G3 C4 D4", "D2 F#3 A3 D4 E4",
        "A1 E3 A3 C4 G4", "C2 E3 G3 C4 G4", "B1 F#3 B3 E4 F#4", "B1 F#3 A3 B3 D#4"
    };

    // Force de chaque croche de basse, et note de l'accord jouée par l'arpège à chaque double croche.
    static readonly double[] BassPulse = { 1.0, 0.62, 0.80, 0.62, 0.92, 0.62, 0.80, 0.70 };
    static readonly int[] PluckOrder = { 0, 2, 1, 3, 2, 0, 3, 1, 0, 2, 3, 1, 2, 3, 0, 2 };

    static readonly SongSection[] Sections =
    {
        new SongSection
        {
            Name = "Nuit", Bars = 4,
            Guitar = new[]
            {
                "0m . . .  | . . 0m . | . . . . | 0m . 0m .",
                "0m . . .  | . . 0m . | . . . . | .  . .  .",
                "8m . . .  | . . 8m . | . . . . | 8m . 8m .",
                "10m . . . | . . 10m . | . . . . | . . . ."
            },
            Kick = new[] { "x... .... x... ....", "x... .... x..o ....", "x... .... x... ....", "x... .... x..o ..o." },
            Hats = new[] { ".... x... .... x...", ".... x... .... x.x." }
        },
        new SongSection
        {
            Name = "Route", Bars = 4,
            Guitar = new[]
            {
                "0m . . 0m | . . 0m . | . . 0m . | 0m . 0m .",
                "3m . . 3m | . . 3m . | . . 3m . | 3m . 3m .",
                "5m . . 5m | . . 5m . | . . 5m . | 5m . 5m .",
                "7m . . 7m | . . 7m . | . . 7m . | 7m 7m 7m 7m"
            },
            Kick  = new[] { "x... ..x. x... ....", "x... ..x. x... ...o" },
            Snare = new[] { ".... 6... .... 6...", ".... 6... .... 6...", ".... 6... .... 6...", ".... 6... .... 6.34" },
            Hats  = new[] { "x.x. x.x. x.x. x.h." }
        },
        new SongSection
        {
            Name = "Néons", Bars = 7,
            Guitar = new[]
            {
                "0  . . . | . . . .  | 0m . . 0m | . . 0m .",
                "3  . . . | . . . .  | 3m . . 3m | . . 3m .",
                "8  . . . | . . . .  | 8m . . 8m | . . 8m .",
                "10 . . . | . . . .  | 10m . . 10m | . . 10m .",
                "5  . . . | . . . .  | 5m . . 5m | . . 5m .",
                "8  . . . | . . . .  | 8m . . 8m | . . 8m .",
                "7  . . . | . . . .  | 7m . . 7m | . . 7m ."
            },
            // Le thème du refrain, joué deux fois plus lentement, comme un souvenir.
            Lead = new[]
            {
                "G5 . . . | . . . . | F#5 . . . | E5 . . .",
                "B4 . . . | . . . . | .   . . . | D5 . . .",
                "E5/ . . . | . . . . | .  . . . | G5 . . .",
                "F#5 . . . | . . . . | D5 . . . | .  . . .",
                "E5 . . . | . . . . | C5 . . . | A4 . . .",
                "E5 . . . | . . . . | D5 . . . | C5 . . .",
                "B4 . . . | . . . . | E5 . . . | F#5 . . ."
            },
            Kick    = new[] { "x... ..x. x... ....", "x... ..x. x... ..x." },
            Snare   = new[] { ".... 7... .... 7..." },
            Hats    = new[] { "x.x. x.x. x.x. x.h." },
            Cymbals = new[] { "l... .... .... ....", ".... .... .... ....", ".... .... .... ....", ".... .... .... ....", "r... .... .... ....", ".... .... .... ....", ".... .... .... ...." }
        },
        new SongSection
        {
            Name = "Retour", Bars = 1,
            Guitar = new[] { "7m . . 7m | . . 7m . | . . . . | . . . ." },
            Lead   = new[] { "D#5/ . . . | . . . . | . . . . | - . . ." },
            Kick   = new[] { "x... ..x. .... ...." },
            Snare  = new[] { ".... 6... .... ...." },
            Hats   = new[] { "x.x. x.x. x... x..." }
        }
    };

    public static SongStereo Render(Action<string, float> progress = null)
    {
        Action<string, float> step = progress ?? ((text, done) => { });
        SongSection[] twice = new SongSection[Sections.Length * 2];
        for (int i = 0; i < twice.Length; i++) twice[i] = Sections[i % Sections.Length];

        SongScore score = new SongScore(twice, Bpm, 0);
        int loop = SongDsp.Samples(score.TimeOf(score.Bars * SongScore.Cells / 2)), length = loop * 2;
        SongStereo mix = new SongStereo(length), room = new SongStereo(length), hall = new SongStereo(length);

        step("Menu : batterie", 0.05f);
        SongDrumStems drums = SongDrummer.Play(score.Drums, length, 77);
        drums.Kick.Filter(() => SongFilter.HighPass(36)).Filter(() => SongFilter.Peak(330, -5, 0.9)).Filter(() => SongFilter.LowPass(5000));
        drums.Snare.Filter(() => SongFilter.HighPass(110)).Filter(() => SongFilter.LowPass(6500));
        drums.Cymbals.Filter(() => SongFilter.HighPass(500)).Filter(() => SongFilter.LowPass(9500));
        SongStudio.Add("menu grosse caisse", drums.Kick, KickLevel, mix, room, 0.08);
        SongStudio.Add("menu caisse claire", drums.Snare, SnareLevel, mix, hall, 0.45);
        SongStudio.Add("menu cymbales", drums.Cymbals, CymbalLevel, mix, room, 0.2);

        step("Menu : synthés", 0.25f);
        Synths(score, drums.Kick, mix, hall);

        step("Menu : guitares", 0.5f);
        SongStereo guitars = new SongStereo(length);
        guitars.Add(SongStudio.Guitar(score.Guitar, length, 15, 22, SongCabinet.ThickImpulse(5)), 0, 1, -0.9);
        guitars.Add(SongStudio.Guitar(score.Guitar2, length, 16, 23, SongCabinet.ThickImpulse(6)), 0, 1, 0.9);
        guitars.Filter(() => SongFilter.LowPass(4200));
        SongStudio.Add("menu guitares", guitars, GuitarLevel, mix, hall, 0.10);

        step("Menu : solo", 0.7f);
        float[] melody = new SongSoloist { Seed = 43, VibratoHz = 5.0 }.Play(score.Lead, length);
        new SongAmp { Drive = 14, Tight = 180, Push = 3, Smooth = 3600 }.Run(melody);
        SongStereo lead = new SongStereo(length);
        lead.Add(SongFft.Convolve(melody, SongCabinet.LeadImpulse(63)), 0, 1, 0.12);
        SongStudio.Add("menu solo", lead, LeadLevel, mix, hall, 0.45);
        mix.Add(SongMix.Echo(lead, score.Step * 3, 0.45, 2600), 0, 0.42);

        step("Menu : réverbération", 0.85f);
        mix.Add(new SongReverb { Seconds = 0.6, PreDelay = 0.005, Size = 0.6 }.Run(room), 0, 0.4);
        mix.Add(new SongReverb { Seconds = 2.8, PreDelay = 0.03, Damping = 3800, LowCut = 280, Size = 1.4 }.Run(hall), 0, 0.6);

        step("Menu : mastering", 0.95f);
        mix.Filter(() => SongFilter.HighPass(30));
        SongMix.Compress(mix, -18, 1.8, 30, 200, 0);
        SongMix.Master(mix, Loudness, Ceiling);
        return SecondPass(mix, loop);
    }

    static void Synths(SongScore score, SongStereo kick, SongStereo mix, SongStereo hall)
    {
        SongStereo pad = new SongStereo(mix.Length), bass = new SongStereo(mix.Length), pluck = new SongStereo(mix.Length);
        double bar = score.Step * SongScore.Cells;

        for (int b = 0; b < score.Bars; b++)
        {
            int inLoop = b % Chords.Length;
            string[] names = Chords[inLoop].Split(' ');
            double root = SongScore.Midi(names[0]), start = score.TimeOf(b * SongScore.Cells);
            double[] chord = new double[names.Length - 1];
            for (int i = 0; i < chord.Length; i++) chord[i] = SongScore.Midi(names[i + 1]);

            pad.Add(SongSynth.Pad(chord, bar, inLoop), SongDsp.Samples(start), 1);

            for (int i = 0; i < BassPulse.Length; i++)
            {
                double note = i == 7 ? root + 12 : root;
                bass.Add(SongSynth.Bass(note, score.Step * 1.85, BassPulse[i]), SongDsp.Samples(start + i * 2 * score.Step), 1);
            }

            for (int i = 0; i < SongScore.Cells; i++)
            {
                // L'arpège s'éclaire jusqu'au milieu de la boucle puis s'assombrit : à la reprise, il est comme au début.
                double open = 0.5 - 0.5 * Math.Cos(2 * Math.PI * (inLoop + i / 16.0) / Chords.Length);
                float[] sound = SongSynth.Pluck(chord[PluckOrder[i]] + 12, open, (i % 4 == 0 ? 1.0 : 0.7) * (0.45 + 0.55 * open));
                pluck.Add(sound, SongDsp.Samples(start + i * score.Step), 1, (i & 1) == 0 ? -0.45 : 0.45);
            }
        }

        // La nappe et la basse plongent à chaque coup de grosse caisse : c'est ce qui les fait « pomper ».
        SongMix.Compress(pad, -34, 3, 3, 220, 0, kick, 0.7);
        SongMix.Compress(bass, -32, 4, 1, 120, 0, kick, 0.8);
        pad.Filter(() => SongFilter.HighPass(130));

        SongStudio.Add("menu nappe", pad, PadLevel, mix, hall, 0.35);
        SongStudio.Add("menu basse", bass, BassLevel, mix);
        SongStudio.Add("menu arpège", pluck, PluckLevel, mix, hall, 0.25);
        mix.Add(SongMix.Echo(pluck, score.Step * 3, 0.45, 3000), 0, 0.5);
    }

    // Garde le deuxième passage. Ses derniers instants rejoignent ceux du premier, que le début prolonge exactement.
    static SongStereo SecondPass(SongStereo mix, int loop)
    {
        SongStereo result = new SongStereo(loop);
        int blend = SongDsp.Samples(0.12);
        for (int i = 0; i < loop; i++)
        {
            float first = (float)SongDsp.Smooth(loop - blend, loop - 1, i);
            result.L[i] = mix.L[loop + i] * (1 - first) + mix.L[i] * first;
            result.R[i] = mix.R[loop + i] * (1 - first) + mix.R[i] * first;
        }
        return result;
    }
}
