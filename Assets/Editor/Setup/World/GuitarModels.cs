using UnityEngine;

/// <summary>La guitare en V, plantée sur ses deux pointes, manche vers le ciel.</summary>
public static class GuitarModels
{
    // Contour du corps, vu de face : deux ailes vers le bas, le manche part du haut.
    static readonly Vector2[] Body =
    {
        new Vector2(-0.62f, 5.75f), new Vector2(0.62f, 5.75f), new Vector2(1.02f, 5.05f), new Vector2(3.05f, 0.25f), new Vector2(2.85f, -0.35f), new Vector2(2.05f, -0.4f),
        new Vector2(0.42f, 2.55f), new Vector2(0f, 2.75f), new Vector2(-0.42f, 2.55f), new Vector2(-2.05f, -0.4f), new Vector2(-2.85f, -0.35f), new Vector2(-3.05f, 0.25f), new Vector2(-1.02f, 5.05f)
    };

    static readonly Vector2[] Headstock =
    {
        new Vector2(-0.3f, 10.7f), new Vector2(-0.62f, 11.3f), new Vector2(-0.5f, 12.3f), new Vector2(0f, 13.1f), new Vector2(0.5f, 12.3f), new Vector2(0.62f, 11.3f), new Vector2(0.3f, 10.7f)
    };

    public static Prop Guitar()
    {
        Prop prop = new Prop("Guitare géante", Finish.Pink);
        // Toute la guitare penche un peu et s'enfonce dans le sol.
        PropPart guitar = prop.Add("Guitare", Finish.Pink, new Vector3(0f, 0f, 0f), new Vector3(9f, 0f, -5f));
        MeshBuilder b = guitar.mesh;

        b.matter = Matter.Paint.WithEdges();
        b.Plate(Body, 0.62f, 0.1f, Matter.Paint.Shaded(1.6f));
        b.Plate(Headstock, 0.3f, 0.05f, Matter.Paint.Shaded(1.6f));

        // Plaque noire sous les micros
        b.matter = Matter.Dark.Shaded(0.7f);
        using (b.At(new Vector3(0f, 0f, -0.33f)))
            b.Plate(new[] { new Vector2(-0.5f, 5.55f), new Vector2(0.5f, 5.55f), new Vector2(0.78f, 4.9f), new Vector2(1.55f, 2.95f), new Vector2(0.9f, 2.55f), new Vector2(0f, 2.98f), new Vector2(-0.66f, 2.9f), new Vector2(-0.72f, 4.9f) }, 0.06f);

        // Manche et touche
        b.matter = Matter.Paint.Shaded(0.7f);
        b.SoftCube(new Vector3(0f, 8f, -0.12f), new Vector3(0.62f, 6f, 0.36f), 0.1f);
        b.matter = Matter.Dark.Shaded(0.5f);
        b.Cube(new Vector3(0f, 7.95f, -0.34f), new Vector3(0.6f, 5.7f, 0.1f));
        b.matter = Matter.Chrome;
        float fret = 10.75f;
        for (int i = 0; i < 16; i++)
        {
            b.Cube(new Vector3(0f, fret, -0.4f), new Vector3(0.6f, i == 0 ? 0.09f : 0.035f, 0.05f));
            // Les frettes se resserrent vers le corps, comme sur une vraie.
            fret -= 0.62f * Mathf.Pow(0.93f, i);
            if (fret < 5.3f)
                break;
        }

        // Micros, chevalet, mécaniques
        b.matter = Matter.Dark.Shaded(0.25f);
        b.SoftCube(new Vector3(0f, 4.75f, -0.42f), new Vector3(0.86f, 0.42f, 0.2f), 0.04f);
        b.SoftCube(new Vector3(0f, 3.85f, -0.42f), new Vector3(0.86f, 0.42f, 0.2f), 0.04f);
        b.matter = Matter.Chrome;
        for (int i = 0; i < 6; i++)
        {
            float x = StringX(i, 0.68f);
            b.Rod(new Vector3(x, 4.75f, -0.5f), new Vector3(x, 4.75f, -0.55f), 0.04f, 6);
            b.Rod(new Vector3(x, 3.85f, -0.5f), new Vector3(x, 3.85f, -0.55f), 0.04f, 6);
        }
        b.SoftCube(new Vector3(0f, 3.3f, -0.43f), new Vector3(0.95f, 0.2f, 0.2f), 0.05f);
        b.SoftCube(new Vector3(0f, 2.98f, -0.41f), new Vector3(0.8f, 0.14f, 0.16f), 0.04f);
        for (int i = 0; i < 6; i++)
        {
            float side = i < 3 ? -1f : 1f, y = 11.25f + i % 3 * 0.45f;
            b.Rod(new Vector3(side * 0.4f, y, -0.05f), new Vector3(side * 0.95f, y, -0.05f), 0.05f, 6);
            b.SoftCube(new Vector3(side * 0.98f, y, -0.05f), new Vector3(0.22f, 0.3f, 0.12f), 0.04f);
            b.Rod(new Vector3(side * 0.28f, y, -0.12f), new Vector3(side * 0.28f, y, -0.36f), 0.07f, 8);
        }
        foreach (Vector2 knob in new[] { new Vector2(1.12f, 3.2f), new Vector2(1.5f, 2.35f), new Vector2(1.88f, 1.5f) })
            b.Rod(new Vector3(knob.x, knob.y, -0.3f), new Vector3(knob.x, knob.y, -0.52f), 0.17f, 12, 0.14f);

        // Cordes et repères en néon doré
        PropPart strings = prop.Add("Cordes", Finish.Gold, default, default, guitar);
        b = strings.mesh;
        b.matter = Matter.Neon;
        for (int i = 0; i < 6; i++)
        {
            float low = StringX(i, 0.68f), nut = StringX(i, 0.44f);
            float side = i < 3 ? -1f : 1f, peg = 11.25f + (i < 3 ? i : 5 - i) * 0.45f;
            b.Tube(new[] { new Vector3(low, 3.3f, -0.56f), new Vector3(nut, 10.75f, -0.46f), new Vector3(side * 0.28f, peg, -0.3f) }, 0.016f, 4);
        }
        foreach (float y in new[] { 9.8f, 8.72f, 7.75f, 6.45f })
        {
            using (b.At(new Vector3(0f, y, -0.4f)))
                b.Plate(new[] { new Vector2(0f, 0.2f), new Vector2(0.15f, 0f), new Vector2(0f, -0.2f), new Vector2(-0.15f, 0f) }, 0.04f);
        }

        // Pied : le sol éclaté autour des pointes
        StageModels.Rubble(prop.Body.mesh, new Vector3(-2.35f, 0f, 0f), 0.75f, 6);
        StageModels.Rubble(prop.Body.mesh, new Vector3(2.45f, 0f, 0f), 0.75f, 6);

        prop.Solid(new Vector3(-1.7f, 2.5f, 0.3f), new Vector3(1.4f, 5.4f, 0.8f), new Vector3(9f, 0f, -28f));
        prop.Solid(new Vector3(1.7f, 2.5f, 0.3f), new Vector3(1.4f, 5.4f, 0.8f), new Vector3(9f, 0f, 18f));
        prop.Solid(new Vector3(0.72f, 8.3f, 1.25f), new Vector3(1.2f, 9.6f, 0.7f), new Vector3(9f, 0f, -5f));
        return prop;
    }

    static float StringX(int i, float width)
    {
        return (i / 5f - 0.5f) * width;
    }

    /// <summary>Guitare toute simple, pour les petites silhouettes (même forme, sans les détails).</summary>
    public static void Sketch(MeshBuilder b)
    {
        using (b.At(new Vector3(0f, -4f, 0f)))
        {
            b.Plate(Body, 0.9f);
            b.Cube(new Vector3(0f, 8f, 0f), new Vector3(0.7f, 6f, 0.7f));
            b.Plate(Headstock, 0.7f);
        }
    }
}
