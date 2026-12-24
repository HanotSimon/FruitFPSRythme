using UnityEngine;

/// <summary>Tout ce qui éclaire : projecteurs, portique, arche, tubes, enseigne et écran.</summary>
public static class LightModels
{
    /// <summary>
    /// Lyre motorisée posée au sol. Trois morceaux emboîtés : la base, le bras (tourne sur Y) et la tête (tourne sur X).
    /// La lumière sort par le +Z de la tête, qui regarde vers l'avant de l'objet (-Z). Voir StageLight.
    /// </summary>
    public static Prop MovingHead()
    {
        Prop prop = new Prop("Projecteur");
        MeshBuilder b = prop.Body.mesh;
        b.matter = Matter.Plain.Shaded(0.9f);
        b.SoftCube(new Vector3(0f, 0.36f, 0f), new Vector3(1.7f, 0.56f, 1.5f), 0.12f, Matter.Plain.Shaded(1.6f));
        b.matter = Matter.Steel;
        foreach (float x in new[] { -0.6f, 0.6f })
            foreach (float z in new[] { -0.5f, 0.5f })
                b.Rod(new Vector3(x, 0f, z), new Vector3(x, 0.12f, z), 0.12f, 8);
        b.matter = Matter.Neon;
        b.Cube(new Vector3(0f, 0.38f, -0.76f), new Vector3(0.9f, 0.1f, 0.04f));
        b.matter = Matter.Steel;
        b.Rod(new Vector3(0f, 0.6f, 0f), new Vector3(0f, 0.78f, 0f), 0.5f, 20);

        PropPart yoke = prop.Add("Bras", Finish.Ambience, new Vector3(0f, 0.78f, 0f));
        b = yoke.mesh;
        b.matter = Matter.Plain.Shaded(1.1f);
        b.SoftCube(new Vector3(0f, 0.12f, 0f), new Vector3(1.9f, 0.24f, 0.6f), 0.08f, Matter.Plain.Shaded(1.8f));
        foreach (float x in new[] { -0.86f, 0.86f })
        {
            b.SoftCube(new Vector3(x, 0.8f, 0f), new Vector3(0.26f, 1.5f, 0.56f), 0.08f, Matter.Plain.Shaded(1.8f));
            b.Rod(new Vector3(x - 0.16f, 1.2f, 0f), new Vector3(x + 0.16f, 1.2f, 0f), 0.2f, 12);
        }

        PropPart head = prop.Add("Tete", Finish.Ambience, new Vector3(0f, 1.2f, 0f), new Vector3(-50f, 180f, 0f), yoke);
        Lamp(head.mesh, 0.62f, 1.5f);

        prop.Solid(new Vector3(0f, 0.4f, 0f), new Vector3(1.7f, 0.8f, 1.5f));
        prop.Solid(new Vector3(0f, 1.8f, 0f), new Vector3(2f, 2f, 1.3f));
        return prop;
    }

    /// <summary>Tête de projecteur : elle éclaire vers +Z, son axe de rotation est à l'origine.</summary>
    static void Lamp(MeshBuilder b, float r, float length)
    {
        float back = -length * 0.5f, front = length * 0.5f;
        using (b.At(Vector3.zero, new Vector3(90f, 0f, 0f)))    // l'axe du tour vers +Z
        {
            b.matter = Matter.Plain.Shaded(1f);
            b.Lathe(new[]
            {
                new Vector2(0f, back), new Vector2(r * 0.62f, back), new Vector2(r * 0.86f, back + 0.16f), new Vector2(r * 0.92f, front - 0.3f),
                new Vector2(r * 1.06f, front - 0.22f), new Vector2(r * 1.06f, front), new Vector2(r * 0.9f, front), new Vector2(r * 0.84f, front - 0.1f)
            }, 20);
            // Ailettes de refroidissement
            b.matter = Matter.Steel;
            for (int i = 0; i < 4; i++)
                b.Lathe(new[] { new Vector2(r * 0.86f, back + 0.24f + i * 0.12f), new Vector2(r, back + 0.25f + i * 0.12f), new Vector2(r, back + 0.29f + i * 0.12f), new Vector2(r * 0.86f, back + 0.3f + i * 0.12f) }, 20);
            // Lentille bombée
            b.matter = Matter.Neon;
            b.Lathe(new[] { new Vector2(r * 0.86f, front - 0.1f), new Vector2(r * 0.5f, front - 0.02f), new Vector2(0f, front + 0.02f) }, 20, 80f);
        }
    }

    /// <summary>Portique en treillis de 18 m, cinq projecteurs accrochés : de quoi encadrer une scène.</summary>
    public static Prop Gantry()
    {
        const float half = 9f, height = 10f, s = 0.42f;
        Prop prop = new Prop("Portique de scène");
        MeshBuilder b = prop.Body.mesh;

        foreach (float x in new[] { -half, half })
        {
            b.matter = Matter.Plain.Shaded(0.9f);
            b.SoftCube(new Vector3(x, 0.15f, 0f), new Vector3(2.2f, 0.3f, 2.2f), 0.1f, Matter.Plain.Shaded(1.6f));
            Truss(b, new Vector3(x, 0.3f, 0f), new Vector3(x, height + s, 0f), Vector3.right, Vector3.forward, s, 7);
            b.matter = Matter.Neon;
            b.Rod(new Vector3(x, 0.4f, 0f), new Vector3(x, height, 0f), 0.07f, 8);
            prop.Solid(new Vector3(x, height * 0.5f, 0f), new Vector3(1.05f, height + 0.6f, 1.05f));
        }

        Truss(b, new Vector3(-half + s, height, 0f), new Vector3(half - s, height, 0f), Vector3.up, Vector3.forward, s, 14);
        prop.Solid(new Vector3(0f, height, 0f), new Vector3(half * 2f, 1f, 1f));

        for (int i = 0; i < 5; i++)
        {
            float x = (i - 2) * 3.3f;
            b.matter = Matter.Steel;
            b.Rod(new Vector3(x, height - s, 0f), new Vector3(x, height - s - 0.35f, 0f), 0.08f, 6);
            PropPart head = prop.Add("Tete " + (i + 1), Finish.Ambience, new Vector3(x, height - s - 0.85f, 0f), new Vector3(52f, 180f - (i - 2) * 14f, 0f));
            Lamp(head.mesh, 0.42f, 1.1f);
        }

        return prop;
    }

    // Poutre en treillis : quatre longerons et des zigzags sur les quatre faces.
    static void Truss(MeshBuilder b, Vector3 from, Vector3 to, Vector3 u, Vector3 v, float s, int cells)
    {
        b.matter = Matter.Steel.Shaded(1.3f);
        Vector3[] corner = { (u + v) * s, (u - v) * s, (-u - v) * s, (v - u) * s };
        foreach (Vector3 c in corner)
            b.Rod(from + c, to + c, 0.075f, 6, -1f, false);
        for (int i = 0; i < cells; i++)
        {
            Vector3 p = Vector3.Lerp(from, to, (float)i / cells), q = Vector3.Lerp(from, to, (i + 1f) / cells);
            for (int f = 0; f < 4; f++)
            {
                Vector3 a = corner[f], c = corner[(f + 1) % 4];
                b.Rod(p + (i % 2 == 0 ? a : c), q + (i % 2 == 0 ? c : a), 0.04f, 4, -1f, false);
            }
        }
    }

    /// <summary>Arche aux coins coupés, bordée de néon : on la voit de l'autre bout de l'arène et on passe dessous.</summary>
    public static Prop NeonArch()
    {
        Prop prop = new Prop("Arche néon");
        MeshBuilder b = prop.Body.mesh;
        const float w = 6f, h = 9f, cut = 2.4f, thick = 0.9f, d = 1.1f;
        Vector2[] outer = { new Vector2(-w, 0f), new Vector2(-w, h - cut), new Vector2(-w + cut, h), new Vector2(w - cut, h), new Vector2(w, h - cut), new Vector2(w, 0f) };
        Vector2[] inner = new Vector2[outer.Length];
        for (int i = 0; i < outer.Length; i++)
        {
            // Même épaisseur partout : les coins à 45° se rapprochent de tan(22,5°).
            const float t = 0.414f * thick;
            inner[i] = outer[i];
            if (i == 0 || i == 5) inner[i].x -= Mathf.Sign(outer[i].x) * thick;
            else if (i == 1 || i == 4) inner[i] += new Vector2(-Mathf.Sign(outer[i].x) * thick, -t);
            else inner[i] += new Vector2(-Mathf.Sign(outer[i].x) * t, -thick);
        }

        for (int i = 0; i < outer.Length - 1; i++)
        {
            Vector3 z = Vector3.forward * d * 0.5f;
            Vector3 a = outer[i], c = outer[i + 1], e = inner[i], f = inner[i + 1];
            b.matter = Matter.Plain.Shaded(0.9f);
            b.Facet(a - z, c - z, f - z, e - z, Vector3.back);
            b.Facet(a + z, c + z, f + z, e + z, Vector3.forward);
            b.Facet(a - z, c - z, c + z, a + z, (Vector3)(outer[i] - inner[i]) + (Vector3)(outer[i + 1] - inner[i + 1]));
            b.Facet(e - z, f - z, f + z, e + z, (Vector3)(inner[i] - outer[i]) + (Vector3)(inner[i + 1] - outer[i + 1]));

            Vector3 middle = (a + c + e + f) * 0.25f;
            Vector3 along = c - a;
            prop.Solid(middle, new Vector3(thick, along.magnitude, d), new Vector3(0f, 0f, Mathf.Atan2(-along.x, along.y) * Mathf.Rad2Deg));
        }

        b.matter = Matter.Neon;
        foreach (float z in new[] { -d * 0.5f - 0.05f, d * 0.5f + 0.05f })
        {
            foreach (float mix in new[] { 0.22f, 0.78f })
            {
                Vector3[] path = new Vector3[outer.Length];
                for (int i = 0; i < path.Length; i++)
                    path[i] = (Vector3)Vector2.Lerp(outer[i], inner[i], mix) + new Vector3(0f, i == 0 || i == 5 ? 0.55f : 0f, z);
                b.Tube(path, 0.07f, 8);
            }
        }

        // Socles, et un éclair en clef de voûte
        foreach (float x in new[] { -w + thick * 0.5f, w - thick * 0.5f })
        {
            b.matter = Matter.Plain.Shaded(0.8f);
            b.SoftCube(new Vector3(x, 0.25f, 0f), new Vector3(1.7f, 0.5f, 1.8f), 0.12f, Matter.Plain.Shaded(1.8f));
        }
        PropPart bolt = prop.Add("Eclair", Finish.Gold);
        bolt.mesh.matter = Matter.Neon;
        using (bolt.mesh.At(new Vector3(0f, h - thick * 0.5f, 0f)))
            bolt.mesh.Plate(Shapes.Bolt(2f), d + 0.35f);
        return prop;
    }

    /// <summary>Tube de néon planté droit : borne lumineuse, à aligner ou à croiser.</summary>
    public static Prop NeonTube()
    {
        Prop prop = new Prop("Tube néon");
        MeshBuilder b = prop.Body.mesh;
        b.matter = Matter.Plain.Shaded(0.9f);
        b.Prism(MeshBuilder.Regular(8, 0.55f, 22.5f), 0f, 0.24f, 0.86f, false);
        b.matter = Matter.Chrome;
        b.Rod(new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0.75f, 0f), 0.21f, 14);
        b.Rod(new Vector3(0f, 5.6f, 0f), new Vector3(0f, 6.05f, 0f), 0.21f, 14);
        b.matter = Matter.Neon;
        b.Rod(new Vector3(0f, 0.7f, 0f), new Vector3(0f, 5.65f, 0f), 0.15f, 14);
        prop.Solid(new Vector3(0f, 3f, 0f), new Vector3(0.5f, 6f, 0.5f));
        return prop;
    }

    /// <summary>Enseigne en forme d'éclair.</summary>
    public static Prop NeonBolt()
    {
        Prop prop = new Prop("Éclair néon", Finish.Gold);
        MeshBuilder b = prop.Body.mesh;
        const float h = 7f;
        Vector2[] shape = Shapes.Bolt(h);
        using (b.At(new Vector3(0f, h * 0.5f + 0.25f, 0f)))
        {
            b.matter = Matter.Plain.Shaded(0.8f);
            b.Plate(shape, 0.5f, 0.1f, Matter.Plain.Shaded(1.8f));
            b.matter = Matter.Neon;
            Vector2[] line = MeshBuilder.Inset(Clockwise(shape), 0.3f);
            foreach (float z in new[] { -0.3f, 0.3f })
            {
                Vector3[] path = new Vector3[line.Length];
                for (int i = 0; i < line.Length; i++)
                    path[i] = new Vector3(line[i].x, line[i].y, z);
                b.Tube(path, 0.08f, 8, true);
            }
        }

        b.matter = Matter.Plain.Shaded(0.9f);
        b.SoftCube(new Vector3(-0.9f, 0.3f, 0f), new Vector3(2.4f, 0.6f, 1.7f), 0.14f, Matter.Plain.Shaded(1.8f));
        prop.Solid(new Vector3(-0.9f, 0.3f, 0f), new Vector3(2.4f, 0.6f, 1.7f));
        prop.Solid(new Vector3(0.15f, 5.3f, 0f), new Vector3(2.4f, 3.6f, 0.6f), new Vector3(0f, 0f, -24f));
        prop.Solid(new Vector3(0f, 2.2f, 0f), new Vector3(1.4f, 4.6f, 0.6f), new Vector3(0f, 0f, -28f));
        return prop;
    }

    static Vector2[] Clockwise(Vector2[] p)
    {
        float area = 0f;
        for (int i = 0; i < p.Length; i++)
        {
            Vector2 a = p[i], c = p[(i + 1) % p.Length];
            area += a.x * c.y - c.x * a.y;
        }

        if (area > 0f)
            System.Array.Reverse(p);
        return p;
    }

    /// <summary>Écran géant : un égaliseur qui joue la musique.</summary>
    public static Prop Screen()
    {
        Prop prop = new Prop("Écran géant", Finish.Cyan);
        MeshBuilder b = prop.Body.mesh;
        const float w = 12f, h = 6.4f, foot = 1.6f, d = 0.7f;
        Vector3 center = new Vector3(0f, foot + h * 0.5f, 0f);
        b.matter = Matter.Plain.Shaded(0.8f);
        b.SoftCube(center, new Vector3(w, h, d), 0.14f, Matter.Plain.Shaded(1.6f));

        float x = w * 0.5f - 0.35f, y0 = foot + 0.35f, y1 = foot + h - 0.35f, z = -d * 0.5f - 0.02f;
        PropPart image = prop.Add("Image", Finish.Screen);
        image.mesh.matter = Matter.Dark.Shaded(0.3f).With(Pattern.Equalizer);
        image.mesh.Quad(new Vector3(-x, y0, z), new Vector3(x, y0, z), new Vector3(x, y1, z), new Vector3(-x, y1, z));
        b.matter = Matter.Neon;
        b.Tube(new[] { new Vector3(-x - 0.1f, y1 + 0.1f, z), new Vector3(x + 0.1f, y1 + 0.1f, z), new Vector3(x + 0.1f, y0 - 0.1f, z), new Vector3(-x - 0.1f, y0 - 0.1f, z) }, 0.05f, 6, true);

        foreach (float side in new[] { -w * 0.36f, w * 0.36f })
        {
            b.matter = Matter.Plain.Shaded(1.5f);
            b.SoftCube(new Vector3(side, foot * 0.5f, 0.1f), new Vector3(0.5f, foot + 0.2f, 0.5f), 0.08f);
            b.SoftCube(new Vector3(side, 0.12f, 0.1f), new Vector3(1.2f, 0.24f, 2.6f), 0.08f);
            prop.Solid(new Vector3(side, foot * 0.5f, 0.1f), new Vector3(0.6f, foot, 0.8f));
        }

        prop.Solid(center, new Vector3(w, h, d));
        return prop;
    }
}
