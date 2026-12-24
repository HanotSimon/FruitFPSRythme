using UnityEngine;

/// <summary>Objets interactifs et repères. Chaque fonction a sa couleur, toujours la même : on la reconnaît de loin.</summary>
public static class PadModels
{
    static readonly Vector3 Up = new Vector3(-90f, 0f, 0f);     // couche une plaque sur le sol, face vers le haut

    /// <summary>Jump pad vert : socle octogonal, dalle à ressort et quatre ailerons qui le signalent de loin.</summary>
    public static Prop JumpPad()
    {
        Prop prop = new Prop("Jump pad", Finish.Green);
        MeshBuilder b = prop.Body.mesh;
        b.matter = Matter.Dark.Shaded(0.8f);
        b.Prism(MeshBuilder.Regular(8, 1.95f, 22.5f), 0f, 0.16f, 0.94f, false);
        b.matter = Matter.Steel;
        b.Prism(MeshBuilder.Regular(8, 1.62f, 22.5f), 0.16f, 0.24f, 0.97f, false);

        // Quatre ailerons aux coins, inclinés vers l'extérieur, avec une flèche de néon.
        for (int i = 0; i < 4; i++)
        {
            using (b.At(Vector3.zero, new Vector3(0f, 45f + i * 90f, 0f)))
            using (b.At(new Vector3(0f, 0.1f, 1.78f), new Vector3(14f, 0f, 0f)))
            {
                b.matter = Matter.Plain.Shaded(1.2f).WithEdges();
                b.Plate(new[] { new Vector2(-0.34f, 0f), new Vector2(-0.34f, 0.62f), new Vector2(0f, 1.05f), new Vector2(0.34f, 0.62f), new Vector2(0.34f, 0f) }, 0.12f);
            }
        }

        PropPart plate = prop.Add("Dalle", Finish.Green, new Vector3(0f, 0.24f, 0f));
        b = plate.mesh;
        b.matter = Matter.Dark;
        b.Prism(MeshBuilder.Regular(8, 1.42f, 22.5f), 0f, 0.1f, 0.98f, false);
        b.matter = Matter.Neon;
        b.Ring(new Vector3(0f, 0.1f, 0f), Vector3.up, 1.24f, 0.05f, 8, 6);
        // Trois chevrons empilés, visibles des quatre côtés
        for (int side = 0; side < 4; side++)
        {
            for (int k = 0; k < 2; k++)
            {
                float tip = 0.95f - k * 0.38f, half = 0.34f - k * 0.1f;
                using (b.At(Vector3.zero, new Vector3(0f, side * 90f, 0f)))
                    b.Tube(new[] { new Vector3(-half, 0.12f, tip - half), new Vector3(0f, 0.12f, tip), new Vector3(half, 0.12f, tip - half) }, 0.045f, 6);
            }
        }
        b.Rod(new Vector3(0f, 0.1f, 0f), new Vector3(0f, 0.18f, 0f), 0.16f, 8);

        prop.Solid(new Vector3(0f, 0.1f, 0f), new Vector3(3.3f, 0.2f, 3.3f));
        prop.triggerCenter = new Vector3(0f, 0.7f, 0f);
        prop.triggerSize = new Vector3(2.7f, 1.1f, 2.7f);
        return prop;
    }

    /// <summary>Jump pad « batterie » : un tambour géant. On saute sur la peau.</summary>
    public static Prop DrumPad()
    {
        Prop prop = new Prop("Tambour");
        PropPart shell = prop.Add("Fut", Finish.Pink);
        const float r = 2.3f, h = 1.25f;
        MeshBuilder b = shell.mesh;
        b.matter = Matter.Paint;
        b.Lathe(new[] { new Vector2(r, 0.12f), new Vector2(r, h) }, 32);

        b.matter = Matter.Chrome;
        Hoop(b, r + 0.07f, 0.1f);
        Hoop(b, r + 0.07f, h - 0.02f);
        for (int i = 0; i < 8; i++)
        {
            using (b.At(Vector3.zero, new Vector3(0f, i * 45f + 22.5f, 0f)))
            {
                b.Rod(new Vector3(0f, 0.1f, r + 0.14f), new Vector3(0f, h + 0.06f, r + 0.14f), 0.035f, 6);
                b.SoftCube(new Vector3(0f, h * 0.5f, r + 0.1f), new Vector3(0.2f, 0.34f, 0.2f), 0.05f);
            }
        }

        // Néon sous le cercle du haut et éclairs peints sur le fût
        b.matter = Matter.Neon;
        b.Ring(new Vector3(0f, h - 0.17f, 0f), Vector3.up, r + 0.03f, 0.035f, 32, 6);
        for (int i = 0; i < 4; i++)
        {
            using (b.At(Vector3.zero, new Vector3(0f, i * 90f, 0f)))
            using (b.At(new Vector3(0f, h * 0.48f, -r - 0.02f)))
                b.Plate(Shapes.Bolt(0.62f), 0.05f);
        }

        PropPart skin = prop.Add("Peau", Finish.Marble, new Vector3(0f, h, 0f), default, shell);
        b = skin.mesh;
        b.matter = Matter.Plain;
        b.Lathe(new[] { new Vector2(r, 0f), new Vector2(r - 0.1f, 0.05f), new Vector2(0.8f, 0.06f), new Vector2(0f, 0.06f) }, 32, 60f);
        b.matter = Matter.Neon;
        b.Ring(new Vector3(0f, 0.065f, 0f), Vector3.up, 0.95f, 0.03f, 28, 4);
        // Une flèche au centre : ici, on saute.
        using (b.At(new Vector3(0f, 0.075f, 0f), Up))
            b.Plate(Shapes.Arrow(1.1f, 1.2f), 0.04f);

        MeshBuilder solid = new MeshBuilder(Matter.Plain);
        solid.Prism(MeshBuilder.Regular(16, r + 0.1f), 0f, h + 0.05f);
        prop.SolidShape(solid);
        prop.triggerCenter = new Vector3(0f, h + 0.55f, 0f);
        prop.triggerSize = new Vector3(3.6f, 0.95f, 3.6f);
        return prop;
    }

    static void Hoop(MeshBuilder b, float radius, float y)
    {
        b.Lathe(new[]
        {
            new Vector2(radius - 0.12f, y - 0.09f), new Vector2(radius, y - 0.09f), new Vector2(radius + 0.03f, y),
            new Vector2(radius, y + 0.09f), new Vector2(radius - 0.12f, y + 0.09f)
        }, 32);
    }

    /// <summary>
    /// Panneau de wall boost, construit couché : son dos est à y = 0 et il pousse vers le haut (Y).
    /// Une fois redressé contre un mur, son haut est vers -Z.
    /// </summary>
    public static Prop WallBoost()
    {
        Prop prop = new Prop("Wall boost", Finish.Violet);
        MeshBuilder b = prop.Body.mesh;
        const float w = 2f, l = 2.5f;       // demi-largeur, demi-hauteur
        b.matter = Matter.Dark.Shaded(0.8f);
        b.Prism(Shapes.CutRectangle(w * 2f, l * 2f, 0.6f), 0f, 0.22f, 0.96f);
        b.matter = Matter.Steel;
        foreach (float x in new[] { -1.45f, 1.45f })
            foreach (float z in new[] { -2.1f, 2.1f })
                b.Rod(new Vector3(x, 0.2f, z), new Vector3(x, 0.3f, z), 0.12f, 6);

        // Le soufflet : des cadres de plus en plus petits qui sortent du mur. On lit tout de suite « ça pousse ».
        PropPart panel = prop.Add("Panneau", Finish.Violet, new Vector3(0f, 0.22f, 0f));
        b = panel.mesh;
        float[] size = { 1f, 0.78f, 0.56f };
        for (int i = 0; i < size.Length; i++)
        {
            Vector2[] frame = Shapes.CutRectangle(3.3f * size[i], 4.2f * size[i], 0.55f * size[i]);
            float y = i * 0.2f;
            b.matter = Matter.Dark.Shaded(0.6f + i * 0.25f);
            b.Prism(frame, y, y + 0.2f, 0.93f, false);
            b.matter = Matter.Neon;
            Vector3[] path = new Vector3[frame.Length];
            for (int k = 0; k < frame.Length; k++)
                path[k] = new Vector3(frame[k].x * 0.95f, y + 0.2f, frame[k].y * 0.95f);
            b.Tube(path, 0.055f, 6, true);
        }

        b.matter = Matter.Neon;
        using (b.At(new Vector3(0f, 0.64f, 0f), Up + new Vector3(0f, 180f, 0f)))
            b.Plate(Shapes.Bolt(1.5f), 0.08f);

        prop.Solid(new Vector3(0f, 0.2f, 0f), new Vector3(w * 2f, 0.4f, l * 2f));
        prop.triggerCenter = new Vector3(0f, 0.8f, 0f);
        prop.triggerSize = new Vector3(w * 2f, 1.6f, l * 2f);
        return prop;
    }

    /// <summary>Dalle à flèches qui défilent vers l'avant (+Z).</summary>
    public static Prop SpeedFloor()
    {
        Prop prop = new Prop("Sol accélérateur", Finish.Cyan).Stretch(4f, 0.15f, 10f);
        MeshBuilder b = prop.Body.mesh;
        b.matter = Matter.Plain.WithEdges();
        b.Box(new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0.9f, 0.5f), false);
        b.matter = Matter.Plain.With(Pattern.Chevrons).WithEdges();
        b.Quad(new Vector3(-0.5f, 1f, -0.5f), new Vector3(0.5f, 1f, -0.5f), new Vector3(0.5f, 1f, 0.5f), new Vector3(-0.5f, 1f, 0.5f), MeshBuilder.Left | MeshBuilder.Right);
        prop.Solid(new Vector3(0f, 0.5f, 0f), Vector3.one);
        // La zone monte à 1,2 m au-dessus de la dalle (elle est étirée avec elle : 8 × 0,15 m).
        prop.triggerCenter = new Vector3(0f, 4f, 0f);
        prop.triggerSize = new Vector3(1f, 8f, 1f);
        return prop;
    }

    // ---------- Repères (visibles seulement dans le créateur) ----------

    /// <summary>Silhouette du joueur et flèche de son regard.</summary>
    public static Prop PlayerStart()
    {
        Prop prop = new Prop("Départ du joueur", Finish.Cyan);
        MeshBuilder b = prop.Body.mesh;
        b.matter = Matter.Neon;
        b.Ring(new Vector3(0f, 0.06f, 0f), Vector3.up, 0.95f, 0.06f, 32, 6);
        using (b.At(new Vector3(0f, 0.06f, 1.75f), new Vector3(90f, 0f, 0f)))
            b.Plate(Shapes.Arrow(1.1f, 1.3f), 0.08f);

        // Un petit bonhomme costaud, guitare en bandoulière
        b.matter = Matter.Paint;
        foreach (float x in new[] { -0.17f, 0.17f })
        {
            b.SoftCube(new Vector3(x, 0.42f, 0f), new Vector3(0.24f, 0.76f, 0.28f), 0.05f);
            b.SoftCube(new Vector3(x * 2.35f, 1.12f, 0.05f), new Vector3(0.18f, 0.62f, 0.22f), 0.05f);
        }
        b.SoftCube(new Vector3(0f, 1.12f, 0f), new Vector3(0.56f, 0.68f, 0.32f), 0.08f);
        b.Sphere(new Vector3(0f, 1.7f, 0f), 0.24f, 14, 9);
        b.matter = Matter.Neon;
        b.Cube(new Vector3(0f, 1.73f, 0.17f), new Vector3(0.36f, 0.1f, 0.16f));     // visière
        for (int i = 0; i < 4; i++)                                                 // crête
            b.Rod(new Vector3(0f, 1.88f, 0.12f - i * 0.1f), new Vector3(0f, 2.13f - i * 0.04f, 0.08f - i * 0.13f), 0.05f, 5, 0.01f);
        b.matter = Matter.Paint.Shaded(1.7f);
        using (b.At(new Vector3(0f, 1f, 0.24f), new Vector3(0f, 180f, 62f), Vector3.one * 0.155f))
            GuitarModels.Sketch(b);

        prop.Solid(new Vector3(0f, 1f, 0f), new Vector3(1.1f, 2f, 1.1f));
        prop.Solid(new Vector3(0f, 0.1f, 1.3f), new Vector3(1.2f, 0.2f, 2.2f));
        return prop;
    }

    /// <summary>Une cerise au-dessus d'un cercle : c'est ici que les fruits arrivent.</summary>
    public static Prop FruitSpawn()
    {
        Prop prop = new Prop("Apparition de fruits", Finish.Pink);
        MeshBuilder b = prop.Body.mesh;
        b.matter = Matter.Neon;
        b.Ring(new Vector3(0f, 0.06f, 0f), Vector3.up, 2f, 0.06f, 40, 6);
        for (int i = 0; i < 4; i++)
        {
            using (b.At(Vector3.zero, new Vector3(0f, i * 90f, 0f)))
            using (b.At(new Vector3(0f, 0.06f, 1.45f), new Vector3(90f, 180f, 0f)))
                b.Plate(Shapes.Arrow(0.5f, 0.6f), 0.06f);
        }

        b.matter = Matter.Paint.Shaded(1.5f);
        b.Sphere(new Vector3(-0.62f, 1.55f, 0f), 0.62f, 20, 14);
        b.Sphere(new Vector3(0.6f, 1.3f, 0.1f), 0.62f, 20, 14);

        PropPart stem = prop.Add("Queue", Finish.Green);
        b = stem.mesh;
        b.matter = Matter.Paint.Shaded(1.2f);
        b.Tube(new[] { new Vector3(-0.6f, 2.1f, 0f), new Vector3(-0.45f, 2.6f, 0f), new Vector3(-0.05f, 3.05f, 0f), new Vector3(0.15f, 3.25f, 0f) }, 0.055f, 6);
        b.Tube(new[] { new Vector3(0.58f, 1.85f, 0.1f), new Vector3(0.5f, 2.45f, 0.06f), new Vector3(0.28f, 2.95f, 0f), new Vector3(0.15f, 3.25f, 0f) }, 0.055f, 6);
        b.matter = Matter.Paint.Shaded(1.4f);
        using (b.At(new Vector3(0.62f, 3.3f, 0f), new Vector3(20f, 0f, -72f)))
            b.Plate(new[] { new Vector2(0f, -0.5f), new Vector2(-0.24f, -0.12f), new Vector2(-0.2f, 0.2f), new Vector2(0f, 0.55f), new Vector2(0.2f, 0.2f), new Vector2(0.24f, -0.12f) }, 0.08f, 0.03f);

        prop.Solid(new Vector3(0f, 1.7f, 0f), new Vector3(2.4f, 3.4f, 1.4f));
        prop.Solid(new Vector3(0f, 0.1f, 0f), new Vector3(3.6f, 0.2f, 3.6f));
        return prop;
    }
}
