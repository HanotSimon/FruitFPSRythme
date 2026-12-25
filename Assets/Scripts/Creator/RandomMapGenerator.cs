using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bouton « Surprends-moi » : invente une map jouable. La même graine donne toujours la même map.
///
/// Recette : un thème, une arène, puis dans l'ordre le départ, la scène, le circuit de sols accélérateurs, le centre,
/// les structures (en symétrie), les apparitions et le décor. Rien n'est posé sans avoir la place, et
/// <see cref="MapChecker"/> relit tout à la fin : ce qui gêne est retiré.
/// </summary>
public static class RandomMapGenerator
{
    const int WantedObjects = 85;

    /// <param name="name">Vide : un nom est inventé, d'après le thème.</param>
    /// <param name="wanted">La difficulté choisie par le joueur. Sans elle, elle est tirée au sort.</param>
    public static MapData Generate(int seed, string name, string music, Difficulty? wanted = null)
    {
        return new Composer(seed, name, music, wanted).Compose();
    }

    /// <summary>Le nom que la map de cette graine inspire, par exemple « Temple du riff : Gravité lunaire ».</summary>
    public static string NameFor(int seed)
    {
        return new Composer(seed, "", "").Title;
    }

    class Composer
    {
        readonly Dice dice;
        readonly MapData map;
        readonly MapTheme theme;
        readonly MapPlan plan;
        readonly Color accent, second;
        readonly float half;        // demi-largeur de l'arène
        readonly bool hasStage;
        Vector2 start;
        int structures, floors;

        public string Title { get; }

        ArenaShape Shape => map.arena.shape;

        public Composer(int seed, string name, string music, Difficulty? wanted = null)
        {
            // Deux graines voisines doivent donner des maps très différentes.
            dice = new Dice(unchecked(seed * 486187739 + 1013904223));
            theme = dice.Pick(MapThemes.All);
            map = new MapData { id = MapRules.NewId(), music = music };

            map.ambience = AmbiencePresets.Create(dice.Pick(theme.ambiences));
            Color[] colors = dice.Pick(theme.colors);
            accent = colors[0];
            second = colors[1];

            map.arena.shape = dice.Pick(theme.shapes);
            map.arena.size = Mathf.Round(Size());
            map.arena.wallHeight = dice.Chance(theme.open) ? 0f : Mathf.Round(dice.Range(8f, 14f));
            half = map.arena.size * 0.5f;
            hasStage = dice.Chance(theme.stage);

            float level = dice.Range(0f, 1f);
            MapRules.ApplyDifficulty(map, wanted ?? (level < 0.2f ? Difficulty.Easy : level < 0.75f ? Difficulty.Normal : Difficulty.Hard));
            map.fruits.explosiveShare = Mathf.Round(dice.Range(0.1f, 0.35f) * 20f) * 0.05f;
            map.fruits.maxAlive += half > 45f ? 2 : 0;
            if (dice.Chance(0.35f))
                map.fruits.types = dice.Shuffle(MapThemes.Fruits).GetRange(0, dice.Int(3, 5));

            MapChallenge challenge = dice.Chance(0.3f) ? dice.Pick(MapThemes.Challenges) : null;
            challenge?.apply(map, dice);

            Title = challenge != null ? theme.name + " : " + challenge.name : theme.name;
            map.name = string.IsNullOrWhiteSpace(name) ? Title : name;
            plan = new MapPlan(map);
        }

        float Size()
        {
            switch (map.arena.shape)
            {
                case ArenaShape.Corridor: return dice.Range(76f, 92f);
                case ArenaShape.Cross: return dice.Range(95f, 120f);
                case ArenaShape.Islands: return dice.Range(105f, 130f);
                case ArenaShape.Square: return dice.Range(66f, 92f);
                default: return dice.Range(74f, 100f);
            }
        }

        public MapData Compose()
        {
            PlaceStart();
            ReserveBridges();
            if (hasStage)
                PlaceStage();

            switch (Shape)
            {
                case ArenaShape.Corridor: Corridor(); break;
                case ArenaShape.Cross: Cross(); break;
                case ArenaShape.Islands: Islands(); break;
                default: Plaza(); break;
            }

            Complete();
            PlaceSpawns();
            Edges();
            Scatter();
            Finish();
            return map;
        }

        // ---------- Départ et scène ----------

        void PlaceStart()
        {
            // Dos au bord, face à la scène.
            Bounds bounds = ArenaShapes.Bounds(map.arena);
            float back = Shape == ArenaShape.Islands ? -Isle(3).y : -bounds.min.z - (Shape == ArenaShape.Corridor || Shape == ArenaShape.Cross ? 10f : 14f);
            start = new Vector2(0f, -back);
            plan.Place(ObjectCatalog.PlayerStart, start.x, 0f, start.y, 0f, Vector3.one);
            plan.Reserve(PlanBox.At(start.x, start.y, 13f, 13f, 0.05f, 12f));
        }

        void ReserveBridges()
        {
            foreach (FloorPiece piece in ArenaShapes.Pieces(map.arena))
            {
                if (!piece.bridge)
                    continue;
                Vector2 a = (piece.corners[0] + piece.corners[3]) * 0.5f, b = (piece.corners[1] + piece.corners[2]) * 0.5f, along = b - a, middle = (a + b) * 0.5f;
                plan.Reserve(PlanBox.At(middle.x, middle.y, 5f, along.magnitude + 5f, 0.3f, 12f, Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg));
            }
        }

        void PlaceStage()
        {
            // La plus grande qui tient, collée au fond.
            foreach (float width in new[] { 28f, 24f, 18f, 14.5f })
            {
                int seed = dice.Seed();
                Stamp stage = MapStructures.Stage(Kit(seed), width, out float back);
                float edge = ArenaShapes.Bounds(map.arena).max.z - back;
                for (float inset = 0.4f; inset < 7f; inset += 0.4f)
                {
                    if (plan.Place(stage, 0f, edge - inset) > 0)
                        return;
                }
            }
        }

        MapKit Kit(int seed, float room = 30f)
        {
            return new MapKit(seed, map, accent, second, room);
        }

        // ---------- Structures ----------

        /// <summary>Un endroit prévu pour une structure, et la direction de son avant.</summary>
        struct Slot
        {
            public Vector2 at;
            public float yaw;
        }

        // Tourné vers le centre : l'avant d'une structure est vers -Z, son yaw part donc du centre vers elle.
        static Slot Facing(float x, float z)
        {
            return new Slot { at = new Vector2(x, z), yaw = Mathf.Round(Mathf.Atan2(x, z) * Mathf.Rad2Deg / 15f) * 15f };
        }

        static Slot Straight(float x, float z, float yaw)
        {
            return new Slot { at = new Vector2(x, z), yaw = yaw };
        }

        /// <summary>
        /// Pose une même structure à droite et à gauche, en miroir. Essaie toutes celles de la liste, un peu décalées
        /// ou tournées, jusqu'à en trouver une qui tient.
        /// </summary>
        bool PlacePair(string[] names, Slot right, float room)
        {
            Slot left = new Slot { at = new Vector2(-right.at.x, right.at.y), yaw = -right.yaw };
            List<Stamp> stamps = Stamps(names, room);
            // D'abord bien orientée, quitte à changer de structure ; tournée seulement si rien d'autre ne tient.
            foreach (float turn in new[] { 0f, 90f, -90f })
            {
                foreach (Stamp stamp in stamps)
                {
                    foreach (Vector2 shift in Shifts)
                    {
                        int first = plan.Place(stamp, right.at.x + shift.x, right.at.y + shift.y, right.yaw + turn);
                        if (first == 0)
                            continue;
                        if (plan.Place(stamp, left.at.x - shift.x, left.at.y + shift.y, left.yaw - turn, true) > 0)
                        {
                            structures += IsHigh(stamp) ? 2 : 0;
                            return true;
                        }


                        plan.Remove(first);
                    }
                }
            }

            return false;
        }

        bool PlaceOne(string[] names, Slot slot, float room)
        {
            List<Stamp> stamps = Stamps(names, room);
            foreach (float turn in new[] { 0f, 90f, -90f })
            {
                foreach (Stamp stamp in stamps)
                {
                    foreach (Vector2 shift in Shifts)
                    {
                        if (plan.Place(stamp, slot.at.x + shift.x, slot.at.y + shift.y, slot.yaw + turn) > 0)
                        {
                            structures += IsHigh(stamp) ? 1 : 0;
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        List<Stamp> Stamps(string[] names, float room)
        {
            List<Stamp> stamps = new List<Stamp>();
            foreach (string name in dice.Shuffle(new HashSet<string>(names)))
                stamps.Add(MapStructures.Build(name, Kit(dice.Seed(), room)));
            return stamps;
        }

        // Une vraie structure, sur laquelle on grimpe ou contre laquelle on dashe : un bosquet ne suffit pas.
        static bool IsHigh(Stamp stamp)
        {
            return stamp.objects.Exists(o => PieceShapes.IsPlatform(o.type) || o.type == ObjectCatalog.Wall || o.type == "mur_perce");
        }

        // Une arène trop vide reçoit des structures en plus, là où il reste de la place.
        void Complete()
        {
            Bounds bounds = ArenaShapes.Bounds(map.arena);
            for (int attempt = 0; attempt < 12 && structures < 6; attempt++)
            {
                string[] names = attempt % 2 == 0 ? theme.big : theme.small;
                float z = dice.Range(bounds.min.z + 8f, bounds.max.z - 8f);
                if (Shape == ArenaShape.Corridor)
                    PlaceOne(names, Straight(0f, z, 0f), 16f);
                else
                    PlacePair(names, Facing(dice.Range(9f, bounds.max.x - 6f), z), 16f);
            }

            // Peu de voies rapides : un tour de piste le long du bord.
            if (floors < 6 && (Shape == ArenaShape.Square || Shape == ArenaShape.Circle || Shape == ArenaShape.Hexagon))
                Ring(0f, half * (Shape == ArenaShape.Hexagon ? 0.76f : 0.86f), half * (Shape == ArenaShape.Hexagon ? 0.76f : 0.86f), 10, 8f);

            for (int attempt = 0; attempt < 30 && floors < 4; attempt++)
            {
                float x = dice.Range(5f, bounds.max.x - 4f), z = dice.Range(bounds.min.z + 10f, bounds.max.z - 10f);
                Floor(x, z, 0f, 8f);
                Floor(-x, z, 180f, 8f);
            }
        }

        static readonly Vector2[] Shifts =
        {
            Vector2.zero, new Vector2(2.5f, 0f), new Vector2(-2.5f, 0f), new Vector2(0f, 2.5f), new Vector2(0f, -2.5f),
            new Vector2(5f, 0f), new Vector2(-5f, 0f), new Vector2(0f, 5f), new Vector2(0f, -5f)
        };

        // ---------- Sols accélérateurs ----------

        float Speed()
        {
            return map.rules.playerSpeed > 13f ? 38f : 28f;
        }

        void Floor(float x, float z, float yaw, float length)
        {
            MapKit kit = Kit(0);
            kit.SpeedFloor(0f, 0f, 0f, length, Speed());
            if (plan.Place(kit.stamp, x, z, yaw) > 0)
                floors++;
        }

        /// <summary>Une boucle qui fait le tour du centre. Les morceaux qui passeraient dans un obstacle sont sautés.</summary>
        void Ring(float centerZ, float radiusX, float radiusZ, int sides, float length)
        {
            float direction = dice.Chance(0.5f) ? 1f : -1f, offset = dice.Chance(0.5f) ? 0f : 180f / sides;
            for (int i = 0; i < sides; i++)
            {
                float a = offset + i * 360f / sides, r = a * Mathf.Deg2Rad;
                Vector2 at = new Vector2(Mathf.Sin(r) * radiusX, Mathf.Cos(r) * radiusZ);
                // La tangente de l'ellipse, un peu rentrée pour pousser vers la dalle suivante.
                Vector2 along = new Vector2(Mathf.Cos(r) * radiusX, -Mathf.Sin(r) * radiusZ) * direction;
                along = along.normalized - at.normalized * 0.12f;
                Floor(at.x, centerZ + at.y, Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg, length);
            }
        }

        /// <summary>Deux voies en sens inverse, de part et d'autre du milieu.</summary>
        void Lanes(float x, float from, float to, float every, float length)
        {
            int count = Mathf.Max(1, Mathf.FloorToInt((to - from) / every) + 1);
            float first = (from + to - (count - 1) * every) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                Floor(x, first + i * every, 0f, length);
                Floor(-x, first + i * every, 180f, length);
            }
        }

        void Arches(float x, float z, float yaw)
        {
            Stamp stamp = new Stamp();
            stamp.Add("arche", 0f, 0f, 0f, 0f, 1f, second);
            plan.Place(stamp, x, z, yaw);
        }

        // ---------- Les plans d'arène ----------

        // Carré, rond, hexagone : un centre, un circuit, des structures autour.
        void Plaza()
        {
            // La scène mange le fond : le terrain est ce qui reste devant.
            float top = hasStage ? half - 13f : half, middle = (top - half) * 0.5f, deep = (top + half) * 0.5f;
            float corner = Shape == ArenaShape.Square ? 1.12f : 0.95f;

            switch (dice.Int(0, 2))
            {
                case 0:     // Circuit extérieur : on tourne autour des structures.
                {
                    Ring(middle, half - 6f, deep - 5.5f, half > 40f ? 10 : 8, 10f);
                    float x = (half - 9f) * 0.6f * corner, z = (deep - 9f) * 0.55f * corner;
                    PlaceOne(theme.center, Straight(0f, middle + 2f, 0f), 27f);
                    PlacePair(theme.big, Facing(x, middle + z), 24f);
                    PlacePair(theme.big, Facing(x, middle - z), 24f);
                    PlacePair(theme.small, Straight(half * 0.62f, middle, 90f), 14f);
                    PlacePair(theme.small, Straight(half * 0.25f, middle + deep * 0.5f, 0f), 12f);
                    break;
                }

                case 1:     // Circuit intérieur : le centre est une île, les structures sont autour.
                {
                    float r = Mathf.Max(16f, half * 0.42f);
                    Ring(middle, r, Mathf.Min(r, deep * 0.6f), 6, 8f);
                    PlaceOne(theme.center, Straight(0f, middle, 0f), 20f);
                    PlacePair(theme.big, Facing(half * 0.55f * corner, middle + deep * 0.55f * corner), 26f);
                    PlacePair(theme.big, Straight(half * 0.72f, middle, 90f), 24f);
                    PlacePair(theme.big, Facing(half * 0.55f * corner, middle - deep * 0.5f * corner), 24f);
                    PlacePair(theme.small, Straight(half * 0.3f, middle + deep * 0.75f, 0f), 12f);
                    break;
                }

                default:    // Deux grandes voies qui traversent, une rangée de structures de chaque côté.
                {
                    // Une arène qui se resserre n'a pas la place derrière les voies : les structures passent d'abord.
                    if (Shape != ArenaShape.Square)
                    {
                        PlacePair(theme.big, Facing(half * 0.52f, middle + deep * 0.42f), 24f);
                        PlacePair(theme.big, Facing(half * 0.5f, middle - deep * 0.42f), 24f);
                    }

                    float x = half * 0.36f, reach = deep * 0.62f;
                    Lanes(x, middle - reach, middle + reach, 15f, 9f);
                    if (dice.Chance(0.7f))
                    {
                        Arches(x, middle, 0f);
                        Arches(-x, middle, 0f);
                    }

                    PlaceOne(theme.center, Straight(0f, middle + 3f, 0f), 14f);
                    if (Shape == ArenaShape.Square)
                    {
                        PlacePair(theme.big, Straight(half * 0.7f, middle + deep * 0.42f, 90f), 24f);
                        PlacePair(theme.big, Straight(half * 0.7f, middle - deep * 0.4f, 90f), 24f);
                    }

                    PlacePair(theme.small, Straight(half * 0.72f, middle, 90f), 12f);
                    PlacePair(theme.small, Straight(half * 0.72f, middle + deep * 0.7f, 90f), 12f);
                    break;
                }
            }
        }

        // Long et étroit : deux voies le long des murs, un parcours d'obstacles au milieu.
        void Corridor()
        {
            Bounds bounds = ArenaShapes.Bounds(map.arena);
            float halfX = bounds.extents.x, halfZ = bounds.extents.z;
            float to = halfZ - (hasStage ? 26f : 14f), from = -halfZ + 24f;
            Lanes(halfX - 3.2f, from, to, dice.Pick(new[] { 20f, 24f }), 11f);

            // Chaque sorte ne sert qu'une fois tant qu'il en reste : le couloir raconte quelque chose jusqu'au bout.
            List<string> narrow = dice.Shuffle(new[] { "ruelle", "bosse", "tour", "perchoir", "porte", "dalles", "marches", "autel", "piliers" });
            int next = 0;
            for (float z = from + 2f; z < to; z += dice.Range(18f, 22f))
            {
                Slot slot = Straight(0f, z, 0f);
                for (int i = 0; i < narrow.Count; i++, next++)
                {
                    if (PlaceOne(new[] { narrow[next % narrow.Count] }, slot, 16f))
                    {
                        next++;
                        break;
                    }
                }

                if (dice.Chance(0.5f))
                    PlaceOne(theme.small, Straight(0f, z + 11f, 0f), 12f);
            }
        }

        void Cross()
        {
            float arm = Mathf.Max(5f, map.arena.size * 0.17f), middle = (half + arm) * 0.5f;
            // Dans chaque bras, une voie pour partir et une pour revenir.
            float lane = arm - 3.4f, length = Mathf.Min(11f, half - arm - 12f);
            for (int i = 0; i < 4; i++)
            {
                if (i == 0 && hasStage)
                    continue;
                PlanBox frame = new PlanBox { yaw = i * 90f };
                Vector2 go = frame.Point(lane, middle - 4f), back = frame.Point(-lane, middle);
                Floor(go.x, go.y, i * 90f, length);
                Floor(back.x, back.y, i * 90f + 180f, length);
            }

            PlaceOne(theme.center, Straight(0f, 0f, 0f), 27f);
            PlacePair(theme.big, Straight(half - 11f, 0f, 90f), arm * 1.4f);
            PlacePair(theme.small, Straight(arm + 6f, 0f, 90f), 10f);
            PlaceOne(theme.small, Straight(0f, arm + 5f, 0f), 12f);
            PlacePair(theme.small, Facing(arm - 4f, arm - 4f), 10f);
            PlacePair(theme.small, Facing(arm - 4f, 4f - arm), 10f);
            if (!hasStage)
                PlaceOne(theme.big, Straight(0f, half - 11f, 0f), arm * 1.4f);
            if (dice.Chance(0.6f))
            {
                Arches(arm + 1f, 0f, 90f);
                Arches(-arm - 1f, 0f, 90f);
            }
        }

        /// <summary>Centre d'une des six îles du tour. 0 = au fond, puis dans le sens des aiguilles d'une montre.</summary>
        Vector2 Isle(int i)
        {
            FloorPiece piece = ArenaShapes.Pieces(map.arena)[1 + i];
            return piece.center;
        }

        void Islands()
        {
            // Là où il n'y a pas de pont, une piste d'élan et un tremplin pour sauter d'une île à l'autre.
            Launcher(Isle(1), Isle(0));
            Launcher(Isle(2), Isle(3));
            Launcher(Isle(5), Isle(4));
            Launcher(Vector2.zero, Isle(1));
            Launcher(Vector2.zero, Isle(5));

            PlaceOne(theme.center, Straight(0f, 0f, 0f), 18f);
            PlacePair(theme.big, Facing(Isle(1).x, Isle(1).y), 16f);
            PlacePair(theme.big, Facing(Isle(2).x, Isle(2).y), 16f);
            if (!hasStage)
                PlaceOne(theme.big, Facing(Isle(0).x, Isle(0).y), 16f);

            for (int i = 0; i < 6; i++)
            {
                if (i != 3 && (i != 0 || !hasStage))
                    PlaceOne(theme.small, Facing(Isle(i).x * 1.12f, Isle(i).y * 1.12f), 12f);
            }
        }

        void Launcher(Vector2 from, Vector2 to)
        {
            Vector2 along = (to - from).normalized;
            float yaw = Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg;

            // Le bord de l'île dans cette direction.
            float edge = 0f;
            while (edge < 40f && ArenaShapes.Contains(map.arena, from.x + along.x * edge, from.y + along.y * edge, 0.5f))
                edge += 0.25f;

            foreach (float side in new[] { 0f, 4f, -4f, 7f, -7f })
            {
                MapKit kit = Kit(0);
                const float ramp = 4.5f, floor = 6f;
                kit.SpeedFloor(0f, -ramp - 0.3f - floor * 0.5f, 0f, floor, Speed(), 4f);
                kit.Slope(0f, -ramp, 0f, 5f, 1.4f, ramp, 0f, PieceShapes.Kicker, second);
                Vector2 at = from + along * (edge - 0.8f) + new Vector2(along.y, -along.x) * side;
                if (plan.Place(kit.stamp, at.x, at.y, yaw) > 0)
                {
                    floors++;
                    return;
                }
            }
        }

        // ---------- Fruits ----------

        void PlaceSpawns()
        {
            int wanted = Mathf.Clamp(Mathf.RoundToInt(half / 7f) + 1, 5, 9);
            List<Vector2> chosen = new List<Vector2>();
            List<Vector2> places = SpawnPlaces();

            // Toujours le plus loin possible des autres : les fruits arrivent de partout.
            while (chosen.Count < wanted && places.Count > 0)
            {
                Vector2 best = places[0];
                float bestScore = float.MinValue;
                foreach (Vector2 p in places)
                {
                    float score = Mathf.Min((p - start).magnitude * 0.8f, 26f);
                    foreach (Vector2 other in chosen)
                        score = Mathf.Min(score, (p - other).magnitude);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = p;
                    }
                }

                places.Remove(best);
                if (chosen.Count >= 5 && bestScore < 10f)
                    break;
                chosen.Add(best);
                AddSpawn(best);
            }
        }

        void AddSpawn(Vector2 at)
        {
            // Un cercle large quand il y a la place : les fruits n'arrivent pas toujours au même endroit.
            float radius = SpawnFree(at, 5f) ? 4f : 2f;
            Stamp stamp = new Stamp();
            stamp.Add(ObjectCatalog.FruitSpawn, 0f, 0f, 0f).settings = new Dictionary<string, float> { { "rayon", radius }, { "max", half > 45f ? 3f : 2f } };
            plan.Place(stamp, at.x, at.y);
            plan.Reserve(SpawnZone(at, 3.2f));
        }

        List<Vector2> SpawnPlaces()
        {
            List<Vector2> places = new List<Vector2>();
            Bounds bounds = ArenaShapes.Bounds(map.arena);
            for (float x = bounds.min.x + 3f; x < bounds.max.x; x += 2f)
            {
                for (float z = bounds.min.z + 3f; z < bounds.max.z; z += 2f)
                {
                    Vector2 p = new Vector2(x, z);
                    if ((p - start).magnitude > MapChecker.SpawnDistance + 3f && ArenaShapes.Contains(map.arena, x, z, 4f) && SpawnFree(p, 3.2f))
                        places.Add(p);
                }
            }

            return places;
        }

        // Un fruit peut tomber sur un sol accélérateur, pas sur un jump pad.
        static PlanBox SpawnZone(Vector2 at, float radius)
        {
            return PlanBox.At(at.x, at.y, radius * 2f, radius * 2f, 0.16f, MapChecker.SpawnSky);
        }

        bool SpawnFree(Vector2 at, float radius)
        {
            return plan.IsFree(SpawnZone(at, radius));
        }

        // ---------- Décor ----------

        // Le long du bord, toujours le même motif : c'est lui qui donne son air à la map.
        void Edges()
        {
            string[] pattern = theme.edge;
            float spacing = dice.Range(8f, 11f), inset = 2.6f;
            foreach (FloorPiece piece in ArenaShapes.Pieces(map.arena))
            {
                if (piece.bridge)
                    continue;

                for (int side = 0; side < piece.corners.Length; side++)
                {
                    if (!piece.open[side])
                        continue;

                    Vector2 a = piece.corners[side], b = piece.corners[(side + 1) % piece.corners.Length], along = (b - a).normalized;
                    Vector2 inward = new Vector2(along.y, -along.x);
                    float length = (b - a).magnitude;
                    int count = Mathf.Max(1, Mathf.FloorToInt(length / spacing));
                    for (int i = 0; i < count && plan.Count < 125; i++)
                    {
                        // Compté depuis le milieu : le motif est le même des deux côtés.
                        float t = (i + 0.5f) / count;
                        int step = Mathf.Min(i, count - 1 - i) + side % 2;
                        Vector2 at = a + along * (length * t) + inward * inset;
                        PlaceDecor(pattern[step % pattern.Length], at, Mathf.Atan2(-inward.x, -inward.y) * Mathf.Rad2Deg, step);
                    }
                }
            }
        }

        void PlaceDecor(string type, Vector2 at, float yaw, int step)
        {
            Vector3 size = Vector3.one * SizeOf(type);
            Color? color = null;
            if (type == "tube_neon")
            {
                size *= step % 2 == 0 ? 1.6f : 1.1f;
                color = step % 2 == 0 ? accent : second;
            }
            else if (type == "eclair" || type == "mediator")
            {
                color = second;
            }
            else if (type == "pilier")
            {
                size = new Vector3(2.2f, step % 2 == 0 ? 11f : 7f, 2.2f);
            }

            plan.Place(type, at.x, 0f, at.y, yaw, size, color);
        }

        // Taille habituelle de l'objet dans le catalogue.
        static float SizeOf(string type)
        {
            switch (type)
            {
                case "arbre_rond": case "arbre_petit": case "herbe_rase": return 3f;
                case "arbre_touffu": return 3.2f;
                case "arbre_fin": return 3.4f;
                case "grand_arbre": case "sapin": case "grand_arbre_neige": case "sapin_neige": return 3.6f;
                case "buisson": case "buisson_neige": return 2f;
                case "rocher": case "rocher_plat": return 1.8f;
                case "champignons": case "fleur": case "fleur_2": case "fleur_3": return 4f;
                case "herbe": return 2.5f;
                default: return 1f;
            }
        }

        // Par petits paquets dans les coins vides, en miroir. Le milieu et les passages restent dégagés.
        void Scatter()
        {
            Bounds bounds = ArenaShapes.Bounds(map.arena);
            bool soft = theme.scatter[0].StartsWith("herbe");
            int wanted = WantedObjects + (soft ? 30 : 0);

            for (int attempt = 0; attempt < 400 && plan.Count < wanted; attempt++)
            {
                float x = dice.Range(3f, bounds.max.x), z = dice.Range(bounds.min.z, bounds.max.z), yaw = Mathf.Round(dice.Range(0f, 360f));
                string type = dice.Pick(theme.scatter);
                if (!soft && new Vector2(x, z).magnitude < half * 0.3f)
                    continue;

                float size = SizeOf(type) * dice.Range(0.85f, 1.2f);
                Color? color = type == "tube_neon" ? (dice.Chance(0.5f) ? accent : second) : (Color?)null;
                if (!ArenaShapes.Contains(map.arena, x, z, 1.5f) || plan.Place(type, x, 0f, z, yaw, Vector3.one * size, color) == 0)
                    continue;
                plan.Place(type, -x, 0f, z, 360f - yaw, Vector3.one * size, color);

                // Les plantes poussent en massif.
                for (int i = 0; soft && i < 3; i++)
                {
                    float a = (yaw + i * 130f) * Mathf.Deg2Rad, px = x + Mathf.Sin(a) * 2.2f, pz = z + Mathf.Cos(a) * 2.2f;
                    string plant = dice.Pick(theme.scatter);
                    plan.Place(plant, px, 0f, pz, yaw, Vector3.one * SizeOf(plant));
                    plan.Place(plant, -px, 0f, pz, 360f - yaw, Vector3.one * SizeOf(plant));
                }
            }
        }

        // ---------- Relecture ----------

        void Finish()
        {
            for (int round = 0; round < 40; round++)
            {
                plan.Write();
                List<MapProblem> problems = MapChecker.Check(map);
                if (problems.Count == 0)
                    return;

                bool missingSpawns = false, missingObjects = false;
                foreach (MapProblem problem in problems)
                {
                    if (problem.culprit == null)
                    {
                        missingSpawns |= problem.message.Contains("apparition");
                        missingObjects |= problem.message.Contains("objets");
                    }
                    else if (problem.culprit.type != ObjectCatalog.PlayerStart)
                    {
                        plan.RemoveGroupOf(problem.culprit);
                    }
                }

                // Toujours pas assez de place pour les fruits : on dégage le terrain, structure après structure.
                if (missingSpawns && round >= 2)
                    plan.RemoveLastObstacle();
                if (missingSpawns)
                    PlaceSpawns();
                if (missingObjects)
                    Scatter();
            }

            plan.Write();
        }
    }
}
