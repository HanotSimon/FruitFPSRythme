using System;
using System.Collections.Generic;

/// <summary>Manière de pincer une corde : étouffée, ouverte, chantante...</summary>
public sealed class SongPluck
{
    /// <summary>Secondes avant que le grave s'éteigne.</summary>
    public double Sustain = 7.0;
    /// <summary>Secondes avant que l'aigu (3 kHz) s'éteigne : court = son mat, long = son brillant.</summary>
    public double Shine = 1.5;
    /// <summary>Dureté du médiator, en Hz.</summary>
    public double PickTone = 4500;
    /// <summary>Endroit où on pince, en part de la corde (0,5 = milieu, 0,1 = près du chevalet).</summary>
    public double PickPlace = 0.14;
    /// <summary>Bruit de frottement du médiator.</summary>
    public double PickNoise = 0.2;
    /// <summary>Une corde attaquée fort démarre un peu trop haut puis redescend, en centièmes de demi-ton.</summary>
    public double Tension = 8;

    /// <summary>Accord qui sonne.</summary>
    public static readonly SongPluck Open = new SongPluck();
    /// <summary>« Palm mute » : la paume posée sur les cordes, le « djent » des riffs de metal.</summary>
    public static readonly SongPluck Muted = new SongPluck { Sustain = 0.26, Shine = 0.07, PickTone = 3500, PickPlace = 0.13, PickNoise = 0.35, Tension = 22 };
    /// <summary>Guitare solo, qui chante longtemps.</summary>
    public static readonly SongPluck Lead = new SongPluck { Sustain = 9, Shine = 2.2, PickTone = 3800, PickPlace = 0.2, PickNoise = 0.12, Tension = 6 };
    /// <summary>Basse au médiator.</summary>
    public static readonly SongPluck Bass = new SongPluck { Sustain = 5, Shine = 0.5, PickTone = 3200, PickPlace = 0.2, PickNoise = 0.2, Tension = 14 };
    public static readonly SongPluck BassMuted = new SongPluck { Sustain = 0.7, Shine = 0.12, PickTone = 2600, PickPlace = 0.2, PickNoise = 0.25, Tension = 18 };
}

/// <summary>
/// Une corde vibrante (méthode de Karplus-Strong) : une impulsion tourne en rond dans une boucle
/// dont la longueur donne la note, et s'use un peu à chaque tour comme une vraie corde.
/// </summary>
public sealed class SongString
{
    const int Size = 8192, Mask = Size - 1;

    readonly double[] line = new double[Size];
    int pos;

    double period = 400;        // longueur de la boucle, en échantillons
    double loss, keep;          // usure de l'aigu, part gardée à chaque tour
    double memory, filterDelay;
    double tension;             // écart de hauteur de l'attaque
    static readonly double tensionFall = Math.Exp(-1.0 / (0.035 * SongDsp.Rate));

    readonly double[] pick = new double[4096];
    int pickLength, pickPos;

    /// <summary>Rapport de fréquence appliqué en direct : vibrato, note tirée, glissade.</summary>
    public double Bend = 1.0;

    /// <summary>Retard du micro : il entend la corde deux fois (l'aller et le retour), ce qui colore le son.</summary>
    readonly int pickup;

    public SongString(double openHz, double pickupPlace = 0.085)
    {
        pickup = Math.Max(1, (int)(SongDsp.Rate / openHz * pickupPlace));
    }

    public void Pluck(double hz, double strength, SongPluck style, SongRandom random)
    {
        // Le médiator touche la corde : il étouffe d'abord ce qui sonnait encore.
        Fade(0.2);
        Tune(hz, style.Sustain, style.Shine);
        tension = Math.Pow(2.0, style.Tension * strength / 1200.0) - 1.0;

        // Forme de l'onde d'une corde pincée : un créneau aussi large que la distance entre le médiator
        // et le chevalet. Sa moyenne est nulle, sinon la boucle garderait une composante continue.
        pickLength = Math.Min(pick.Length, (int)period);
        pickPos = 0;
        double c = Math.Exp(-2 * Math.PI * style.PickTone / SongDsp.Rate), one = 0, two = 0;

        for (int i = 0; i < pickLength; i++)
        {
            bool crest = i < period * style.PickPlace;
            double x = crest ? 1 - style.PickPlace : -style.PickPlace;
            if (crest) x += random.Signed() * style.PickNoise;
            one += (x * strength - one) * (1 - c);
            two += (one - two) * (1 - c);
            pick[i] = two;
        }
    }

    /// <summary>Change la note sans pincer : liaisons et glissades du solo.</summary>
    public void Tune(double hz, double sustain, double shine)
    {
        period = SongDsp.Rate / hz;

        // On cherche le filtre qui éteint le grave en « sustain » secondes et l'aigu en « shine » secondes.
        double low = Math.Pow(10, -3.0 / (hz * sustain)), high = Math.Pow(10, -3.0 / (hz * Math.Min(sustain, shine)));
        double w0 = 2 * Math.PI * hz / SongDsp.Rate, w1 = 2 * Math.PI * Math.Max(3000, hz * 3) / SongDsp.Rate;
        double min = 0, max = 0.98;
        for (int i = 0; i < 30; i++)
        {
            loss = (min + max) / 2;
            if (Response(loss, w1) / Response(loss, w0) > high / low) min = loss;
            else max = loss;
        }

        keep = Math.Min(0.99997, low / Response(loss, w0));
        filterDelay = Math.Atan2(loss * Math.Sin(w0), 1 - loss * Math.Cos(w0)) / w0;
    }

    static double Response(double a, double w)
    {
        return (1 - a) / Math.Sqrt(1 + a * a - 2 * a * Math.Cos(w));
    }

    /// <summary>La main se pose sur la corde : elle s'éteint en quelques centièmes de seconde.</summary>
    public void Mute(double seconds = 0.03)
    {
        keep = Math.Min(keep, Math.Pow(10, -3.0 * period / (SongDsp.Rate * seconds)));
    }

    void Fade(double amount)
    {
        for (int i = 0; i < Size; i++) line[i] *= amount;
        memory *= amount;
    }

    public double Next()
    {
        double delay = period / (Bend * (1.0 + tension)) - filterDelay;
        tension *= tensionFall;

        // Lecture entre deux échantillons (interpolation cubique), pour jouer parfaitement juste.
        int whole = (int)delay;
        double f = delay - whole;
        double y0 = line[(pos - whole + 1) & Mask], y1 = line[(pos - whole) & Mask];
        double y2 = line[(pos - whole - 1) & Mask], y3 = line[(pos - whole - 2) & Mask];
        double x = y0 * (-f * (f - 1) * (f - 2) / 6) + y1 * ((f + 1) * (f - 1) * (f - 2) / 2)
                 + y2 * (-(f + 1) * f * (f - 2) / 2) + y3 * ((f + 1) * f * (f - 1) / 6);

        memory = x + (memory - x) * loss;
        double y = memory * keep + 1e-30;
        if (pickPos < pickLength) y += pick[pickPos++];

        line[pos] = y;
        double heard = y - 0.8 * line[(pos - pickup) & Mask];
        pos = (pos + 1) & Mask;
        return heard;
    }
}
