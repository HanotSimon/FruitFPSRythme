using UnityEngine;

/// <summary>Amplis de guitare : la tête (boutons, enseigne) et les baffles, dont les membranes battent sur le beat.</summary>
public static class AmpModels
{
    const float Width = 4.4f;
    const float CabHeight = 4.2f;
    const float HeadHeight = 1.5f;

    /// <summary>Un ampli complet : une tête posée sur un baffle.</summary>
    public static Prop Amp()
    {
        Prop prop = new Prop("Ampli géant");
        PropPart gold = prop.Add("Facade", Finish.Gold);
        PropPart cones = prop.Add("Membranes", Finish.Ambience);
        Cabinet(prop, cones.mesh, Vector3.zero);
        Head(prop, gold.mesh, new Vector3(0f, CabHeight, 0.1f), true);
        prop.Solid(new Vector3(0f, CabHeight * 0.5f, 0f), new Vector3(Width, CabHeight, 2.2f));
        prop.Solid(new Vector3(0f, CabHeight + HeadHeight * 0.5f, 0.1f), new Vector3(Width, HeadHeight, 1.7f));
        return prop;
    }

    /// <summary>Le mur d'amplis des grands concerts : trois colonnes de deux baffles et leur tête.</summary>
    public static Prop AmpWall()
    {
        Prop prop = new Prop("Mur d'amplis");
        PropPart gold = prop.Add("Facades", Finish.Gold);
        PropPart cones = prop.Add("Membranes", Finish.Ambience);
        for (int i = -1; i <= 1; i++)
        {
            float x = i * (Width + 0.12f), z = i == 0 ? 0f : -0.25f;
            Cabinet(prop, cones.mesh, new Vector3(x, 0f, z), 16);
            Cabinet(prop, cones.mesh, new Vector3(x, CabHeight + 0.02f, z), 16);
            Head(prop, gold.mesh, new Vector3(x, CabHeight * 2f + 0.04f, z + 0.1f), i == 0);
        }

        prop.Solid(new Vector3(0f, CabHeight, -0.1f), new Vector3(Width * 3f + 0.24f, CabHeight * 2f, 2.45f));
        prop.Solid(new Vector3(0f, CabHeight * 2f + HeadHeight * 0.5f, 0f), new Vector3(Width * 3f + 0.24f, HeadHeight, 1.9f));
        return prop;
    }

    /// <summary>Un seul gros caisson de basse, pour poser au sol ou empiler.</summary>
    public static Prop Subwoofer()
    {
        Prop prop = new Prop("Caisson de basse");
        MeshBuilder b = prop.Body.mesh;
        const float s = 3.6f;
        Box(b, new Vector3(0f, s * 0.5f, 0f), new Vector3(s, s, 2.6f));
        Frame(b, new Vector3(0f, s * 0.5f, -1.3f), s, s, 0.2f);
        b.matter = Matter.Dark;
        b.Quad(new Vector3(-s * 0.5f + 0.1f, 0.1f, -1.31f), new Vector3(s * 0.5f - 0.1f, 0.1f, -1.31f), new Vector3(s * 0.5f - 0.1f, s - 0.1f, -1.31f), new Vector3(-s * 0.5f + 0.1f, s - 0.1f, -1.31f));

        PropPart cones = prop.Add("Membranes", Finish.Ambience);
        Speaker(b, cones.mesh, new Vector3(0f, s * 0.5f, -1.34f), 1.24f, 28);
        prop.Solid(new Vector3(0f, s * 0.5f, 0f), new Vector3(s, s, 2.6f));
        return prop;
    }

    // ---------- Pièces ----------

    // Caisse gainée de noir, arêtes rabotées, coins renforcés en acier.
    static void Box(MeshBuilder b, Vector3 center, Vector3 size)
    {
        b.matter = Matter.Plain.Shaded(0.75f);
        b.SoftCube(center, size, 0.1f, Matter.Plain.Shaded(1.5f));
        b.matter = Matter.Steel.Shaded(1.1f);
        for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                b.SoftCube(center + new Vector3(x * (size.x * 0.5f - 0.13f), y * (size.y * 0.5f - 0.13f), -size.z * 0.5f + 0.13f), Vector3.one * 0.36f, 0.09f);
    }

    // Cadre en relief autour de la façade, avec un filet de néon à l'intérieur.
    static void Frame(MeshBuilder b, Vector3 center, float w, float h, float border)
    {
        float x = w * 0.5f - 0.1f, y = h * 0.5f - 0.1f;
        using (b.At(center))
        {
            b.matter = Matter.Plain.Shaded(0.9f);
            b.Cube(new Vector3(0f, y - border * 0.5f, -0.06f), new Vector3(x * 2f, border, 0.16f));
            b.Cube(new Vector3(0f, -y + border * 0.5f, -0.06f), new Vector3(x * 2f, border, 0.16f));
            b.Cube(new Vector3(-x + border * 0.5f, 0f, -0.06f), new Vector3(border, (y - border) * 2f, 0.16f));
            b.Cube(new Vector3(x - border * 0.5f, 0f, -0.06f), new Vector3(border, (y - border) * 2f, 0.16f));

            b.matter = Matter.Neon;
            float ix = x - border - 0.03f, iy = y - border - 0.03f;
            b.Tube(new[] { new Vector3(-ix, iy, -0.05f), new Vector3(ix, iy, -0.05f), new Vector3(ix, -iy, -0.05f), new Vector3(-ix, -iy, -0.05f) }, 0.035f, 6, true);
        }
    }

    static void Cabinet(Prop prop, MeshBuilder cones, Vector3 at, int sides = 24)
    {
        MeshBuilder b = prop.Body.mesh;
        const float d = 2.2f;
        using (b.At(at))
        using (cones.At(at))
        {
            Vector3 center = new Vector3(0f, CabHeight * 0.5f, 0f);
            Box(b, center, new Vector3(Width, CabHeight, d));
            Frame(b, new Vector3(0f, CabHeight * 0.5f, -d * 0.5f), Width, CabHeight, 0.2f);

            b.matter = Matter.Grille;
            float x = Width * 0.5f - 0.2f, y = CabHeight * 0.5f - 0.2f;
            b.Quad(new Vector3(-x, center.y - y, -d * 0.5f - 0.01f), new Vector3(x, center.y - y, -d * 0.5f - 0.01f), new Vector3(x, center.y + y, -d * 0.5f - 0.01f), new Vector3(-x, center.y + y, -d * 0.5f - 0.01f));

            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    Speaker(b, cones, new Vector3(i * 0.95f, center.y + j * 0.88f, -d * 0.5f - 0.03f), 0.78f, sides);
        }
    }

    // Haut-parleur : le cerclage reste sur le baffle, la membrane bouge.
    static void Speaker(MeshBuilder b, MeshBuilder cones, Vector3 center, float r, int sides)
    {
        Vector3 forward = new Vector3(-90f, 0f, 0f);    // l'axe du tour vers l'avant (-Z)
        using (b.At(center, forward))
        {
            b.matter = Matter.Steel;
            b.Lathe(new[] { new Vector2(r * 1.06f, 0f), new Vector2(r * 1.04f, 0.08f), new Vector2(r * 0.93f, 0.08f), new Vector2(r * 0.92f, 0f) }, sides);
            b.matter = Matter.Dark.Shaded(0.2f);
            b.Lathe(new[] { new Vector2(r * 0.93f, 0.02f), new Vector2(0f, 0.02f) }, sides);
        }

        using (cones.At(center, forward))
        {
            // Suspension ronde, cône creusé, cache-noyau bombé
            cones.matter = Matter.Plain.Shaded(1.15f);
            cones.Lathe(new[] { new Vector2(r * 0.92f, 0.04f), new Vector2(r * 0.88f, 0.09f), new Vector2(r * 0.82f, 0.09f), new Vector2(r * 0.78f, 0.05f) }, sides, 80f);
            cones.matter = Matter.Plain.Shaded(1.7f);
            cones.Lathe(new[] { new Vector2(r * 0.78f, 0.05f), new Vector2(r * 0.3f, -r * 0.02f + 0.03f) }, sides);
            cones.matter = Matter.Chrome;
            cones.Lathe(new[] { new Vector2(r * 0.32f, 0.02f), new Vector2(r * 0.27f, 0.11f), new Vector2(r * 0.15f, 0.17f), new Vector2(0f, 0.19f) }, sides, 80f);
            cones.matter = Matter.Neon;
            cones.Ring(new Vector3(0f, 0.055f, 0f), Vector3.up, r * 0.78f, 0.022f, sides, 4);
        }
    }

    static void Head(Prop prop, MeshBuilder gold, Vector3 at, bool sign)
    {
        MeshBuilder b = prop.Body.mesh;
        const float d = 1.7f, front = -d * 0.5f;
        using (b.At(at))
        using (gold.At(at))
        {
            Box(b, new Vector3(0f, HeadHeight * 0.5f, 0f), new Vector3(Width, HeadHeight, d));
            Frame(b, new Vector3(0f, HeadHeight * 0.5f, front), Width, HeadHeight, 0.12f);
            b.matter = Matter.Grille;
            float x = Width * 0.5f - 0.2f;
            b.Quad(new Vector3(-x, 0.55f, front - 0.01f), new Vector3(x, 0.55f, front - 0.01f), new Vector3(x, HeadHeight - 0.2f, front - 0.01f), new Vector3(-x, HeadHeight - 0.2f, front - 0.01f));

            // Panneau doré et ses boutons
            gold.matter = Matter.Paint.Shaded(1.15f);
            gold.SoftCube(new Vector3(0f, 0.4f, front - 0.02f), new Vector3(x * 2f - 0.12f, 0.36f, 0.1f), 0.03f);
            b.matter = Matter.Chrome;
            for (int i = 0; i < 7; i++)
            {
                Vector3 knob = new Vector3(-1.45f + i * 0.4f, 0.4f, front - 0.07f);
                b.Rod(knob, knob + Vector3.back * 0.14f, 0.12f, 12, 0.1f);
            }

            b.matter = Matter.Neon;
            b.Cube(new Vector3(1.5f, 0.4f, front - 0.1f), new Vector3(0.24f, 0.18f, 0.08f));    // interrupteur allumé
            if (sign)
            {
                using (b.At(new Vector3(0f, 0.68f, front - 0.1f)))
                    Shapes.NeonText(b, "PULP", 0.52f, 0.035f);
            }

            // Poignée
            b.matter = Matter.Plain.Shaded(1.3f);
            b.Tube(new[] { new Vector3(-0.6f, HeadHeight - 0.02f, 0f), new Vector3(-0.5f, HeadHeight + 0.16f, 0f), new Vector3(0.5f, HeadHeight + 0.16f, 0f), new Vector3(0.6f, HeadHeight - 0.02f, 0f) }, 0.07f, 6);
        }
    }
}
