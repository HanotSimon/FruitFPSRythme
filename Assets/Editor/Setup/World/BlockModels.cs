using UnityEngine;

/// <summary>
/// Plateformes, rampes et murs. Tous étirables : ils tiennent dans un cube d'un mètre (x et z de -0,5 à 0,5, y de 0 à 1),
/// et le shader garde des arêtes néon de la même épaisseur à toutes les tailles.
/// </summary>
public static class BlockModels
{
    const float H = 0.5f;

    // ---------- Plateformes ----------

    public static Prop Platform()
    {
        Prop prop = new Prop("Plateforme").Stretch(8f, 1f, 8f);
        prop.Body.mesh.Box(new Vector3(-H, 0f, -H), new Vector3(H, 1f, H));
        prop.Solid(new Vector3(0f, 0.5f, 0f), Vector3.one);
        return prop;
    }

    public static Prop RoundPlatform()
    {
        return Disc("Plateforme ronde", 32, 0f, new Vector3(8f, 1f, 8f));
    }

    public static Prop HexPlatform()
    {
        return Disc("Plateforme hexagonale", 6, 30f, new Vector3(9f, 1f, 9f));
    }

    static Prop Disc(string name, int sides, float turn, Vector3 size)
    {
        Prop prop = new Prop(name).Stretch(size.x, size.y, size.z);
        MeshBuilder b = prop.Body.mesh;
        Vector2[] outline = MeshBuilder.Regular(sides, H, turn);
        Vector3[] low = new Vector3[sides], high = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            low[sides - 1 - i] = new Vector3(outline[i].x, 0f, outline[i].y);
            high[i] = new Vector3(outline[i].x, 1f, outline[i].y);
        }

        // Rond : seulement les cercles du haut et du bas. Hexagone : aussi les arêtes verticales.
        int lit = sides > 12 ? MeshBuilder.Top | MeshBuilder.Bottom : MeshBuilder.All;
        for (int i = 0; i < sides; i++)
        {
            Vector2 p = outline[i], q = outline[(i + 1) % sides];
            b.Quad(new Vector3(q.x, 0f, q.y), new Vector3(p.x, 0f, p.y), new Vector3(p.x, 1f, p.y), new Vector3(q.x, 1f, q.y), lit);
        }

        b.matter = b.matter.With(Pattern.None);
        b.Fan(high);
        b.Fan(low);

        MeshBuilder solid = new MeshBuilder(Matter.Plain);
        solid.Prism(MeshBuilder.Regular(Mathf.Min(sides, 16), H, turn), 0f, 1f);
        prop.SolidShape(solid);
        return prop;
    }

    /// <summary>Monte vers l'avant (+Z).</summary>
    public static Prop Ramp()
    {
        Prop prop = new Prop("Rampe").Stretch(6f, 3f, 10f);
        MeshBuilder b = prop.Body.mesh;
        Wedge(b);
        prop.SolidShape(b);
        return prop;
    }

    static void Wedge(MeshBuilder b)
    {
        Vector3 a = new Vector3(-H, 0f, -H), c = new Vector3(H, 0f, -H), d = new Vector3(H, 0f, H), e = new Vector3(-H, 0f, H);
        Vector3 d1 = d + Vector3.up, e1 = e + Vector3.up;
        b.Quad(a, c, d1, e1);       // pente
        b.Quad(d, e, e1, d1);       // dos
        b.Triangle(d, d1, c);       // côtés
        b.Triangle(e, a, e1);
        b.Quad(e, d, c, a);         // dessous
    }

    /// <summary>Comme un bord de skatepark : plat à l'entrée, de plus en plus raide. Lance le joueur en l'air.</summary>
    public static Prop Kicker()
    {
        const int steps = 10;
        Prop prop = new Prop("Tremplin").Stretch(6f, 3.5f, 7f);
        MeshBuilder b = prop.Body.mesh;
        Vector3[] curve = new Vector3[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            curve[i] = new Vector3(0f, t * t * (0.75f + 0.25f * t), t - H);
        }

        Vector3 x = Vector3.right * H;
        for (int i = 0; i < steps; i++)
        {
            int lit = MeshBuilder.Left | MeshBuilder.Right | (i == steps - 1 ? MeshBuilder.Top : 0) | (i == 0 ? MeshBuilder.Bottom : 0);
            b.Quad(curve[i] - x, curve[i] + x, curve[i + 1] + x, curve[i + 1] - x, lit);

            Vector3 foot0 = new Vector3(0f, 0f, curve[i].z), foot1 = new Vector3(0f, 0f, curve[i + 1].z);
            int side = MeshBuilder.Top | MeshBuilder.Bottom;
            b.Quad(foot0 + x, foot1 + x, curve[i + 1] + x, curve[i] + x, side | (i == steps - 1 ? MeshBuilder.Right : 0));
            b.Quad(foot1 - x, foot0 - x, curve[i] - x, curve[i + 1] - x, side | (i == steps - 1 ? MeshBuilder.Left : 0));
        }

        b.Quad(new Vector3(H, 0f, H), new Vector3(-H, 0f, H), new Vector3(-H, 1f, H), new Vector3(H, 1f, H));
        b.Quad(new Vector3(-H, 0f, H), new Vector3(H, 0f, H), new Vector3(H, 0f, -H), new Vector3(-H, 0f, -H));
        prop.SolidShape(b, false);
        return prop;
    }

    /// <summary>Les marches se voient, mais on monte sur une pente invisible : pas de secousses à pleine vitesse.</summary>
    public static Prop Stairs()
    {
        const int steps = 8;
        Prop prop = new Prop("Escalier").Stretch(6f, 4f, 8f);
        MeshBuilder b = prop.Body.mesh;
        for (int i = 0; i < steps; i++)
        {
            float z0 = (float)i / steps - H, y0 = (float)i / steps, y1 = (i + 1f) / steps;
            // Contremarche, marche, et les deux côtés.
            b.Quad(new Vector3(-H, y0, z0), new Vector3(H, y0, z0), new Vector3(H, y1, z0), new Vector3(-H, y1, z0));
            float z1 = z0 + 1f / steps;
            b.Quad(new Vector3(-H, y1, z0), new Vector3(H, y1, z0), new Vector3(H, y1, z1), new Vector3(-H, y1, z1), MeshBuilder.Left | MeshBuilder.Right);

            bool last = i == steps - 1;
            b.Quad(new Vector3(H, 0f, z0), new Vector3(H, 0f, z1), new Vector3(H, y1, z1), new Vector3(H, y1, z0),
                MeshBuilder.Top | MeshBuilder.Bottom | (last ? MeshBuilder.Right : 0));
            b.Quad(new Vector3(-H, 0f, z1), new Vector3(-H, 0f, z0), new Vector3(-H, y1, z0), new Vector3(-H, y1, z1),
                MeshBuilder.Top | MeshBuilder.Bottom | (last ? MeshBuilder.Left : 0));
        }

        b.Quad(new Vector3(H, 0f, H), new Vector3(-H, 0f, H), new Vector3(-H, 1f, H), new Vector3(H, 1f, H));
        b.Quad(new Vector3(-H, 0f, H), new Vector3(H, 0f, H), new Vector3(H, 0f, -H), new Vector3(-H, 0f, -H));

        // La pente touche le bord de chaque marche. Elle commence une marche avant la première : aucune arête à franchir.
        float s = 1f / steps;
        MeshBuilder slope = new MeshBuilder(Matter.Plain);
        slope.Fan(new[] { new Vector3(H, 0f, -H - s), new Vector3(H, 1f, H - s), new Vector3(H, 1f, H), new Vector3(H, 0f, H) });
        slope.Fan(new[] { new Vector3(-H, 0f, H), new Vector3(-H, 1f, H), new Vector3(-H, 1f, H - s), new Vector3(-H, 0f, -H - s) });
        prop.SolidShape(slope);
        return prop;
    }

    /// <summary>Tablier et garde-corps, dans la longueur (Z).</summary>
    public static Prop Bridge()
    {
        Prop prop = new Prop("Pont").Stretch(5f, 1.4f, 16f);
        MeshBuilder b = prop.Body.mesh;
        const float deck = 0.4f, rail = 0.05f;
        b.Box(new Vector3(-H, 0f, -H), new Vector3(H, deck, H));
        prop.Solid(new Vector3(0f, deck * 0.5f, 0f), new Vector3(1f, deck, 1f));

        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * (H - rail * 0.5f);
            b.matter = Matter.Block.With(Pattern.None);
            b.Box(new Vector3(x - rail * 0.5f, 0.86f, -H), new Vector3(x + rail * 0.5f, 1f, H));
            b.matter = Matter.Plain.Shaded(1.2f);
            for (int i = 0; i <= 8; i++)
            {
                float z = Mathf.Lerp(-H + 0.01f, H - 0.01f, i / 8f);
                b.Box(new Vector3(x - 0.015f, deck, z - 0.006f), new Vector3(x + 0.015f, 0.86f, z + 0.006f), false);
            }

            prop.Solid(new Vector3(x, (1f + deck) * 0.5f, 0f), new Vector3(rail, 1f - deck, 1f));
        }

        return prop;
    }

    // ---------- Murs ----------

    public static Prop Wall()
    {
        return Slab("Mur", new Vector3(10f, 6f, 1f));
    }

    public static Prop LowWall()
    {
        return Slab("Muret", new Vector3(8f, 1.6f, 0.8f));
    }

    static Prop Slab(string name, Vector3 size)
    {
        Prop prop = new Prop(name).Stretch(size.x, size.y, size.z);
        prop.Body.mesh.Box(new Vector3(-H, 0f, -H), new Vector3(H, 1f, H));
        prop.Solid(new Vector3(0f, 0.5f, 0f), Vector3.one);
        return prop;
    }

    /// <summary>Mur penché vers l'arrière : on le remonte en courant ou en wall dash.</summary>
    public static Prop LeaningWall()
    {
        Prop prop = new Prop("Mur incliné").Stretch(10f, 6f, 4f);
        MeshBuilder b = prop.Body.mesh;
        const float top = 0.28f;    // épaisseur du sommet
        Vector3 a = new Vector3(-H, 0f, -H), c = new Vector3(H, 0f, -H), d = new Vector3(H, 0f, H), e = new Vector3(-H, 0f, H);
        Vector3 a1 = new Vector3(-H, 1f, H - top), c1 = new Vector3(H, 1f, H - top), d1 = new Vector3(H, 1f, H), e1 = new Vector3(-H, 1f, H);
        b.Quad(a, c, c1, a1);
        b.Quad(d, e, e1, d1);
        b.Quad(e, a, a1, e1);
        b.Quad(c, d, d1, c1);
        b.Quad(a1, c1, d1, e1);
        b.Quad(e, d, c, a);
        prop.SolidShape(b);
        return prop;
    }

    /// <summary>Mur percé d'un passage au milieu, assez grand pour un fruit.</summary>
    public static Prop Doorway()
    {
        Prop prop = new Prop("Mur percé").Stretch(14f, 10f, 1.5f);
        MeshBuilder b = prop.Body.mesh;
        const float x = 0.2f, y = 0.74f, cut = 0.07f;    // demi-largeur, hauteur et coins coupés du passage
        b.matter = Matter.Block.With(Pattern.None);      // la façade est en plusieurs morceaux : un quadrillage s'y casserait

        for (int side = -1; side <= 1; side += 2)
        {
            // Devant (-Z) puis derrière (+Z) : deux montants et un linteau aux coins coupés.
            Vector3 P(float px, float py) => new Vector3(px * -side, py, H * side);
            b.Quad(P(-H, 0f), P(-x, 0f), P(-x, y - cut * 1.4f), P(-H, y - cut * 1.4f), MeshBuilder.Left | MeshBuilder.Right | MeshBuilder.Bottom);
            b.Quad(P(x, 0f), P(H, 0f), P(H, y - cut * 1.4f), P(x, y - cut * 1.4f), MeshBuilder.Left | MeshBuilder.Right | MeshBuilder.Bottom);
            b.Quad(P(-H, y - cut * 1.4f), P(-x, y - cut * 1.4f), P(-x + cut, y), P(-H, y), MeshBuilder.Left | MeshBuilder.Right);
            b.Quad(P(x, y - cut * 1.4f), P(H, y - cut * 1.4f), P(H, y), P(x - cut, y), MeshBuilder.Left | MeshBuilder.Right);
            b.Quad(P(-H, y), P(-x + cut, y), P(-x + cut, 1f), P(-H, 1f), MeshBuilder.Left | MeshBuilder.Top);
            b.Quad(P(-x + cut, y), P(x - cut, y), P(x - cut, 1f), P(-x + cut, 1f), MeshBuilder.Top | MeshBuilder.Bottom);
            b.Quad(P(x - cut, y), P(H, y), P(H, 1f), P(x - cut, 1f), MeshBuilder.Right | MeshBuilder.Top);
        }

        // Tranches extérieures et tour du passage
        b.Quad(new Vector3(-H, 0f, H), new Vector3(-H, 0f, -H), new Vector3(-H, 1f, -H), new Vector3(-H, 1f, H));
        b.Quad(new Vector3(H, 0f, -H), new Vector3(H, 0f, H), new Vector3(H, 1f, H), new Vector3(H, 1f, -H));
        b.Quad(new Vector3(-H, 1f, -H), new Vector3(H, 1f, -H), new Vector3(H, 1f, H), new Vector3(-H, 1f, H));
        Vector2[] inside = { new Vector2(-x, 0f), new Vector2(-x, y - cut * 1.4f), new Vector2(-x + cut, y), new Vector2(x - cut, y), new Vector2(x, y - cut * 1.4f), new Vector2(x, 0f) };
        for (int i = 0; i < inside.Length - 1; i++)
        {
            Vector2 p = inside[i], q = inside[i + 1];
            b.Quad(new Vector3(p.x, p.y, -H), new Vector3(p.x, p.y, H), new Vector3(q.x, q.y, H), new Vector3(q.x, q.y, -H), MeshBuilder.Left | MeshBuilder.Right);
        }

        float wing = H - x;
        prop.Solid(new Vector3(-H + wing * 0.5f, 0.5f, 0f), new Vector3(wing, 1f, 1f));
        prop.Solid(new Vector3(H - wing * 0.5f, 0.5f, 0f), new Vector3(wing, 1f, 1f));
        prop.Solid(new Vector3(0f, (1f + y) * 0.5f, 0f), new Vector3(x * 2f, 1f - y, 1f));
        return prop;
    }

    public static Prop Pillar()
    {
        Prop prop = new Prop("Pilier").Stretch(2.4f, 10f, 2.4f);
        MeshBuilder b = prop.Body.mesh;
        const float r = 0.36f, foot = 0.06f;
        b.Box(new Vector3(-H, 0f, -H), new Vector3(H, foot, H));
        b.Box(new Vector3(-H, 1f - foot, -H), new Vector3(H, 1f, H));
        b.matter = Matter.Block;
        b.Box(new Vector3(-r, foot, -r), new Vector3(r, 1f - foot, r), false);
        // Une saignée de néon au milieu de chaque face
        b.matter = Matter.Neon;
        for (int i = 0; i < 4; i++)
        {
            using (b.At(Vector3.zero, new Vector3(0f, i * 90f, 0f)))
                b.Quad(new Vector3(-0.035f, 0.12f, -r - 0.004f), new Vector3(0.035f, 0.12f, -r - 0.004f), new Vector3(0.035f, 0.88f, -r - 0.004f), new Vector3(-0.035f, 0.88f, -r - 0.004f));
        }

        prop.Solid(new Vector3(0f, 0.5f, 0f), new Vector3(r * 2f, 1f, r * 2f));
        prop.Solid(new Vector3(0f, foot * 0.5f, 0f), new Vector3(1f, foot, 1f));
        prop.Solid(new Vector3(0f, 1f - foot * 0.5f, 0f), new Vector3(1f, foot, 1f));
        return prop;
    }
}
