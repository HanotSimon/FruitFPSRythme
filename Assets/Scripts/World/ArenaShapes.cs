using System.Collections.Generic;
using UnityEngine;

/// <summary>Un morceau de sol convexe, vu de dessus (x, z). Le dessus du sol est toujours à y = 0.</summary>
public class FloorPiece
{
    /// <summary>Coins, dans le sens des aiguilles d'une montre vu de dessus.</summary>
    public Vector2[] corners;
    /// <summary>open[i] : le côté du coin i au coin i+1 donne sur le vide.</summary>
    public bool[] open;
    /// <summary>Point vers lequel le dessous s'amincit.</summary>
    public Vector2 center;
    public bool bridge;
}

/// <summary>
/// Le plan des arènes générées : quelle forme a le sol, où passent les murs, est-ce qu'un point est au-dessus du sol.
/// Aucune image ici, seulement de la géométrie : le jeu, le créateur et le générateur de maps s'en servent.
/// </summary>
public static class ArenaShapes
{
    // Trous entre les îles : un dash parcourt environ 7,5 m, un saut un peu plus.
    const float MinGap = 4f;
    const float MaxGap = 6.5f;
    // En dessous, les îles seraient trop petites pour s'y battre.
    const float SmallestIslands = 45f;

    class Plan
    {
        public ArenaShape shape;
        public float size;
        public string prefab;
        public List<FloorPiece> pieces;
        public Vector2[] walls;
        public Bounds bounds;
    }

    // Le générateur pose des centaines de questions sur la même arène : on garde le dernier plan.
    static Plan last;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        last = null;
    }

    // ---------- Questions utiles à tout le monde ----------

    /// <summary>Vrai si le point (x, z) est au-dessus du sol, à au moins « margin » mètres du bord.</summary>
    public static bool Contains(ArenaSettings arena, float x, float z, float margin = 0f)
    {
        Plan plan = PlanOf(arena);
        Vector2 point = new Vector2(x, z);

        // Arène faite dans Unity : on ne connaît que son étendue.
        if (plan.pieces.Count == 0)
        {
            return x >= plan.bounds.min.x + margin && x <= plan.bounds.max.x - margin
                && z >= plan.bounds.min.z + margin && z <= plan.bounds.max.z - margin;
        }

        bool inside = false;
        foreach (FloorPiece piece in plan.pieces)
        {
            if (Inside(piece.corners, point))
            {
                inside = true;
                break;
            }
        }

        if (!inside || margin <= 0f)
            return inside;

        // Assez loin de tous les bords qui donnent sur le vide (ou sur un mur).
        foreach (FloorPiece piece in plan.pieces)
        {
            for (int i = 0; i < piece.corners.Length; i++)
            {
                if (piece.open[i] && DistanceToSegment(point, piece.corners[i], piece.corners[(i + 1) % piece.corners.Length]) < margin)
                    return false;
            }
        }

        return true;
    }

    public static bool Contains(ArenaSettings arena, Vector3 point, float margin = 0f)
    {
        return Contains(arena, point.x, point.z, margin);
    }

    /// <summary>Étendue du sol en x et z. En hauteur : du sol (y = 0) au haut des murs.</summary>
    public static Bounds Bounds(ArenaSettings arena)
    {
        Bounds bounds = PlanOf(arena).bounds;
        if (arena.shape != ArenaShape.Project)
        {
            float height = Mathf.Max(1f, arena.wallHeight);
            bounds = new Bounds(new Vector3(bounds.center.x, height * 0.5f, bounds.center.z), new Vector3(bounds.size.x, height, bounds.size.z));
        }

        return bounds;
    }

    /// <summary>Les morceaux de sol (aucun pour une arène du projet). Ne pas les modifier : ils sont partagés.</summary>
    public static IReadOnlyList<FloorPiece> Pieces(ArenaSettings arena)
    {
        return PlanOf(arena).pieces;
    }

    /// <summary>Contour où se dressent les murs du bord, dans le sens des aiguilles d'une montre vu de dessus. Null pour une arène du projet.</summary>
    public static Vector2[] WallOutline(ArenaSettings arena)
    {
        return PlanOf(arena).walls;
    }

    // ---------- Plans ----------

    static Plan PlanOf(ArenaSettings arena)
    {
        if (last != null && last.shape == arena.shape && last.size == arena.size && last.prefab == arena.prefab)
            return last;

        Plan plan = new Plan { shape = arena.shape, size = arena.size, prefab = arena.prefab, pieces = new List<FloorPiece>() };
        float size = Mathf.Clamp(arena.size, 5f, 500f);
        float half = size * 0.5f;

        switch (arena.shape)
        {
            case ArenaShape.Circle:
                plan.walls = MeshBuilder.Regular(24, half, 7.5f);
                plan.pieces.Add(Piece(plan.walls));
                break;

            case ArenaShape.Hexagon:
                plan.walls = MeshBuilder.Regular(6, half, 30f);
                plan.pieces.Add(Piece(plan.walls));
                break;

            case ArenaShape.Corridor:
                // Long et étroit, mais toujours assez large pour deux fruits de front.
                plan.walls = Rectangle(Vector2.zero, Mathf.Clamp(size * 0.3f, 12f, 40f) * 0.5f, size * 0.8f);
                plan.pieces.Add(Piece(plan.walls));
                break;

            case ArenaShape.Cross:
                Cross(plan, half, Mathf.Max(5f, size * 0.17f));
                break;

            case ArenaShape.Islands:
                Islands(plan, Mathf.Max(size, SmallestIslands));
                break;

            case ArenaShape.Project:
                plan.bounds = PrefabBounds(arena.prefab);
                break;

            default:
                plan.walls = Rectangle(Vector2.zero, half, half);
                plan.pieces.Add(Piece(plan.walls));
                break;
        }

        if (plan.pieces.Count > 0)
            plan.bounds = BoundsOf(plan.pieces);

        last = plan;
        return plan;
    }

    static FloorPiece Piece(Vector2[] corners)
    {
        FloorPiece piece = new FloorPiece { corners = corners, open = new bool[corners.Length] };
        for (int i = 0; i < corners.Length; i++)
        {
            piece.open[i] = true;
            piece.center += corners[i] / corners.Length;
        }

        return piece;
    }

    static Vector2[] Rectangle(Vector2 center, float halfX, float halfZ)
    {
        return new[]
        {
            center + new Vector2(-halfX, -halfZ), center + new Vector2(-halfX, halfZ),
            center + new Vector2(halfX, halfZ), center + new Vector2(halfX, -halfZ)
        };
    }

    // Un carré au milieu et quatre bras.
    static void Cross(Plan plan, float half, float arm)
    {
        FloorPiece middle = Piece(Rectangle(Vector2.zero, arm, arm));
        middle.open = new bool[4];
        plan.pieces.Add(middle);

        float length = (half - arm) * 0.5f;
        for (int i = 0; i < 4; i++)
        {
            Vector2 forward = Direction(i * 90f), right = new Vector2(forward.y, -forward.x);
            Vector2 c = forward * (arm + length);
            FloorPiece bar = Piece(new[]
            {
                c - right * arm - forward * length, c - right * arm + forward * length,
                c + right * arm + forward * length, c + right * arm - forward * length
            });
            bar.open[3] = false;            // côté collé au carré du milieu
            bar.center = Vector2.zero;
            plan.pieces.Add(bar);
        }

        plan.walls = new[]
        {
            new Vector2(-arm, arm), new Vector2(-arm, half), new Vector2(arm, half), new Vector2(arm, arm),
            new Vector2(half, arm), new Vector2(half, -arm), new Vector2(arm, -arm), new Vector2(arm, -half),
            new Vector2(-arm, -half), new Vector2(-arm, -arm), new Vector2(-half, -arm), new Vector2(-half, arm)
        };
    }

    // Sept hexagones en nid d'abeille : leurs côtés se font face, donc tous les trous sont réguliers.
    // Trois ponts partent du centre et trois relient les îles deux par deux : on peut aller partout à pied,
    // mais les raccourcis se font au dash.
    static void Islands(Plan plan, float size)
    {
        float half = size * 0.5f;
        float gap = Mathf.Clamp(size * 0.085f, MinGap, MaxGap);
        float small = (half - gap) / 3.15f;     // distance du centre d'une île à ses côtés
        float big = small * 1.15f;
        float distance = big + gap + small;
        const float toCorner = 1.1547005f;      // coin d'un hexagone par rapport à son côté

        plan.pieces.Add(Piece(MeshBuilder.Regular(6, big * toCorner, 30f)));

        Vector2[] centers = new Vector2[6];
        for (int i = 0; i < 6; i++)
        {
            centers[i] = Direction(i * 60f) * distance;
            Vector2[] corners = MeshBuilder.Regular(6, small * toCorner, 30f);
            for (int k = 0; k < corners.Length; k++)
                corners[k] += centers[i];
            plan.pieces.Add(Piece(corners));
        }

        float width = Mathf.Clamp(small * 0.5f, 3f, 7f) * 0.5f;
        for (int i = 0; i < 6; i += 2)
        {
            Bridge(plan, Vector2.zero, centers[i], big, small, width);
            Bridge(plan, centers[i], centers[(i + 5) % 6], small, small, width);
        }

        // Le mur touche le bord extérieur des îles : on peut passer de l'une à l'autre en wall dash.
        plan.walls = MeshBuilder.Regular(6, half * toCorner, 30f);
    }

    static void Bridge(Plan plan, Vector2 from, Vector2 to, float fromSide, float toSide, float halfWidth)
    {
        Vector2 forward = (to - from).normalized, right = new Vector2(forward.y, -forward.x) * halfWidth;
        Vector2 a = from + forward * fromSide, b = to - forward * toSide;
        FloorPiece bridge = Piece(new[] { a - right, b - right, b + right, a + right });
        bridge.open[1] = bridge.open[3] = false;
        bridge.bridge = true;
        plan.pieces.Add(bridge);
    }

    // 0° = +Z, dans le sens des aiguilles d'une montre vu de dessus.
    static Vector2 Direction(float degrees)
    {
        float a = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(a), Mathf.Cos(a));
    }

    // ---------- Calculs ----------

    static bool Inside(Vector2[] corners, Vector2 point)
    {
        for (int i = 0; i < corners.Length; i++)
        {
            Vector2 a = corners[i], side = corners[(i + 1) % corners.Length] - a, to = point - a;
            // L'intérieur est à droite quand on suit le contour.
            if (to.x * side.y - to.y * side.x < -0.001f * side.magnitude)
                return false;
        }

        return true;
    }

    static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 side = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(point - a, side) / Mathf.Max(side.sqrMagnitude, 1e-6f));
        return (a + side * t - point).magnitude;
    }

    static Bounds BoundsOf(List<FloorPiece> pieces)
    {
        Vector2 min = pieces[0].corners[0], max = min;
        foreach (FloorPiece piece in pieces)
        {
            foreach (Vector2 corner in piece.corners)
            {
                min = Vector2.Min(min, corner);
                max = Vector2.Max(max, corner);
            }
        }

        Vector2 center = (min + max) * 0.5f, size = max - min;
        return new Bounds(new Vector3(center.x, 0f, center.y), new Vector3(size.x, 0f, size.y));
    }

    // Étendue d'une arène faite dans Unity, mesurée sur son prefab (sans le poser dans la scène).
    static Bounds PrefabBounds(string prefabName)
    {
        GameObject prefab = GameAssets.Instance != null ? GameAssets.Instance.FindArena(prefabName) : null;
        Bounds bounds = new Bounds(Vector3.zero, new Vector3(60f, 10f, 60f));
        if (prefab == null)
            return bounds;

        // Le prefab est posé à l'origine : sa propre position ne compte pas.
        Matrix4x4 toRoot = prefab.transform.worldToLocalMatrix;
        bool found = false;
        foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.sharedMesh == null)
                continue;

            Bounds box = filter.sharedMesh.bounds;
            Matrix4x4 matrix = toRoot * filter.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) * 0.5f - 1));
                corner = matrix.MultiplyPoint3x4(corner);
                if (!found)
                    bounds = new Bounds(corner, Vector3.zero);
                else
                    bounds.Encapsulate(corner);
                found = true;
            }
        }

        return bounds;
    }
}
