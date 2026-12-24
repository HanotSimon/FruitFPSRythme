using System;
using System.Collections.Generic;

/// <summary>Une note de guitare solo.</summary>
public sealed class SongNote
{
    public double Time, Length, Midi;
    /// <summary>Rejoint la note en glissant depuis la précédente, sans repincer la corde.</summary>
    public bool Slide;
    /// <summary>Tire la corde : la note arrive par en dessous.</summary>
    public bool Pull;
    public double Strength = 1;
}

/// <summary>Joue une mélodie note par note, avec glissades, notes tirées et vibrato. Son « nu », avant l'ampli.</summary>
public sealed class SongSoloist
{
    public int Seed = 1;
    public double Detune = 2;
    public double VibratoCents = 26, VibratoHz = 5.6;
    /// <summary>Le vibrato n'arrive que sur les notes tenues, après ce délai.</summary>
    public double VibratoDelay = 0.16;
    public SongPluck Style = SongPluck.Lead;

    public float[] Play(List<SongNote> notes, int length)
    {
        SongRandom random = new SongRandom(Seed);
        SongString guitar = new SongString(SongDsp.Hz(59), 0.10);
        float[] sound = new float[length];
        double tuning = random.Signed() * Detune, struck = 60, from = 60;
        int next = 0;
        SongNote note = null;
        double speed = VibratoHz, depth = VibratoCents, off = 0;

        for (int i = 0; i < length; i++)
        {
            double time = i / (double)SongDsp.Rate;

            if (next < notes.Count && SongDsp.Samples(notes[next].Time) <= i)
            {
                SongNote previous = note;
                note = notes[next++];
                off = random.Signed() * Detune * 0.5;
                speed = VibratoHz * random.Range(0.94, 1.06);
                depth = VibratoCents * random.Range(0.85, 1.15);

                if (note.Slide && previous != null)
                {
                    from = previous.Midi;
                }
                else
                {
                    struck = note.Midi;
                    from = note.Pull ? note.Midi - 2 : note.Midi;
                    guitar.Pluck(SongDsp.Hz(struck + (tuning + off) * 0.01), note.Strength, Style, random);
                }
            }

            if (note == null) continue;

            double t = time - note.Time;
            if (t > note.Length)
            {
                guitar.Mute(0.05);
            }
            else
            {
                double midi = SongDsp.Lerp(from, note.Midi, SongDsp.Smooth(0, note.Pull ? 0.11 : 0.055, t));
                double vibrato = note.Length > 0.25 ? depth * SongDsp.Smooth(VibratoDelay, VibratoDelay + 0.25, t) * Math.Sin(2 * Math.PI * speed * (t - VibratoDelay)) : 0;
                guitar.Bend = Math.Pow(2, (midi - struck + vibrato * 0.01) / 12.0);
            }

            sound[i] = (float)guitar.Next();
        }

        return sound;
    }
}
