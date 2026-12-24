using UnityEngine;

/// <summary>Le reste du matériel de concert, en version géante.</summary>
public static class StageModels
{
    /// <summary>Cymbale sur son pied. Elle oscille sur le beat, et on peut monter dessus.</summary>
    public static Prop Cymbal()
    {
        Prop prop = new Prop("Cymbale géante");
        MeshBuilder b = prop.Body.mesh;
        const float top = 5f;
        b.matter = Matter.Chrome;
        b.Rod(new Vector3(0f, 0.9f, 0f), new Vector3(0f, 3f, 0f), 0.16f, 12);
        b.Rod(new Vector3(0f, 2.9f, 0f), new Vector3(0f, top + 0.75f, 0f), 0.1f, 10);
        b.matter = Matter.Steel;
        b.Rod(new Vector3(0f, 2.8f, 0f), new Vector3(0f, 3.1f, 0f), 0.24f, 12);
        for (int i = 0; i < 3; i++)
        {
            using (b.At(Vector3.zero, new Vector3(0f, i * 120f, 0f)))
            {
                b.matter = Matter.Chrome;
                b.Rod(new Vector3(0f, 1.7f, 0.1f), new Vector3(0f, 0.12f, 1.9f), 0.09f, 8);
                b.Rod(new Vector3(0f, 0.95f, 0.1f), new Vector3(0f, 0.85f, 1.05f), 0.06f, 6);
                b.matter = Matter.Dark;
                b.Sphere(new Vector3(0f, 0.14f, 1.92f), 0.16f, 10, 6);
            }
        }

        // Papillon de serrage au-dessus du feutre
        b.matter = Matter.Steel;
        b.Rod(new Vector3(0f, top + 0.42f, 0f), new Vector3(0f, top + 0.62f, 0f), 0.2f, 10);
        b.SoftCube(new Vector3(0f, top + 0.72f, 0f), new Vector3(0.62f, 0.18f, 0.1f), 0.03f);

        PropPart disc = prop.Add("Cymbale", Finish.Gold, new Vector3(0f, top, 0f), new Vector3(0f, 0f, 8f));
        b = disc.mesh;
        const float r = 3.1f;
        Matter bronze = new Matter { shade = 1.7f, paint = 1f, metal = 0.12f, beat = 1f, pattern = Pattern.Grooves };
        b.matter = bronze;
        b.Lathe(new[] { new Vector2(r, 0f), new Vector2(r * 0.62f, 0.16f), new Vector2(0.72f, 0.24f) }, 40, 60f);
        b.matter = bronze.With(Pattern.None);
        b.Lathe(new[] { new Vector2(0.72f, 0.24f), new Vector2(0.6f, 0.42f), new Vector2(0.36f, 0.54f), new Vector2(0f, 0.56f) }, 28, 80f);
        b.Lathe(new[] { new Vector2(0f, 0.18f), new Vector2(0.72f, 0.18f), new Vector2(r * 0.62f, 0.1f), new Vector2(r, -0.03f) }, 40, 80f);
        b.matter = Matter.Neon;
        b.Ring(new Vector3(0f, -0.015f, 0f), Vector3.up, r, 0.045f, 40, 6);

        MeshBuilder solid = new MeshBuilder(Matter.Plain);
        using (solid.At(new Vector3(0f, top, 0f), new Vector3(0f, 0f, 8f)))
            solid.Prism(MeshBuilder.Regular(12, r), -0.05f, 0.4f, 0.4f);
        prop.SolidShape(solid);
        prop.Solid(new Vector3(0f, top * 0.5f, 0f), new Vector3(0.6f, top, 0.6f));
        return prop;
    }

    /// <summary>Médiator planté pointe en bas, marqué d'un éclair.</summary>
    public static Prop Pick()
    {
        Prop prop = new Prop("Médiator géant", Finish.Violet);
        PropPart pick = prop.Add("Mediator", Finish.Violet, new Vector3(0f, -0.35f, 0f), new Vector3(-10f, 0f, 7f));
        MeshBuilder b = pick.mesh;
        Vector2[] shape = Shapes.Smooth(new[]
        {
            new Vector2(0f, 0.02f), new Vector2(0.55f, 0.72f), new Vector2(1.75f, 2.9f), new Vector2(2.35f, 4.35f), new Vector2(1.9f, 5.15f),
            new Vector2(0f, 5.45f), new Vector2(-1.9f, 5.15f), new Vector2(-2.35f, 4.35f), new Vector2(-1.75f, 2.9f), new Vector2(-0.55f, 0.72f)
        }, 4);
        b.matter = Matter.Paint.WithEdges();
        b.Plate(shape, 0.5f, 0.14f, Matter.Paint.Shaded(1.8f));

        PropPart bolt = prop.Add("Eclair", Finish.Gold, default, default, pick);
        bolt.mesh.matter = Matter.Neon;
        using (bolt.mesh.At(new Vector3(0f, 3.35f, 0f)))
            bolt.mesh.Plate(Shapes.Bolt(2.5f), 0.62f);

        Rubble(prop.Body.mesh, Vector3.zero, 0.6f, 6);
        prop.Solid(new Vector3(-0.28f, 3.4f, -0.5f), new Vector3(3.6f, 3.6f, 0.6f), new Vector3(-10f, 0f, 7f));
        prop.Solid(new Vector3(0f, 0.9f, -0.1f), new Vector3(1.2f, 2f, 0.6f), new Vector3(-10f, 0f, 7f));
        return prop;
    }

    /// <summary>Morceaux de sol soulevés autour de ce qui est planté dedans.</summary>
    public static void Rubble(MeshBuilder b, Vector3 center, float radius, int count)
    {
        b.matter = Matter.Plain.Shaded(1.8f);
        for (int i = 0; i < count; i++)
        {
            float a = i * 360f / count + 17f * (i % 3);
            float size = radius * (0.55f + 0.35f * Mathf.Abs(Mathf.Sin(i * 2.7f + center.x)));
            using (b.At(center + new Vector3(0f, -0.12f, 0f), new Vector3(0f, a, 0f)))
            using (b.At(new Vector3(0f, 0f, radius), new Vector3(42f, 25f, 0f)))
                b.Prism(new[] { new Vector2(-size, -0.12f), new Vector2(-size * 0.4f, 0.2f), new Vector2(size * 0.6f, 0.14f), new Vector2(size, -0.12f) }, 0f, size * 1.2f, 0.3f, false);
        }
    }

    /// <summary>Micro sur pied, haut comme un fruit.</summary>
    public static Prop Microphone()
    {
        Prop prop = new Prop("Micro géant");
        MeshBuilder b = prop.Body.mesh;
        b.matter = Matter.Plain.Shaded(1f);
        b.Lathe(new[] { new Vector2(1.5f, 0f), new Vector2(1.5f, 0.16f), new Vector2(1.36f, 0.28f), new Vector2(0.3f, 0.42f), new Vector2(0.22f, 0.7f), new Vector2(0f, 0.7f) }, 28);
        b.matter = Matter.Neon;
        b.Ring(new Vector3(0f, 0.17f, 0f), Vector3.up, 1.5f, 0.04f, 32, 6);
        b.matter = Matter.Chrome;
        b.Rod(new Vector3(0f, 0.6f, 0f), new Vector3(0f, 3.3f, 0f), 0.15f, 12);
        b.Rod(new Vector3(0f, 3.2f, 0f), new Vector3(0f, 5.1f, 0f), 0.1f, 10);
        b.matter = Matter.Steel;
        b.Rod(new Vector3(0f, 3.1f, 0f), new Vector3(0f, 3.4f, 0f), 0.24f, 12);

        using (b.At(new Vector3(0f, 5.3f, 0f), new Vector3(-58f, 0f, 0f)))      // penché vers le chanteur (-Z)
        {
            b.matter = Matter.Dark.Shaded(1.2f);
            b.Rod(new Vector3(0f, -0.3f, 0f), new Vector3(0f, 0.35f, 0f), 0.5f, 16);        // pince
            b.matter = Matter.Plain.Shaded(1.1f);
            b.Lathe(new[] { new Vector2(0f, -1.7f), new Vector2(0.26f, -1.7f), new Vector2(0.3f, -1.6f), new Vector2(0.46f, 1f), new Vector2(0.62f, 1.25f) }, 24);
            b.matter = Matter.Neon;
            b.Ring(new Vector3(0f, 1.3f, 0f), Vector3.up, 0.66f, 0.07f, 28, 6);
            // Grille : une boule d'acier quadrillée par des méridiens et des parallèles
            b.matter = Matter.Steel.Shaded(1.1f);
            b.Lathe(new[] { new Vector2(0.62f, 1.3f), new Vector2(0.8f, 1.6f), new Vector2(0.86f, 1.95f), new Vector2(0.76f, 2.3f), new Vector2(0.5f, 2.6f), new Vector2(0f, 2.72f) }, 24, 80f);
            b.matter = Matter.Chrome.Shaded(1.4f);
            foreach (Vector2 ring in new[] { new Vector2(0.8f, 1.6f), new Vector2(0.87f, 1.95f), new Vector2(0.77f, 2.3f), new Vector2(0.51f, 2.6f) })
                b.Ring(new Vector3(0f, ring.y, 0f), Vector3.up, ring.x, 0.03f, 24, 4);
            for (int i = 0; i < 12; i++)
            {
                using (b.At(Vector3.zero, new Vector3(0f, i * 30f, 0f)))
                    b.Tube(new[] { new Vector3(0f, 1.3f, 0.64f), new Vector3(0f, 1.6f, 0.81f), new Vector3(0f, 1.95f, 0.87f), new Vector3(0f, 2.3f, 0.77f), new Vector3(0f, 2.6f, 0.51f), new Vector3(0f, 2.73f, 0.05f) }, 0.025f, 4);
            }
        }

        prop.Solid(new Vector3(0f, 0.2f, 0f), new Vector3(2.4f, 0.4f, 2.4f));
        prop.Solid(new Vector3(0f, 2.8f, 0f), new Vector3(0.5f, 5f, 0.5f));
        prop.Solid(new Vector3(0f, 5.55f, -0.45f), new Vector3(1.5f, 4.4f, 1.5f), new Vector3(-58f, 0f, 0f));
        return prop;
    }

    /// <summary>Barrière de concert (le « crash barrier » devant la scène).</summary>
    public static Prop Barrier()
    {
        Prop prop = new Prop("Barrière de concert");
        MeshBuilder b = prop.Body.mesh;
        const float w = 2f, h = 1.7f;       // demi-largeur, hauteur
        b.matter = new Matter { shade = 1.6f, metal = 0.35f, beat = 1f };
        b.Tube(new[]
        {
            new Vector3(-w, 0.1f, 0f), new Vector3(-w, h - 0.2f, 0f), new Vector3(-w + 0.2f, h, 0f),
            new Vector3(w - 0.2f, h, 0f), new Vector3(w, h - 0.2f, 0f), new Vector3(w, 0.1f, 0f)
        }, 0.075f, 8);
        b.Rod(new Vector3(-w, 0.3f, 0f), new Vector3(w, 0.3f, 0f), 0.06f, 8);
        for (int i = 1; i < 12; i++)
        {
            float x = Mathf.Lerp(-w, w, i / 12f);
            b.Rod(new Vector3(x, 0.3f, 0f), new Vector3(x, h - 0.32f, 0f), 0.035f, 6, -1f, false);
        }
        foreach (float x in new[] { -w + 0.35f, w - 0.35f })
        {
            b.SoftCube(new Vector3(x, 0.05f, 0f), new Vector3(0.24f, 0.1f, 1.5f), 0.03f);
            b.Rod(new Vector3(x, 0.08f, -0.55f), new Vector3(x, 0.75f, 0f), 0.05f, 6);
            b.Rod(new Vector3(x, 0.08f, 0.55f), new Vector3(x, 0.75f, 0f), 0.05f, 6);
        }

        // Bandeau lumineux en haut
        b.matter = Matter.Dark;
        b.Cube(new Vector3(0f, h - 0.27f, 0f), new Vector3(w * 2f - 0.1f, 0.26f, 0.09f));
        b.matter = Matter.Neon;
        b.Cube(new Vector3(0f, h - 0.27f, 0f), new Vector3(w * 2f - 0.5f, 0.09f, 0.12f));

        prop.Solid(new Vector3(0f, h * 0.5f, 0f), new Vector3(w * 2f + 0.1f, h, 0.25f));
        return prop;
    }

    /// <summary>Flight case : caisse noire, cornières d'acier, coins boule et roulettes.</summary>
    public static Prop FlightCase()
    {
        Prop prop = new Prop("Flight case");
        MeshBuilder b = prop.Body.mesh;
        const float w = 3f, d = 1.9f, y0 = 0.42f, y1 = 2.3f;
        Vector3 center = new Vector3(0f, (y0 + y1) * 0.5f, 0f), size = new Vector3(w, y1 - y0, d);
        b.matter = Matter.Plain.Shaded(0.8f);
        b.SoftCube(center, size, 0.05f);

        // Cornières et coins
        b.matter = Matter.Steel.Shaded(1.5f);
        Vector3 h = size * 0.5f;
        const float t = 0.13f, o = 0.02f;
        for (int s = -1; s <= 1; s += 2)
        {
            for (int u = -1; u <= 1; u += 2)
            {
                b.Cube(center + new Vector3(0f, s * (h.y - t * 0.5f + o), u * (h.z - t * 0.5f + o)), new Vector3(size.x, t, t));
                b.Cube(center + new Vector3(s * (h.x - t * 0.5f + o), 0f, u * (h.z - t * 0.5f + o)), new Vector3(t, size.y, t));
                b.Cube(center + new Vector3(s * (h.x - t * 0.5f + o), u * (h.y - t * 0.5f + o), 0f), new Vector3(t, t, size.z));
            }
        }
        b.matter = Matter.Chrome;
        for (int i = 0; i < 8; i++)
            b.Sphere(center + new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z) * 0.97f, 0.14f, 10, 7);

        // Fente du couvercle, néon, fermoirs papillon, poignées et enseigne, devant et derrière
        float lid = y1 - 0.62f;
        for (int face = 0; face < 2; face++)
        {
            using (b.At(Vector3.zero, new Vector3(0f, face * 180f, 0f)))
            {
                float z = -h.z - 0.02f;
                b.matter = Matter.Neon;
                b.Cube(new Vector3(0f, lid, z), new Vector3(w - 0.3f, 0.05f, 0.05f));
                foreach (float x in new[] { -0.95f, 0.95f })
                {
                    b.matter = Matter.Steel.Shaded(1.7f);
                    b.SoftCube(new Vector3(x, lid, z - 0.02f), new Vector3(0.36f, 0.42f, 0.08f), 0.03f);
                    b.matter = Matter.Chrome;
                    b.Rod(new Vector3(x, lid, z - 0.04f), new Vector3(x, lid, z - 0.13f), 0.1f, 8);
                }
                b.matter = Matter.Neon;
                using (b.At(new Vector3(0f, 0.72f, z - 0.03f)))
                    Shapes.NeonText(b, "RIFF", 0.6f, 0.035f);
            }
        }
        foreach (int s in new[] { -1, 1 })
        {
            b.matter = Matter.Steel.Shaded(1.3f);
            b.Tube(new[] { new Vector3(s * h.x, 1.2f, -0.3f), new Vector3(s * (h.x + 0.14f), 1.2f, -0.26f), new Vector3(s * (h.x + 0.14f), 1.2f, 0.26f), new Vector3(s * h.x, 1.2f, 0.3f) }, 0.05f, 6);
            foreach (float z in new[] { -0.65f, 0.65f })
            {
                b.matter = Matter.Dark;
                b.Rod(new Vector3(s * 1.15f - 0.09f, 0.19f, z), new Vector3(s * 1.15f + 0.09f, 0.19f, z), 0.19f, 12);
                b.matter = Matter.Steel;
                b.Cube(new Vector3(s * 1.15f, 0.36f, z), new Vector3(0.3f, 0.14f, 0.26f));
            }
        }

        prop.Solid(new Vector3(0f, y1 * 0.5f, 0f), new Vector3(w, y1, d));
        return prop;
    }

    /// <summary>Lance-flammes de scène : quatre buses, une grande flamme sur les temps forts (voir StageFlame).</summary>
    public static Prop FlameThrower()
    {
        Prop prop = new Prop("Jet de flammes", Finish.Orange);
        MeshBuilder b = prop.Body.mesh;
        b.matter = Matter.Plain.Shaded(0.9f);
        b.SoftCube(new Vector3(0f, 0.34f, 0f), new Vector3(1.9f, 0.6f, 1.9f), 0.12f, Matter.Plain.Shaded(1.7f));
        b.matter = Matter.Steel.Shaded(1.2f);
        b.Prism(Shapes.CutRectangle(1.3f, 1.3f, 0.3f), 0.62f, 0.8f, 0.9f, false);
        b.matter = Matter.Dark.Shaded(0.4f);
        b.Lathe(new[] { new Vector2(0.3f, 0.78f), new Vector2(0.44f, 1.12f), new Vector2(0.36f, 1.12f), new Vector2(0.2f, 0.82f), new Vector2(0f, 0.82f) }, 20);
        b.matter = Matter.Neon;
        b.Ring(new Vector3(0f, 1.12f, 0f), Vector3.up, 0.4f, 0.05f, 24, 6);
        b.Ring(new Vector3(0f, 0.83f, 0f), Vector3.up, 0.55f, 0.03f, 24, 4);
        // Rayures de danger sur les quatre faces
        for (int side = 0; side < 4; side++)
        {
            using (b.At(Vector3.zero, new Vector3(0f, side * 90f, 0f)))
            {
                for (int i = 0; i < 5; i++)
                {
                    float x = -0.68f + i * 0.3f;
                    b.Quad(new Vector3(x, 0.2f, -0.96f), new Vector3(x + 0.13f, 0.2f, -0.96f), new Vector3(x + 0.3f, 0.48f, -0.96f), new Vector3(x + 0.17f, 0.48f, -0.96f));
                }
            }
        }

        // Bouteilles de gaz
        b.matter = Matter.Paint;
        foreach (float x in new[] { -0.35f, 0.35f })
        {
            using (b.At(new Vector3(x, 0f, 1.28f)))
                b.Lathe(new[] { new Vector2(0.28f, 0f), new Vector2(0.28f, 0.95f), new Vector2(0.2f, 1.12f), new Vector2(0.08f, 1.18f), new Vector2(0.08f, 1.3f), new Vector2(0f, 1.3f) }, 16, 50f);
        }
        b.matter = Matter.Steel;
        b.Tube(new[] { new Vector3(-0.35f, 1.25f, 1.28f), new Vector3(-0.35f, 1.45f, 1.2f), new Vector3(0f, 1.3f, 0.8f), new Vector3(0f, 0.9f, 0.45f) }, 0.05f, 6);
        b.Tube(new[] { new Vector3(0.35f, 1.25f, 1.28f), new Vector3(0.35f, 1.45f, 1.2f), new Vector3(0.05f, 1.25f, 0.8f), new Vector3(0.05f, 0.9f, 0.45f) }, 0.05f, 6);

        prop.Solid(new Vector3(0f, 0.4f, 0f), new Vector3(1.9f, 0.8f, 1.9f));
        prop.Solid(new Vector3(0f, 0.65f, 1.28f), new Vector3(1.3f, 1.3f, 0.6f));
        return prop;
    }

    /// <summary>Disque vinyle géant posé sur la tranche.</summary>
    public static Prop Vinyl()
    {
        Prop prop = new Prop("Vinyle géant", Finish.Pink);
        const float r = 3.4f;
        PropPart disc = prop.Add("Disque", Finish.Pink, new Vector3(0f, r - 0.35f, 0f), new Vector3(-8f, 0f, 0f));
        MeshBuilder b = disc.mesh;
        for (int face = 0; face < 2; face++)
        {
            using (b.At(Vector3.zero, new Vector3(face == 0 ? -90f : 90f, 0f, 0f)))
            {
                b.matter = Matter.Dark.Shaded(0.5f).With(Pattern.Grooves);
                b.Lathe(new[] { new Vector2(r - 0.06f, 0.12f), new Vector2(1.2f, 0.12f) }, 48);
                b.matter = Matter.Paint.Shaded(1.4f);
                b.Lathe(new[] { new Vector2(1.2f, 0.13f), new Vector2(0.16f, 0.13f) }, 36);
                b.matter = Matter.Neon;
                b.Ring(new Vector3(0f, 0.13f, 0f), Vector3.up, 1.2f, 0.04f, 36, 6);
                b.Ring(new Vector3(0f, 0.13f, 0f), Vector3.up, 0.2f, 0.04f, 16, 6);
                using (b.At(new Vector3(0f, 0.15f, 0.68f), new Vector3(90f, 0f, 0f)))
                    b.Plate(Shapes.Bolt(0.62f), 0.04f);
            }
        }
        using (b.At(Vector3.zero, new Vector3(-90f, 0f, 0f)))
        {
            b.matter = Matter.Plain;
            b.Lathe(new[] { new Vector2(r - 0.06f, -0.12f), new Vector2(r, -0.06f), new Vector2(r, 0.06f), new Vector2(r - 0.06f, 0.12f) }, 48);
            b.matter = Matter.Neon;
            b.Ring(Vector3.zero, Vector3.up, r + 0.01f, 0.06f, 48, 6);
        }

        Rubble(prop.Body.mesh, new Vector3(-0.8f, 0f, 0f), 0.6f, 5);
        Rubble(prop.Body.mesh, new Vector3(0.8f, 0f, 0f), 0.6f, 5);
        prop.Solid(new Vector3(0f, r - 0.35f, 0f), new Vector3(r * 1.5f, r * 1.9f, 0.4f), new Vector3(-8f, 0f, 0f));
        return prop;
    }
}
