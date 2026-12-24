using System;
using System.Collections.Generic;

/// <summary>
/// Un passage du morceau (intro, couplet, refrain...), écrit mesure par mesure dans une grille de 16 cases :
/// une case = une double croche. Les espaces et les « | » ne servent qu'à la lisibilité.
/// Une piste qui a moins de lignes que le passage n'a de mesures recommence au début ; une piste absente se tait.
/// </summary>
public sealed class SongSection
{
    public string Name;
    public int Bars;

    /// <summary>
    /// Tablature. « 3 » = accord de puissance à la case 3 de la corde grave, « 3m » = le même étouffé avec la paume,
    /// « G2 » = une note seule, « G2m » = la même étouffée, « . » = on laisse sonner, « - » = silence.
    /// </summary>
    public string[] Guitar;
    /// <summary>Deuxième guitare. Absente = elle double la première.</summary>
    public string[] Guitar2;
    /// <summary>Basse. Absente = elle suit la guitare une octave plus bas.</summary>
    public string[] Bass;

    /// <summary>Mélodie : « B4 » note pincée, « B4/ » en glissant depuis la précédente, « B4^ » en tirant la corde.</summary>
    public string[] Lead;
    /// <summary>Deuxième voix de la mélodie.</summary>
    public string[] Lead2;

    /// <summary>Batterie. x = normal, X = fort, o = effleuré, 1 à 9 = force exacte.</summary>
    public string[] Kick, Snare;
    /// <summary>1 = tom aigu, 2 = médium, 3 = grave, 4 = tom basse.</summary>
    public string[] Toms;
    /// <summary>x = charleston fermé, h = entrouvert, o = ouvert, r = ride, b = cloche de la ride, s = baguettes.</summary>
    public string[] Hats;
    /// <summary>L et R = crash gauche et droite, B = les deux, C = china. En minuscule : plus doux.</summary>
    public string[] Cymbals;

    /// <summary>Longs sons : S = cri, T = tronçonneuse, puis « = » tant que le son dure.</summary>
    public string[] Voice;
    /// <summary>R = montée de bruit, V = cymbale à l'envers, B = impact, D = chute de grave, puis « = » tant que ça dure.</summary>
    public string[] Effects;

    /// <summary>Actions demandées au joueur : T = tir, D = dash, F = finisher. Les longs sons s'ajoutent tout seuls.</summary>
    public string[] Beats;

    /// <summary>Volume des guitares pour ce passage, en décibels.</summary>
    public double GuitarDb;
    /// <summary>Quatre guitares au lieu de deux : à réserver aux moments où tout doit s'ouvrir.</summary>
    public bool Wall;
    /// <summary>Volume de la batterie pour ce passage, en décibels.</summary>
    public double DrumDb;
}

/// <summary>Un son qui a un début et une durée : cri, tronçonneuse, effet.</summary>
public struct SongSpan
{
    public char Kind;
    public double Time, Length;
}

/// <summary>Une action attendue du joueur, à écrire dans beats.txt.</summary>
public struct SongBeat
{
    public double Time, Length;
    /// <summary>Shoot, Dash, Finisher, Scream ou Chainsaw.</summary>
    public string Label;
}

/// <summary>Traduit la partition (du texte) en événements placés dans le temps.</summary>
public sealed class SongScore
{
    public const int Cells = 16;

    public readonly double Step, Start;
    public readonly SongSection[] Sections;
    public readonly int Bars;

    public readonly List<SongStrum> Guitar = new List<SongStrum>(), Guitar2 = new List<SongStrum>(), Bass = new List<SongStrum>();
    public readonly List<SongNote> Lead = new List<SongNote>(), Lead2 = new List<SongNote>();
    public readonly List<SongHit> Drums = new List<SongHit>();
    public readonly List<SongSpan> Voices = new List<SongSpan>(), Effects = new List<SongSpan>();
    public readonly List<SongBeat> Beats = new List<SongBeat>();

    /// <param name="bpm">Tempo en noires par minute.</param>
    /// <param name="start">Secondes de silence avant la première mesure.</param>
    public SongScore(SongSection[] sections, double bpm, double start)
    {
        Sections = sections;
        Step = 60.0 / bpm / 4.0;
        Start = start;
        foreach (SongSection s in sections) Bars += s.Bars;

        ReadGuitar(Tokens(s => s.Guitar, "guitare"), Guitar, 40, true);
        ReadGuitar(Tokens(s => s.Guitar2 ?? s.Guitar, "guitare 2"), Guitar2, 40, true);
        ReadGuitar(Tokens(s => s.Bass ?? s.Guitar, "basse"), Bass, 28, false);
        ReadMelody(Tokens(s => s.Lead, "solo"), Lead);
        ReadMelody(Tokens(s => s.Lead2, "solo 2"), Lead2);

        ReadDrums();
        ReadSpans(Grid(s => s.Voice, "voix"), Voices);
        ReadSpans(Grid(s => s.Effects, "effets"), Effects);
        ReadBeats(Grid(s => s.Beats, "beats"));
    }

    /// <summary>Instant de la case numéro « cell » depuis le début du morceau, en secondes.</summary>
    public double TimeOf(int cell) { return Start + cell * Step; }

    /// <summary>Instant où commence un passage.</summary>
    public double StartOf(int section)
    {
        int bars = 0;
        for (int i = 0; i < section && i < Sections.Length; i++) bars += Sections[i].Bars;
        return TimeOf(bars * Cells);
    }

    // ---------- Lecture des lignes ----------

    // Met bout à bout toutes les mesures d'une piste de tablature : une note peut ainsi durer d'une mesure à l'autre.
    List<string> Tokens(Func<SongSection, string[]> track, string name)
    {
        List<string> all = new List<string>();
        foreach (SongSection section in Sections)
        {
            string[] lines = track(section);
            for (int bar = 0; bar < section.Bars; bar++)
            {
                if (lines == null)
                {
                    for (int i = 0; i < Cells; i++) all.Add(i == 0 ? "-" : ".");
                    continue;
                }

                string[] tokens = lines[bar % lines.Length].Split(new[] { ' ', '|' }, StringSplitOptions.RemoveEmptyEntries);
                Check(tokens.Length, section, name, bar, lines[bar % lines.Length]);
                all.AddRange(tokens);
            }
        }
        return all;
    }

    // Même chose pour les grilles où chaque case est un seul caractère.
    string Grid(Func<SongSection, string[]> track, string name)
    {
        System.Text.StringBuilder all = new System.Text.StringBuilder();
        foreach (SongSection section in Sections)
        {
            string[] lines = track(section);
            for (int bar = 0; bar < section.Bars; bar++)
            {
                string line = lines == null ? new string('.', Cells) : lines[bar % lines.Length].Replace(" ", "").Replace("|", "");
                Check(line.Length, section, name, bar, line);
                all.Append(line);
            }
        }
        return all.ToString();
    }

    static void Check(int length, SongSection section, string track, int bar, string line)
    {
        if (length != Cells)
            throw new FormatException("« " + section.Name + " », piste " + track + ", mesure " + (bar + 1) + " : il faut " + Cells + " cases, il y en a " + length + " dans « " + line + " ».");
    }

    void ReadGuitar(List<string> tokens, List<SongStrum> strums, int openString, bool chords)
    {
        for (int i = 0; i < tokens.Count; i++)
        {
            string token = tokens[i];
            if (token == "." || token == "-") continue;

            int end = i + 1;
            while (end < tokens.Count && tokens[end] == ".") end++;

            bool muted = token.EndsWith("m");
            string pitch = muted ? token.Substring(0, token.Length - 1) : token;
            double[] notes;

            if (char.IsDigit(pitch[0]))
            {
                double root = openString + int.Parse(pitch);
                notes = !chords ? new[] { root } : muted ? new[] { root, root + 7 } : new[] { root, root + 7, root + 12 };
            }
            else
            {
                // La basse lit la même tablature que la guitare, une octave plus bas.
                notes = new[] { Midi(pitch) - (chords ? 0 : 12) };
            }

            strums.Add(new SongStrum
            {
                Time = TimeOf(i), Length = (end - i) * Step, Notes = notes, Muted = muted,
                Strength = i % 4 == 0 ? 1.0 : 0.92
            });
        }
    }

    void ReadMelody(List<string> tokens, List<SongNote> notes)
    {
        for (int i = 0; i < tokens.Count; i++)
        {
            string token = tokens[i];
            if (token == "." || token == "-") continue;

            int end = i + 1;
            while (end < tokens.Count && tokens[end] == ".") end++;

            notes.Add(new SongNote
            {
                Time = TimeOf(i), Length = (end - i) * Step, Midi = Midi(token.TrimEnd('/', '^')),
                Slide = token.EndsWith("/"), Pull = token.EndsWith("^")
            });
        }
    }

    /// <summary>« E2 », « F#3 », « Bb4 » vers le numéro MIDI de la note.</summary>
    public static double Midi(string name)
    {
        int note = "C.D.EF.G.A.B".IndexOf(name[0]);
        int i = 1;
        if (name[i] == '#') { note++; i++; }
        else if (name[i] == 'b') { note--; i++; }
        return note + 12 * (int.Parse(name.Substring(i)) + 1);
    }

    void ReadDrums()
    {
        AddDrum(Grid(s => s.Kick, "grosse caisse"), c => SongDrum.Kick);
        AddDrum(Grid(s => s.Snare, "caisse claire"), c => SongDrum.Snare);

        AddDrum(Grid(s => s.Toms, "toms"), c => c == '1' ? SongDrum.TomHigh : c == '2' ? SongDrum.TomMid : c == '3' ? SongDrum.TomLow : SongDrum.TomFloor, 0.95);

        AddDrum(Grid(s => s.Hats, "charleston"), c =>
            c == 'h' ? SongDrum.HatHalf : c == 'o' ? SongDrum.HatOpen : c == 'r' ? SongDrum.Ride :
            c == 'b' ? SongDrum.Bell : c == 's' ? SongDrum.Stick : SongDrum.HatClosed, 0.85);

        string cymbals = Grid(s => s.Cymbals, "cymbales");
        AddDrum(cymbals.Replace('B', 'L').Replace('b', 'l'), c => char.ToUpper(c) == 'L' ? SongDrum.CrashLeft : char.ToUpper(c) == 'C' ? SongDrum.China : SongDrum.CrashRight, 0, true);
        AddDrum(OnlyBoth(cymbals), c => SongDrum.CrashRight, 0, true);

        Drums.Sort((a, b) => a.Time.CompareTo(b.Time));
    }

    static string OnlyBoth(string cymbals)
    {
        char[] c = cymbals.ToCharArray();
        for (int i = 0; i < c.Length; i++) if (c[i] != 'B' && c[i] != 'b') c[i] = '.';
        return new string(c);
    }

    void AddDrum(string grid, Func<char, SongDrum> which, double fixedStrength = 0, bool caseIsStrength = false)
    {
        for (int i = 0; i < grid.Length; i++)
        {
            char c = grid[i];
            if (c == '.') continue;

            double strength = caseIsStrength ? (char.IsUpper(c) ? 1.0 : 0.62)
                : fixedStrength > 0 ? fixedStrength * (i % 4 == 0 ? 1.0 : 0.82)
                : c == 'X' ? 1.0 : c == 'x' ? 0.82 : c == 'o' ? 0.30 : (c - '0') / 9.0;

            SongDrum drum = which(c);
            // Coups de grosse caisse serrés (double pédale) : version plus courte, pour qu'ils restent détachés.
            if (drum == SongDrum.Kick && ((i > 0 && grid[i - 1] != '.') || (i + 1 < grid.Length && grid[i + 1] != '.')))
                drum = SongDrum.KickTight;

            Drums.Add(new SongHit { Drum = drum, Time = TimeOf(i), Strength = strength });
        }
    }

    void ReadSpans(string grid, List<SongSpan> spans)
    {
        for (int i = 0; i < grid.Length; i++)
        {
            if (grid[i] == '.' || grid[i] == '=') continue;
            int end = i + 1;
            while (end < grid.Length && grid[end] == '=') end++;
            spans.Add(new SongSpan { Kind = grid[i], Time = TimeOf(i), Length = (end - i) * Step });
        }
    }

    void ReadBeats(string grid)
    {
        for (int i = 0; i < grid.Length; i++)
        {
            string label = grid[i] == 'T' ? "Shoot" : grid[i] == 'D' ? "Dash" : grid[i] == 'F' ? "Finisher" : null;
            if (label != null) Beats.Add(new SongBeat { Time = TimeOf(i), Label = label });
            else if (grid[i] != '.') throw new FormatException("Action inconnue dans les beats : « " + grid[i] + " ».");
        }

        foreach (SongSpan voice in Voices)
            Beats.Add(new SongBeat { Time = voice.Time, Length = voice.Length, Label = voice.Kind == 'S' ? "Scream" : "Chainsaw" });

        Beats.Sort((a, b) => a.Time.CompareTo(b.Time));
    }
}
