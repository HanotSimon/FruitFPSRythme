using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// « PULP RIFF » en tubes néon, façon logo de groupe de metal : lettres anguleuses, pointes qui dépassent, éclair.
/// Il s'ajuste à son rectangle, s'allume lettre par lettre, scintille, et vit avec la musique :
/// régler <see cref="Energy"/> à chaque image et appeler <see cref="Beat"/> sur les temps forts.
/// </summary>
public class NeonLogo : NeonGraphic
{
    [Tooltip("PULP au-dessus de RIFF ; sinon tout sur une ligne.")]
    public bool TwoLines = true;
    [Tooltip("Scintillement des tubes.")]
    public bool Flicker = true;
    public Color FirstWord = NeonStyle.Pink;
    public Color SecondWord = NeonStyle.Cyan;
    public Color BoltColor = NeonStyle.Gold;

    /// <summary>Énergie de la musique, de 0 à 1 : elle gonfle la lueur.</summary>
    [Range(0f, 1f)] public float Energy;

    const float Lean = 0.2f;            // pente des lettres
    const float Tube = 0.12f;          // épaisseur des tubes, pour des lettres de hauteur 1
    const float LetterGap = 0.27f;
    const float WordGap = 0.62f;
    const float LineStep = 1.36f;       // d'une ligne à l'autre

    // Une lettre tient entre 0 et 1 en hauteur. Chaque trait : épaisseur au départ et à l'arrivée, puis ses points.
    class Stroke
    {
        public readonly float Start, End;
        public readonly Vector2[] Points;

        public Stroke(float start, float end, params float[] xy)
        {
            Start = start;
            End = end;
            Points = new Vector2[xy.Length / 2];
            for (int i = 0; i < Points.Length; i++)
                Points[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
        }
    }

    class Letter
    {
        public float X, Y;              // place dans le logo
        public float Width;
        public bool Second;             // deuxième mot
        public Stroke[] Strokes;
        public float Light = 1f;        // allumage du tube, de 0 à 1
        public float Fault;             // temps restant d'une panne
    }

    readonly List<Letter> letters = new List<Letter>();
    Rect bounds;
    bool builtTwoLines;
    float age, beat, strike, nextStrike = 2.5f, nextFault = 3f;
    int boltSeed = 5;
    float boltTimer;

    /// <summary>Un temps fort : le logo grossit et flashe.</summary>
    public void Beat(float strength = 1f)
    {
        beat = Mathf.Max(beat, Mathf.Clamp01(strength));
    }

    /// <summary>L'éclair frappe.</summary>
    public void Strike()
    {
        strike = 1f;
        boltSeed += 13;
    }

    /// <summary>Rejoue l'allumage, lettre par lettre.</summary>
    public void Restart()
    {
        age = 0f;
    }

    // ---------- Les lettres ----------

    void Build()
    {
        builtTwoLines = TwoLines;
        letters.Clear();

        float x = 0f;
        x = Add(x, 0f, false, 0.66f, FirstP());
        x = Add(x, 0f, false, 0.62f, U());
        x = Add(x, 0f, false, 0.54f, L());
        x = Add(x, 0f, false, 0.62f, P());

        float y = 0f;
        if (TwoLines)
        {
            // La deuxième ligne part un peu plus à droite : la diagonale du logo.
            x = 0.62f;
            y = -LineStep;
        }
        else
        {
            x += WordGap - LetterGap;
        }

        x = Add(x, y, true, 0.72f, R());
        x = Add(x, y, true, 0.03f, I());
        x = Add(x, y, true, 0.5f, F());
        Add(x, y, true, 0.5f, LastF());

        bounds = Measure();
    }

    float Add(float x, float y, bool second, float width, Stroke[] strokes)
    {
        letters.Add(new Letter { X = x, Y = y, Width = width, Second = second, Strokes = strokes });
        return x + width + LetterGap;
    }

    // Panses et creux en pointe, bouts affûtés : chaque lettre pourrait blesser.

    static Stroke[] FirstP()
    {
        return new[]
        {
            // La barre du haut part en griffe vers la gauche, le pied descend en lame.
            new Stroke(0f, 1f, -0.85f, 1.42f, -0.24f, 1f, 0.02f, 1f),
            new Stroke(1f, 1f, 0f, 1f, 0.46f, 1f, 0.7f, 0.76f, 0.44f, 0.42f, 0f, 0.42f),
            new Stroke(1f, 0f, 0f, 1f, 0f, 0.1f, -0.16f, -0.72f)
        };
    }

    static Stroke[] P()
    {
        return new[]
        {
            new Stroke(1f, 1f, 0f, 1f, 0.46f, 1f, 0.7f, 0.76f, 0.44f, 0.42f, 0f, 0.42f),
            new Stroke(1f, 0f, 0f, 1f, 0f, 0.1f, -0.07f, -0.26f)
        };
    }

    static Stroke[] U()
    {
        return new[]
        {
            new Stroke(1f, 1f, 0f, 1f, 0f, 0.24f, 0.31f, 0f, 0.62f, 0.24f, 0.62f, 1f),
            new Stroke(0f, 1f, -0.14f, 1.2f, 0f, 0.98f),
            new Stroke(1f, 0f, 0.62f, 0.98f, 0.7f, 1.28f)
        };
    }

    static Stroke[] L()
    {
        return new[]
        {
            new Stroke(0f, 1f, -0.14f, 1.2f, 0f, 0.98f),
            new Stroke(1f, 1f, 0f, 1f, 0f, 0f, 0.3f, 0f),
            new Stroke(1f, 0f, 0.28f, 0f, 0.44f, 0f, 0.66f, 0.26f)
        };
    }

    static Stroke[] R()
    {
        return new[]
        {
            new Stroke(1f, 1f, 0f, 1f, 0.46f, 1f, 0.7f, 0.78f, 0.44f, 0.48f, 0f, 0.48f),
            new Stroke(1f, 0f, 0f, 1f, 0f, 0.1f, -0.07f, -0.26f),
            new Stroke(1f, 0f, 0.24f, 0.48f, 0.56f, 0.08f, 0.86f, -0.4f)
        };
    }

    static Stroke[] I()
    {
        return new[]
        {
            new Stroke(0f, 1f, -0.14f, 1.2f, 0f, 0.98f),
            new Stroke(1f, 0f, 0f, 1f, 0f, 0.1f, -0.07f, -0.26f)
        };
    }

    static Stroke[] F()
    {
        return new[]
        {
            new Stroke(1f, 0.6f, 0f, 1f, 0.5f, 1f),
            new Stroke(1f, 0f, 0f, 0.5f, 0.32f, 0.5f, 0.5f, 0.42f),
            new Stroke(1f, 0f, 0f, 1f, 0f, 0.1f, -0.07f, -0.26f)
        };
    }

    static Stroke[] LastF()
    {
        return new[]
        {
            // La barre du haut file en lame vers la droite, le pied répond à celui du premier P.
            new Stroke(1f, 0f, 0f, 1f, 0.6f, 1f, 1.5f, 1.42f),
            new Stroke(1f, 0f, 0f, 0.5f, 0.4f, 0.5f, 0.78f, 0.34f),
            new Stroke(1f, 0f, 0f, 1f, 0f, 0.1f, 0.2f, -0.72f)
        };
    }

    static Vector2 Slope(Letter letter, Vector2 point)
    {
        return new Vector2(letter.X + point.x + point.y * Lean, letter.Y + point.y);
    }

    Rect Measure()
    {
        Vector2 low = Vector2.one * 99f, high = Vector2.one * -99f;
        foreach (Letter letter in letters)
        {
            foreach (Stroke stroke in letter.Strokes)
            {
                foreach (Vector2 point in stroke.Points)
                {
                    Vector2 p = Slope(letter, point);
                    low = Vector2.Min(low, p);
                    high = Vector2.Max(high, p);
                }
            }
        }

        return Rect.MinMaxRect(low.x - Tube, low.y - Tube, high.x + Tube, high.y + Tube);
    }

    // ---------- Vie ----------

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        age += dt;
        beat = Mathf.MoveTowards(beat, 0f, dt * 4.5f);
        strike = Mathf.MoveTowards(strike, 0f, dt * 3.2f);

        nextStrike -= dt;
        if (nextStrike <= 0f)
        {
            nextStrike = Random.Range(3f, 7f);
            Strike();
        }

        boltTimer += dt;
        if (boltTimer > 0.07f)
        {
            boltTimer = 0f;
            boltSeed += strike > 0f ? 13 : 0;
        }

        UpdateTubes(dt);
        Redraw();
    }

    void UpdateTubes(float dt)
    {
        if (letters.Count == 0)
            return;

        nextFault -= dt;
        if (Flicker && nextFault <= 0f)
        {
            nextFault = Random.Range(1.6f, 5f);
            letters[Random.Range(0, letters.Count)].Fault = Random.Range(0.12f, 0.35f);
        }

        for (int i = 0; i < letters.Count; i++)
        {
            Letter letter = letters[i];
            // Allumage : chaque tube hésite un instant avant de prendre.
            float since = age - i * 0.07f;
            bool lit = since > 0.28f || (since > 0f && Mathf.Repeat(since, 0.09f) > 0.05f);
            if (letter.Fault > 0f)
            {
                letter.Fault -= dt;
                lit &= Mathf.Repeat(letter.Fault, 0.08f) < 0.035f;
            }

            float wave = Flicker ? 0.95f + 0.05f * Mathf.Sin(age * 47f + i * 2.1f) : 1f;
            letter.Light = Mathf.MoveTowards(letter.Light, lit ? wave : 0.12f, dt * 22f);
        }
    }

    // ---------- Dessin ----------

    protected override void Draw(NeonPen pen)
    {
        if (letters.Count == 0 || builtTwoLines != TwoLines)
            Build();

        Rect r = rectTransform.rect;
        if (r.width < 2f || r.height < 2f)
            return;

        float scale = Mathf.Min(r.width / bounds.width, r.height / bounds.height) * (1f + 0.035f * beat);
        pen.Place(r.center - bounds.center * scale, 0f, scale);
        pen.Alpha = color.a;

        float power = Mathf.Clamp01(0.42f + 0.38f * Energy + 0.5f * beat + 0.4f * strike);

        DrawBolt(pen);

        // Trois passes, pour qu'un halo ne passe jamais sur le tube de la lettre voisine.
        foreach (Letter letter in letters)
            Trace(pen, letter, 0, power);
        foreach (Letter letter in letters)
            Trace(pen, letter, 1, power);
        foreach (Letter letter in letters)
            Trace(pen, letter, 2, power);
    }

    void Trace(NeonPen pen, Letter letter, int pass, float power)
    {
        Color neon = letter.Second ? SecondWord : FirstWord;
        float light = letter.Light;

        foreach (Stroke stroke in letter.Strokes)
        {
            for (int i = 0; i < stroke.Points.Length; i++)
            {
                if (i == 0) pen.From(Slope(letter, stroke.Points[i]));
                else pen.To(Slope(letter, stroke.Points[i]));
            }

            switch (pass)
            {
                case 0:     // le halo, large et doux
                    Aura(pen, letter, stroke, NeonStyle.Fade(neon, power * light * 0.17f), 0.5f + 0.22f * power);
                    break;
                case 1:     // le tube
                    pen.Glow(0.13f, 0.75f * light);
                    pen.Stroke(Tube * stroke.Start, Color.Lerp(Color.Lerp(NeonStyle.Background, neon, 0.3f), neon, light), false, Tube * stroke.End);
                    break;
                default:    // le gaz, presque blanc, au cœur
                    pen.Glow(0f, 0f);
                    Color core = Color.Lerp(neon, Color.white, 0.78f + 0.22f * power);
                    pen.Stroke(Tube * 0.36f * stroke.Start, NeonStyle.Fade(core, light), false, Tube * 0.3f * stroke.End);
                    break;
            }
        }
    }

    // Des taches de lumière qui se recouvrent le long du tube : un halo très large resterait net dans les angles.
    static void Aura(NeonPen pen, Letter letter, Stroke stroke, Color light, float radius)
    {
        const float step = 0.26f;
        for (int i = 0; i + 1 < stroke.Points.Length; i++)
        {
            Vector2 a = Slope(letter, stroke.Points[i]), b = Slope(letter, stroke.Points[i + 1]);
            int count = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / step));
            for (int k = 0; k < count; k++)
                pen.Halo(Vector2.Lerp(a, b, (k + 0.5f) / count), radius, light);
        }
    }

    // Derrière les lettres, d'un coin à l'autre : trois longs traits et deux retours, l'éclair des guitares électriques.
    static readonly Vector2[] BoltShape =
    {
        new Vector2(0f, 0f), new Vector2(0.45f, 0.34f), new Vector2(0.36f, -0.3f),
        new Vector2(0.69f, 0.3f), new Vector2(0.58f, -0.34f), new Vector2(1f, 0f)
    };

    void DrawBolt(NeonPen pen)
    {
        float light = Mathf.Clamp01(0.5f + 0.2f * Energy + strike);
        Vector2 a = new Vector2(bounds.xMax - bounds.width * 0.2f, bounds.yMax);
        Vector2 b = new Vector2(bounds.xMin + bounds.width * 0.24f, bounds.yMin);
        Vector2 along = b - a;
        Vector2 across = new Vector2(-along.y, along.x).normalized;
        float width = 0.085f * (1f + 0.6f * strike);

        // Pendant la frappe, ses angles tremblent.
        for (int i = 0; i < BoltShape.Length; i++)
        {
            float shake = strike * 0.09f * (NeonPen.Noise(boltSeed + i * 7) - 0.5f);
            boltPoints[i] = a + along * (BoltShape[i].x + shake * 0.4f) + across * (BoltShape[i].y * 0.75f + shake);
        }

        int last = boltPoints.Length - 1;
        for (int pass = 0; pass < 2; pass++)
        {
            float w = pass == 0 ? width : width * 0.4f;
            Color neon = NeonStyle.Fade(pass == 0 ? BoltColor : Color.Lerp(BoltColor, Color.white, 0.85f), light);
            pen.Glow(0.2f + 0.3f * strike, pass == 0 ? 0.35f + 0.3f * strike : 0f);

            // Affûté aux deux bouts.
            pen.Line(boltPoints[0], boltPoints[1], 0f, neon, w);
            for (int i = 1; i < last; i++)
            {
                if (i == 1) pen.From(boltPoints[i]);
                else pen.To(boltPoints[i]);
            }
            pen.Stroke(w, neon);
            pen.Line(boltPoints[last - 1], boltPoints[last], w, neon, 0f);
        }
    }

    readonly Vector2[] boltPoints = new Vector2[BoltShape.Length];
}
