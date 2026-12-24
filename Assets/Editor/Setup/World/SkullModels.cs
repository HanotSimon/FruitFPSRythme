using UnityEngine;

/// <summary>Le crâne géant à crête de néon : la mascotte du décor.</summary>
public static class SkullModels
{
    public static Prop Skull()
    {
        Prop prop = new Prop("Crâne géant", Finish.Bone);
        MeshBuilder b = prop.Body.mesh;
        b.matter = Matter.Plain;
        Sculpt.Skin(b, Shape, new Vector3(-2.9f, -0.5f, -3f), new Vector3(2.9f, 6.6f, 3.6f), 0.145f);

        // Dents : une rangée en haut, une en bas
        b.matter = Matter.Plain.Shaded(1.35f);
        for (int row = 0; row < 2; row++)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = (i - 3.5f) * 0.19f;
                float height = (row == 0 ? 0.42f : 0.34f) - Mathf.Abs(i - 3.5f) * 0.03f;
                Vector3 at = new Vector3(Mathf.Sin(a) * 1.32f, row == 0 ? 1.4f : 1f, -0.86f - Mathf.Cos(a) * 1.18f);
                using (b.At(at, new Vector3(0f, -a * Mathf.Rad2Deg, 0f)))
                    b.SoftCube(Vector3.zero, new Vector3(0.245f, height, 0.24f), 0.05f);
            }
        }

        // Braises au fond des orbites
        PropPart eyes = prop.Add("Yeux", Finish.Bone);
        eyes.mesh.matter = Matter.Neon;
        foreach (float x in new[] { -0.92f, 0.92f })
            eyes.mesh.Sphere(new Vector3(x, 3.06f, -1.42f), 0.24f, 14, 9);

        // La crête : des lames de néon le long du crâne
        PropPart crest = prop.Add("Crete", Finish.Ambience);
        b = crest.mesh;
        for (int i = 0; i < 9; i++)
        {
            float t = i / 8f, a = Mathf.Lerp(-62f, 78f, t) * Mathf.Deg2Rad;
            Vector3 root = new Vector3(0f, 3.95f + Mathf.Cos(a) * 2.05f, 0.45f + Mathf.Sin(a) * 2.5f);
            float size = 0.75f + 0.75f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 0.85f + 0.15f));
            using (b.At(root, new Vector3(a * Mathf.Rad2Deg * 0.8f + 12f, 90f, 0f)))
            {
                b.matter = Matter.Plain.Shaded(0.8f).WithEdges();
                b.Plate(new[] { new Vector2(-0.3f, -0.25f), new Vector2(-0.34f, size * 0.45f), new Vector2(0.05f, size * 1.5f), new Vector2(0.3f, size * 0.4f), new Vector2(0.3f, -0.25f) }, 0.16f);
            }
        }

        prop.Solid(new Vector3(0f, 3.9f, 0.5f), new Vector3(3.5f, 3.4f, 4.2f));
        prop.Solid(new Vector3(0f, 1.6f, -0.9f), new Vector3(2.9f, 3.2f, 2.4f));
        prop.Solid(new Vector3(0f, 1.4f, 0.9f), new Vector3(2.4f, 2.8f, 1.8f));
        return prop;
    }

    static float Shape(Vector3 p)
    {
        // Le crâne est symétrique : on ne modèle que la moitié droite.
        p.x = Mathf.Abs(p.x);

        float d = Sculpt.Ellipsoid(p, new Vector3(0f, 4.05f, 0.5f), new Vector3(2.1f, 2.05f, 2.55f));
        d = Sculpt.Join(d, Sculpt.Ellipsoid(p, new Vector3(0f, 2.75f, -0.75f), new Vector3(1.6f, 1.3f, 1.35f)), 0.6f);           // face
        d = Sculpt.Join(d, Sculpt.Capsule(p, new Vector3(0f, 3.62f, -1.98f), new Vector3(1.5f, 3.72f, -1.45f), 0.26f, 0.3f), 0.3f);   // arcade
        d = Sculpt.Join(d, Sculpt.Capsule(p, new Vector3(1.15f, 2.25f, -1.7f), new Vector3(2.02f, 2.7f, -0.35f), 0.33f, 0.24f), 0.28f); // pommette
        d = Sculpt.Join(d, Sculpt.Capsule(p, new Vector3(2.02f, 2.7f, -0.35f), new Vector3(1.95f, 3f, 0.7f), 0.22f, 0.26f), 0.3f);
        d = Sculpt.Join(d, Sculpt.RoundBox(p, new Vector3(0f, 1.78f, -1.12f), new Vector3(1.08f, 0.5f, 0.96f), 0.42f), 0.3f);        // mâchoire du haut
        d = Sculpt.Carve(d, Sculpt.Ellipsoid(p, new Vector3(2.35f, 3.5f, -0.75f), new Vector3(0.55f, 0.8f, 0.9f)), 0.4f);        // tempe

        // Mâchoire du bas : un fer à cheval et ses branches montantes
        float jaw = Sculpt.Capsule(p, new Vector3(0f, 0.52f, -1.95f), new Vector3(1.02f, 0.58f, -1.35f), 0.42f, 0.4f);
        jaw = Sculpt.Join(jaw, Sculpt.Capsule(p, new Vector3(1.02f, 0.58f, -1.35f), new Vector3(1.5f, 0.85f, 0.15f), 0.4f, 0.34f), 0.25f);
        jaw = Sculpt.Join(jaw, Sculpt.Capsule(p, new Vector3(1.5f, 0.85f, 0.15f), new Vector3(1.62f, 2.5f, 0.45f), 0.34f, 0.26f), 0.25f);
        d = Sculpt.Join(d, jaw, 0.12f);

        // Orbites en colère : plus hautes vers l'extérieur
        Vector3 eye = p - new Vector3(0.92f, 3f, -2.05f);
        float turn = 0.35f, cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
        eye = new Vector3(eye.x * cos + eye.y * sin, -eye.x * sin + eye.y * cos, eye.z);
        d = Sculpt.Carve(d, Sculpt.Ellipsoid(eye, Vector3.zero, new Vector3(0.72f, 0.56f, 1.15f)), 0.12f);

        // Nez : deux larmes renversées
        d = Sculpt.Carve(d, Sculpt.Capsule(p, new Vector3(0.04f, 2.72f, -2.08f), new Vector3(0.24f, 2.14f, -1.98f), 0.18f, 0.27f), 0.06f);
        // Arrière de la bouche
        d = Sculpt.Carve(d, Sculpt.RoundBox(p, new Vector3(0f, 1.2f, -0.2f), new Vector3(0.95f, 0.45f, 1.5f), 0.2f), 0.1f);
        return d;
    }
}
