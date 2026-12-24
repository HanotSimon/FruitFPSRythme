using System.Collections.Generic;
using UnityEngine;

/// <summary>Un défaut trouvé dans une map, et l'objet en cause (null = la map entière).</summary>
public class MapProblem
{
    public string message;
    public MapObject culprit;
}

/// <summary>
/// Vérifie qu'une map est jouable : départ dégagé, fruits qui ont la place d'arriver, plateformes atteignables,
/// rien d'encastré. Ne sait rien de la façon dont la map a été faite : c'est le filet de sécurité du générateur.
/// </summary>
public static class MapChecker
{
    public const float StartRadius = 6f;
    public const float SpawnRadius = 3f;
    public const float SpawnDistance = 12f;
    /// <summary>Un fruit de 7 m qui tombe de 9 m de haut.</summary>
    public const float SpawnSky = 16f;
    public const int MinSpawns = 4;
    public const int MinObjects = 40, MaxObjects = 160;
    public const float MaxCovered = 0.6f;

    // Ce qui se touche ne se traverse pas.
    const float Contact = -0.06f;

    class Piece
    {
        public MapObject o;
        public readonly List<PlanBox> boxes = new List<PlanBox>();
    }

    /// <summary>Une surface où l'on peut se tenir. La première est le sol de l'arène.</summary>
    class Surface
    {
        public MapObject o;
        public PlanBox box;
        public float top;
        public bool reached;
    }

    public static List<MapProblem> Check(MapData map)
    {
        List<MapProblem> problems = new List<MapProblem>();
        List<Piece> pieces = new List<Piece>();
        foreach (MapObject o in map.objects)
        {
            Piece piece = new Piece { o = o };
            if (!PieceShapes.Knows(o.type))
                Add("objet inconnu : " + o.type, o);
            PieceShapes.AddBoxes(o, piece.boxes);
            pieces.Add(piece);
        }

        if (map.objects.Count < MinObjects || map.objects.Count > MaxObjects)
            Add("nombre d'objets : " + map.objects.Count, null);

        CheckPlaces(map, pieces, problems);
        CheckCollisions(map, pieces, problems);
        CheckPlatforms(map, pieces, problems);
        CheckGround(map, pieces, problems);
        return problems;

        void Add(string message, MapObject o)
        {
            problems.Add(new MapProblem { message = message, culprit = o });
        }
    }

    // ---------- Départ et apparitions ----------

    static void CheckPlaces(MapData map, List<Piece> pieces, List<MapProblem> problems)
    {
        List<MapObject> starts = map.objects.FindAll(o => o.type == ObjectCatalog.PlayerStart);
        if (starts.Count != 1)
        {
            problems.Add(new MapProblem { message = starts.Count + " départs du joueur" });
            return;
        }

        MapObject start = starts[0];
        Vector2 feet = Flat(start.position);
        if (start.position.y != 0f || !ArenaShapes.Contains(map.arena, start.position, 1f))
            problems.Add(new MapProblem { message = "départ hors du sol", culprit = start });

        Vector2 look = new PlanBox { yaw = start.rotation.y }.Forward;
        if (feet.magnitude > 3f && Vector2.Dot(look, -feet.normalized) < 0.7f)
            problems.Add(new MapProblem { message = "départ qui tourne le dos au centre", culprit = start });

        foreach (Piece piece in pieces)
        {
            foreach (PlanBox box in piece.boxes)
            {
                if (box.solid && box.bottom < 4f && box.DistanceTo(feet) < StartRadius)
                    problems.Add(new MapProblem { message = "trop près du départ : " + piece.o.type, culprit = piece.o });
            }
        }

        int good = 0;
        foreach (MapObject spawn in map.objects)
        {
            if (spawn.type != ObjectCatalog.FruitSpawn)
                continue;

            if (!ArenaShapes.Contains(map.arena, spawn.position, 2f))
                problems.Add(new MapProblem { message = "apparition hors du sol", culprit = spawn });
            else if ((Flat(spawn.position) - feet).magnitude < SpawnDistance)
                problems.Add(new MapProblem { message = "apparition trop près du départ", culprit = spawn });
            else if (!HasRoom(spawn, pieces))
                problems.Add(new MapProblem { message = "apparition gênée", culprit = spawn });
            else
                good++;
        }

        if (good < MinSpawns)
            problems.Add(new MapProblem { message = "seulement " + good + " points d'apparition" });
    }

    static bool HasRoom(MapObject spawn, List<Piece> pieces)
    {
        Vector2 center = Flat(spawn.position);
        foreach (Piece piece in pieces)
        {
            foreach (PlanBox box in piece.boxes)
            {
                if (box.solid && box.top > spawn.position.y + 0.4f && box.bottom < spawn.position.y + SpawnSky && box.DistanceTo(center) < SpawnRadius)
                    return false;
            }
        }

        return true;
    }

    // ---------- Objets encastrés, zones gênées ----------

    static void CheckCollisions(MapData map, List<Piece> pieces, List<MapProblem> problems)
    {
        for (int i = 0; i < pieces.Count; i++)
        {
            Piece a = pieces[i];
            if (a.o.position.y < -0.01f || !ArenaShapes.Contains(map.arena, a.o.position))
                problems.Add(new MapProblem { message = "hors du sol : " + a.o.type, culprit = a.o });

            foreach (PlanBox box in a.boxes)
            {
                if (box.solid && !IsInside(map.arena, box, 0.1f))
                {
                    problems.Add(new MapProblem { message = "dépasse du sol : " + a.o.type, culprit = a.o });
                    break;
                }
            }

            bool hasZone = PieceShapes.FreeZone(a.o, map.rules.gravity, out PlanBox zone);
            if (a.o.type == ObjectCatalog.SpeedFloor && !HasRunway(map, zone, pieces))
                problems.Add(new MapProblem { message = "sol accélérateur vers un mur ou le vide", culprit = a.o });

            for (int j = 0; j < pieces.Count; j++)
            {
                Piece b = pieces[j];
                if (i == j)
                    continue;
                if (hasZone && IsHampered(a.o, zone, b.o, b.boxes))
                    problems.Add(new MapProblem { message = "gêné par " + b.o.type + " : " + a.o.type, culprit = b.o });
                if (j > i && Crosses(a, b))
                    problems.Add(new MapProblem { message = a.o.type + " traverse " + b.o.type, culprit = b.o });
            }
        }
    }

    static bool Crosses(Piece a, Piece b)
    {
        foreach (PlanBox p in a.boxes)
        {
            foreach (PlanBox q in b.boxes)
            {
                if (p.solid && q.solid && p.Overlaps(q, Contact))
                    return true;
            }
        }

        return false;
    }

    /// <summary>Vrai si « other » bouche la zone libre d'un objet. Une rampe prise de face n'est pas un obstacle.</summary>
    public static bool IsHampered(MapObject o, PlanBox zone, MapObject other, List<PlanBox> boxes)
    {
        foreach (PlanBox box in boxes)
        {
            if (!box.solid || !zone.Overlaps(box, Contact))
                continue;
            bool ramp = PieceShapes.IsSlope(other.type) && Vector2.Dot(zone.Forward, box.Forward) > 0.9f;
            if (!(ramp && o.type == ObjectCatalog.SpeedFloor))
                return true;
        }

        return false;
    }

    // Devant un sol accélérateur : du sol sur 8 mètres, ou un tremplin et de quoi atterrir derrière.
    static bool HasRunway(MapData map, PlanBox zone, List<Piece> pieces)
    {
        bool jump = false;
        foreach (Piece piece in pieces)
        {
            if (piece.boxes.Count > 0 && PieceShapes.IsSlope(piece.o.type) && zone.Overlaps(piece.boxes[0]) && Vector2.Dot(zone.Forward, piece.boxes[0].Forward) > 0.9f)
                jump = true;
        }

        int solid = 0;
        for (int i = 1; i <= 8; i++)
        {
            Vector2 p = zone.Point(0f, -zone.halfZ + i);
            if (ArenaShapes.Contains(map.arena, p.x, p.y, 0.4f))
                solid++;
        }

        if (!jump || solid == 8)
            return solid == 8;

        for (int i = 9; i <= 22; i++)
        {
            Vector2 p = zone.Point(0f, -zone.halfZ + i);
            if (ArenaShapes.Contains(map.arena, p.x, p.y, 2f))
                return true;
        }

        return false;
    }

    // ---------- Plateformes atteignables ----------

    static void CheckPlatforms(MapData map, List<Piece> pieces, List<MapProblem> problems)
    {
        List<Surface> surfaces = new List<Surface> { new Surface { reached = true } };
        foreach (Piece piece in pieces)
        {
            if (!PieceShapes.IsPlatform(piece.o.type))
                continue;
            PlanBox box = piece.boxes[0];
            surfaces.Add(new Surface { o = piece.o, box = box, top = box.top });
        }

        // On part du sol et on avance de proche en proche.
        bool progress = true;
        while (progress)
        {
            progress = false;
            foreach (Surface to in surfaces)
            {
                if (!to.reached && surfaces.Exists(from => from.reached && CanJump(map, from, to)))
                    to.reached = progress = true;
            }

            foreach (Piece piece in pieces)
            {
                bool slope = PieceShapes.IsSlope(piece.o.type), pad = PieceShapes.IsPad(piece.o.type);
                if ((slope || pad) && surfaces.Exists(s => s.reached && Carries(s, piece.o, slope)))
                {
                    foreach (Surface to in surfaces)
                    {
                        if (!to.reached && (slope ? Climbs(piece.o, to) : Throws(map, piece.o, to)))
                            to.reached = progress = true;
                    }
                }
            }
        }

        foreach (Surface s in surfaces)
        {
            if (!s.reached)
                problems.Add(new MapProblem { message = "plateforme hors d'atteinte à " + s.top.ToString("0.#") + " m", culprit = s.o });
        }
    }

    static bool CanJump(MapData map, Surface from, Surface to)
    {
        float up = to.top - from.top, distance = from.o == null || to.o == null ? 0f : from.box.DistanceTo(to.box);
        if (up <= 0.3f && distance < 0.5f)
            return true;

        float height = map.rules.jumpHeight - 0.2f;
        return up <= height && distance <= Flight(map, map.rules.jumpHeight, up) * 0.6f;
    }

    // Distance parcourue en l'air avant de redescendre à la hauteur voulue.
    static float Flight(MapData map, float height, float target)
    {
        float g = Mathf.Max(1f, map.rules.gravity);
        float up = Mathf.Sqrt(2f * height / g), down = Mathf.Sqrt(2f * Mathf.Max(0f, height - Mathf.Max(target, -10f)) / g);
        return (up + down) * map.rules.playerSpeed;
    }

    static bool Carries(Surface s, MapObject o, bool slope)
    {
        if (Mathf.Abs(o.position.y - s.top) > 0.3f)
            return false;
        if (s.o == null)
            return true;
        Vector2 foot = slope ? new PlanBox { x = o.position.x, z = o.position.z, yaw = o.rotation.y }.Point(0f, -o.scale.z * 0.5f) : Flat(o.position);
        return s.box.DistanceTo(foot) < 1f;
    }

    static bool Climbs(MapObject o, Surface to)
    {
        // Un personnage ne monte pas plus de 45°. Le haut d'un tremplin est plus raide que sa pente moyenne.
        if (o.scale.y / o.scale.z > (o.type == PieceShapes.Kicker ? 0.42f : 0.8f))
            return false;
        Vector2 head = new PlanBox { x = o.position.x, z = o.position.z, yaw = o.rotation.y }.Point(0f, o.scale.z * 0.5f);
        return Mathf.Abs(o.position.y + o.scale.y - to.top) < 0.35f && to.box.DistanceTo(head) < 0.6f;
    }

    static bool Throws(MapData map, MapObject pad, Surface to)
    {
        float height = PieceShapes.PadHeight(pad, map.rules.gravity), up = to.top - pad.position.y - PieceShapes.PadTop(pad);
        float distance = to.box.DistanceTo(Flat(pad.position));
        // Il faut arriver au-dessus du bord : sous la plateforme, on se cogne.
        return up <= height - 1f && distance > 1.4f && distance <= Flight(map, height, up) * 0.6f;
    }

    // ---------- Circulation au sol ----------

    static void CheckGround(MapData map, List<Piece> pieces, List<MapProblem> problems)
    {
        List<(PlanBox box, MapObject o)> obstacles = new List<(PlanBox, MapObject)>();
        foreach (Piece piece in pieces)
        {
            foreach (PlanBox box in piece.boxes)
            {
                if (box.Blocks)
                    obstacles.Add((box, piece.o));
            }
        }

        // Entre deux gros obstacles : on passe à l'aise, ou pas du tout.
        for (int i = 0; i < obstacles.Count; i++)
        {
            for (int j = i + 1; j < obstacles.Count; j++)
            {
                PlanBox a = obstacles[i].box, b = obstacles[j].box;
                if (!a.IsBig || !b.IsBig || obstacles[i].o == obstacles[j].o)
                    continue;
                float distance = a.DistanceTo(b);
                if (distance > MapPlan.Closed && distance < MapPlan.Corridor - 0.05f)
                    problems.Add(new MapProblem { message = $"couloir de {distance:0.0} m entre {obstacles[i].o.type} et {obstacles[j].o.type}", culprit = obstacles[j].o });
            }
        }

        MapObject start = map.objects.Find(o => o.type == ObjectCatalog.PlayerStart);
        if (start == null)
            return;

        // Un quadrillage d'un mètre : ce qui est encombré, et ce qu'on atteint à pied depuis le départ.
        Bounds bounds = ArenaShapes.Bounds(map.arena);
        int width = Mathf.CeilToInt(bounds.size.x), depth = Mathf.CeilToInt(bounds.size.z);
        bool[,] open = new bool[width, depth], seen = new bool[width, depth];
        int ground = 0, covered = 0;
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                Vector2 p = new Vector2(bounds.min.x + x + 0.5f, bounds.min.z + z + 0.5f);
                // Sans marge : les bords d'un pont se confondent avec ceux des îles qu'il relie.
                if (!ArenaShapes.Contains(map.arena, p.x, p.y))
                    continue;

                ground++;
                float nearest = float.MaxValue, big = float.MaxValue;
                foreach ((PlanBox box, MapObject o) in obstacles)
                {
                    float distance = box.DistanceTo(p);
                    nearest = Mathf.Min(nearest, distance);
                    if (box.IsBig)
                        big = Mathf.Min(big, distance);
                }

                if (nearest <= 0f)
                    covered++;
                open[x, z] = nearest > 0.6f && big > 1.1f;
            }
        }

        if (ground == 0 || covered > ground * MaxCovered)
            problems.Add(new MapProblem { message = "sol encombré à " + (ground == 0 ? 100 : covered * 100 / ground) + " %" });

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        Visit(Cell(start.position));
        while (queue.Count > 0)
        {
            Vector2Int c = queue.Dequeue();
            Visit(c + Vector2Int.up);
            Visit(c + Vector2Int.down);
            Visit(c + Vector2Int.left);
            Visit(c + Vector2Int.right);
        }

        foreach (MapObject spawn in map.objects)
        {
            if (spawn.type != ObjectCatalog.FruitSpawn || spawn.position.y > 0.1f)
                continue;
            Vector2Int c = Cell(spawn.position);
            if (!Holds(c) || !seen[c.x, c.y])
                problems.Add(new MapProblem { message = "apparition coupée du départ", culprit = spawn });
        }

        Vector2Int Cell(Vector3 p)
        {
            return new Vector2Int(Mathf.FloorToInt(p.x - bounds.min.x), Mathf.FloorToInt(p.z - bounds.min.z));
        }

        bool Holds(Vector2Int c)
        {
            return c.x >= 0 && c.y >= 0 && c.x < width && c.y < depth;
        }

        void Visit(Vector2Int c)
        {
            if (!Holds(c) || seen[c.x, c.y] || !open[c.x, c.y])
                return;
            seen[c.x, c.y] = true;
            queue.Enqueue(c);
        }
    }

    // ---------- Aides ----------

    /// <summary>Vrai si toute la boîte est au-dessus du sol, à « margin » mètres du bord.</summary>
    public static bool IsInside(ArenaSettings arena, PlanBox box, float margin)
    {
        for (int i = 0; i < 4; i++)
        {
            Vector2 corner = box.Corner(i), middle = (corner + box.Corner((i + 1) % 4)) * 0.5f;
            if (!ArenaShapes.Contains(arena, corner.x, corner.y, margin) || !ArenaShapes.Contains(arena, middle.x, middle.y, margin))
                return false;
        }

        return ArenaShapes.Contains(arena, box.x, box.z, margin);
    }

    static Vector2 Flat(Vector3 v)
    {
        return new Vector2(v.x, v.z);
    }
}
