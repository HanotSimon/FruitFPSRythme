using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Donne corps au plan d'une arène (<see cref="ArenaShapes"/>) : le sol, son dessous, les murs du bord et les collisions.
/// </summary>
public static class ArenaBuilder
{
    /// <summary>Épaisseur du sol : assez pour que rien ne passe au travers, même très vite.</summary>
    public const float FloorThickness = 3f;
    public const float WallThickness = 1.5f;
    // Largeur visée pour un panneau de mur.
    const float PanelLength = 10f;
    // Les murs descendent un peu sous le sol : on ne voit jamais le jour entre les deux.
    const float WallFoot = 6f;

    // ---------- Images ----------

    /// <summary>Le dessus du sol (matériau Pulp/Floor).</summary>
    public static MeshBuilder Floor(ArenaSettings arena)
    {
        MeshBuilder b = new MeshBuilder(Matter.Block);

        foreach (FloorPiece piece in ArenaShapes.Pieces(arena))
        {
            Vector2[] c = piece.corners;
            if (c.Length == 4)
            {
                // Coins 0 à 3 : bas gauche, haut gauche, haut droite, bas droite.
                int lit = (piece.open[0] ? MeshBuilder.Left : 0) | (piece.open[1] ? MeshBuilder.Top : 0)
                    | (piece.open[2] ? MeshBuilder.Right : 0) | (piece.open[3] ? MeshBuilder.Bottom : 0);
                b.Quad(Point(c[0]), Point(c[3]), Point(c[2]), Point(c[1]), lit);
            }
            else
            {
                Vector3[] corners = new Vector3[c.Length];
                for (int i = 0; i < c.Length; i++)
                    corners[i] = Point(c[i]);
                b.Fan(corners);
            }
        }

        return b;
    }

    /// <summary>La tranche du sol, son dessous et les murs (matériau Pulp/Block).</summary>
    public static MeshBuilder Body(ArenaSettings arena)
    {
        MeshBuilder b = new MeshBuilder(Matter.Block);

        foreach (FloorPiece piece in ArenaShapes.Pieces(arena))
        {
            float width = (piece.corners[0] - piece.center).magnitude;
            if (piece.bridge)
            {
                Underside(b, piece, 0f, 1f, 0.6f, 0.75f, true);
                continue;
            }

            // Comme une île arrachée au sol : une tranche nette, puis deux étages de plus en plus étroits.
            float depth = Mathf.Clamp(width * 0.55f, 4f, 26f);
            Underside(b, piece, 0f, 1f, 1.6f, 1f, false);
            Underside(b, piece, 1.6f, 0.94f, 1.6f + depth * 0.45f, 0.72f, false);
            Underside(b, piece, 1.6f + depth * 0.45f, 0.72f, 1.6f + depth, 0.18f, true);
            Step(b, piece, 1.6f, 1f, 0.94f);
        }

        if (arena.wallHeight > 0f)
            Walls(b, ArenaShapes.WallOutline(arena), arena.wallHeight);

        return b;
    }

    static Vector3 Point(Vector2 p, float y = 0f)
    {
        return new Vector3(p.x, y, p.y);
    }

    static Vector2 Toward(FloorPiece piece, int corner, float scale)
    {
        return piece.center + (piece.corners[corner % piece.corners.Length] - piece.center) * scale;
    }

    // Une bande sous le bord du sol, de la profondeur y0 à y1, qui se resserre vers le centre du morceau.
    static void Underside(MeshBuilder b, FloorPiece piece, float y0, float scale0, float y1, float scale1, bool close)
    {
        int n = piece.corners.Length;
        for (int i = 0; i < n; i++)
        {
            if (!piece.open[i])
                continue;
            b.Quad(Point(Toward(piece, i + 1, scale1), -y1), Point(Toward(piece, i, scale1), -y1),
                Point(Toward(piece, i, scale0), -y0), Point(Toward(piece, i + 1, scale0), -y0),
                n > 8 ? MeshBuilder.Top : -1);
        }

        if (!close)
            return;

        Vector3[] end = new Vector3[n];
        for (int i = 0; i < n; i++)
            end[n - 1 - i] = Point(Toward(piece, i, scale1), -y1);
        b.Fan(end, 0);
    }

    // La marche entre la tranche et le premier étage.
    static void Step(MeshBuilder b, FloorPiece piece, float y, float outer, float inner)
    {
        for (int i = 0; i < piece.corners.Length; i++)
        {
            if (piece.open[i])
            {
                b.Quad(Point(Toward(piece, i, outer), -y), Point(Toward(piece, i + 1, outer), -y),
                    Point(Toward(piece, i + 1, inner), -y), Point(Toward(piece, i, inner), -y), 0);
            }
        }
    }

    // Les murs n'ont pas de face extérieure : dans le créateur, on voit donc l'arène à travers quand on en fait le tour.
    static void Walls(MeshBuilder b, Vector2[] outline, float height)
    {
        Matter wall = Matter.Block.With(Pattern.Equalizer);
        Vector2[] outer = MeshBuilder.Inset(outline, -WallThickness);

        for (int i = 0; i < outline.Length; i++)
        {
            int j = (i + 1) % outline.Length;
            Vector2 from = outline[i], to = outline[j];
            int panels = Mathf.Max(1, Mathf.RoundToInt((to - from).magnitude / PanelLength));

            b.matter = wall;
            for (int p = 0; p < panels; p++)
            {
                Vector2 left = Vector2.Lerp(from, to, p / (float)panels), right = Vector2.Lerp(from, to, (p + 1f) / panels);
                b.Quad(Point(left), Point(right), Point(right, height), Point(left, height));
            }

            // Le pied du mur, visible quand il y a du vide devant.
            b.matter = Matter.Block;
            b.Quad(Point(from, -WallFoot), Point(to, -WallFoot), Point(to), Point(from), 0);
            b.Quad(Point(outer[i], height), Point(from, height), Point(to, height), Point(outer[j], height), MeshBuilder.Left | MeshBuilder.Right);
        }
    }

    // ---------- Collisions ----------

    /// <summary>Ajoute les collisions sous « parent ». Les meshes créés sont rendus à l'appelant, qui devra les détruire.</summary>
    /// <param name="editing">Créateur : les murs ne se touchent que de l'intérieur, pour pouvoir viser l'arène depuis dehors.</param>
    public static void AddColliders(Transform parent, ArenaSettings arena, bool editing, List<Mesh> created)
    {
        foreach (FloorPiece piece in ArenaShapes.Pieces(arena))
        {
            if (piece.corners.Length == 4)
                FloorBox(parent, piece);
            else
                FloorPrism(parent, piece, created);
        }

        if (arena.wallHeight <= 0f)
            return;

        Vector2[] outline = ArenaShapes.WallOutline(arena);
        if (editing)
        {
            MeshBuilder inside = new MeshBuilder(Matter.Plain);
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 from = outline[i], to = outline[(i + 1) % outline.Length];
                inside.Quad(Point(from, -WallFoot), Point(to, -WallFoot), Point(to, arena.wallHeight), Point(from, arena.wallHeight));
            }

            Mesh mesh = inside.ToMesh("Murs (intérieur)");
            created.Add(mesh);
            Child(parent, "Murs").AddComponent<MeshCollider>().sharedMesh = mesh;
            return;
        }

        for (int i = 0; i < outline.Length; i++)
            WallBox(parent, outline, i, arena.wallHeight);
    }

    static GameObject Child(Transform parent, string name)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        return child;
    }

    static void FloorBox(Transform parent, FloorPiece piece)
    {
        Vector2 side = piece.corners[1] - piece.corners[0], across = piece.corners[3] - piece.corners[0];
        Vector2 middle = (piece.corners[0] + piece.corners[2]) * 0.5f;
        // Un pont mord un peu sur les îles : aucune fente où se prendre les pieds.
        float extra = piece.bridge ? 1f : 0f;

        GameObject child = Child(parent, piece.bridge ? "Pont" : "Sol");
        child.transform.localPosition = Point(middle, -FloorThickness * 0.5f);
        child.transform.localRotation = Quaternion.LookRotation(Point(side), Vector3.up);
        child.AddComponent<BoxCollider>().size = new Vector3(across.magnitude, FloorThickness, side.magnitude + extra);
    }

    static void FloorPrism(Transform parent, FloorPiece piece, List<Mesh> created)
    {
        MeshBuilder b = new MeshBuilder(Matter.Plain);
        b.Prism(piece.corners, -FloorThickness, 0f);
        Mesh mesh = b.ToMesh("Sol (collision)");
        created.Add(mesh);

        MeshCollider collider = Child(parent, "Sol").AddComponent<MeshCollider>();
        collider.convex = true;
        collider.sharedMesh = mesh;
    }

    static void WallBox(Transform parent, Vector2[] outline, int index, float height)
    {
        int n = outline.Length;
        Vector2 from = outline[index], to = outline[(index + 1) % n];
        Vector2 along = (to - from).normalized, outside = new Vector2(-along.y, along.x);

        // Dans un angle, les deux murs se rejoignent dehors : on les prolonge juste assez.
        from -= along * CornerReach(outline[(index + n - 1) % n], from, to);
        to += along * CornerReach(from, to, outline[(index + 2) % n]);

        Vector2 middle = (from + to) * 0.5f + outside * (WallThickness * 0.5f);
        GameObject child = Child(parent, "Mur");
        child.transform.localPosition = Point(middle, (height - WallFoot) * 0.5f);
        child.transform.localRotation = Quaternion.LookRotation(Point(along), Vector3.up);
        child.AddComponent<BoxCollider>().size = new Vector3(WallThickness, height + WallFoot, (to - from).magnitude);
    }

    static float CornerReach(Vector2 before, Vector2 corner, Vector2 after)
    {
        Vector2 a = (corner - before).normalized, b = (after - corner).normalized;
        float turn = Mathf.Atan2(a.x * b.y - a.y * b.x, Vector2.Dot(a, b));
        // Sens des aiguilles d'une montre : un angle qui tourne à droite (négatif) est un coin de l'arène.
        return turn < 0f ? WallThickness * Mathf.Tan(Mathf.Min(-turn * 0.5f, 1.2f)) : 0f;
    }
}
