using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Maps composées à la main : celle qu'on obtient en cliquant sur « Nouvelle map », et la map de démonstration.
/// Elles sont écrites avec les mêmes structures que « Surprends-moi ».
/// </summary>
public static class MapTemplates
{
    /// <summary>Ajoute le départ et les apparitions de la map par défaut, s'il n'y en a pas : la map reste jouable.</summary>
    public static void AddStarts(MapData map)
    {
        MapData model = CreateDefault("", map.music);
        foreach (string type in new[] { ObjectCatalog.PlayerStart, ObjectCatalog.FruitSpawn })
        {
            if (map.objects.Exists(o => o.type == type))
                continue;

            foreach (MapObject o in model.objects.FindAll(o => o.type == type))
            {
                o.uid = 0;
                map.objects.Add(o);
            }
        }
    }

    /// <summary>
    /// La map par défaut, jouable sans rien changer : le centre est dégagé, tout le reste est symétrique autour.
    /// Deux voies rapides en sens inverse font le tour, deux perchoirs et la scène donnent de la hauteur.
    /// </summary>
    public static MapData CreateDefault(string name, string music)
    {
        MapData map = new MapData { id = MapRules.NewId(), name = name, music = music };
        MapRules.ApplyDifficulty(map, Difficulty.Normal);
        map.fruits.explosiveShare = 0.2f;

        Sketch s = new Sketch(map, NeonStyle.Cyan, NeonStyle.Violet);
        s.Start(0f, -23f);

        s.Stage(18f, 3, 30f);
        s.Pair("lance_flammes", 13.5f, 23.5f, 0f);
        s.Pair("ampli", 17.6f, 31f, 12f);
        s.Pair("caisson", 27f, 28f, 35f);

        // La boucle : on monte à droite, on redescend à gauche.
        s.Floor(27.5f, -6f, 0f, 14f);
        s.Floor(-27.5f, -2f, 180f, 14f);

        // De la hauteur : un jump pad, une dalle.
        s.Pair(k => { k.Table(0f, 0f, 7f, 7f, 5f, k.accent, ObjectCatalog.Platform, 2.4f); k.Pad(0f, -5.8f, 5f); k.Prop("eclair", 0f, 2f, 0f, 0.7f, 5f, NeonStyle.Gold); }, 18f, 12f, 90f);

        // Un long mur à longer en wall dash, avec un panneau qui renvoie vers le centre.
        s.Pair(k => { k.Wall(0f, 0f, 13f, 6f, 1f, 0f, k.second); k.Boost(0f, -0.5f, 180f); }, 18f, -8f, 90f);
        s.Pair(MapStructures.Named("marches"), 25f, -24f, 45f);

        s.Spawn(9f, 4f);
        s.Spawn(-9f, 4f);
        s.Spawn(27f, 18f);
        s.Spawn(-27f, 18f);
        s.Spawn(0f, 13f);
        s.Spawn(-15f, -24f);

        for (int i = 0; i < 4; i++)
            s.Tubes(32.6f, -28f + i * 14f, i % 2 == 0 ? 1.6f : 1.1f, i % 2 == 0 ? NeonStyle.Cyan : NeonStyle.Pink);
        s.Tubes(9f, -32.6f, 1.6f, NeonStyle.Pink);
        s.Tubes(21f, -32.6f, 1.1f, NeonStyle.Cyan);
        s.Pair("projecteur", 32f, 33f, 45f);
        return s.Done();
    }

    /// <summary>
    /// La map de démonstration, qui montre tout dans un parcours naturel : la piste d'élan et son tremplin, le tambour
    /// géant, les ruelles à wall dash, les tours, puis la grande scène. Elle est livrée dans StreamingAssets/Exemples/Maps.
    /// </summary>
    public static MapData CreateDemo()
    {
        MapData map = new MapData { id = "demo-pulp-riff", name = "Pulp Riff : la démo", music = MusicLibrary.FolderPrefix + "Pulp Riff (démo)" };
        MapRules.ApplyDifficulty(map, Difficulty.Normal);
        map.arena.size = 100f;
        map.arena.wallHeight = 14f;
        map.ambience = AmbiencePresets.Create("concert");
        map.fruits.explosiveShare = 0.35f;
        map.fruits.maxAlive = 10;
        map.fruits.spawnInterval = 1.2f;
        map.rules.endDelay = 4f;

        Sketch s = new Sketch(map, NeonStyle.Cyan, NeonStyle.Pink);
        s.Start(0f, -40f);

        // La grande scène, avec ses ailes d'amplis et ses guitares géantes.
        s.Stage(28f, 0, 45f);
        s.Pair("mur_amplis", 27f, 44.5f, 12f);
        s.Pair("guitare", 41.5f, 41f, 30f);
        s.Pair("lance_flammes", 20f, 37f, 0f);
        s.Pair("lance_flammes", 31f, 36f, 0f);

        // Tout droit : une piste, un tremplin, et on survole le premier paquet de fruits.
        s.One(k => { k.SpeedFloor(0f, -6.3f, 0f, 12f, 30f); k.Slope(0f, 0f, 0f, 6f, 2.4f, 6.5f, 0f, PieceShapes.Kicker, k.second); }, 0f, -20f, 0f);
        s.One(MapStructures.Named("autel"), 0f, 16f, 0f);

        // De chaque côté : une ruelle à wall dash, puis une tour à trois étages.
        s.Pair(k =>
        {
            k.Wall(-3.5f, 0f, 16f, 7.5f, 1f, 90f, k.accent);
            k.Wall(3.5f, 0f, 16f, 7.5f, 1f, 90f, k.accent);
            k.Pad(0f, -9f, 5f);
            k.Boost(-4f, 0f, 270f, 80f);
            k.Prop("tube_neon", -3.5f, 8.6f, 0f, 1.3f, 0f, k.second);
            k.Prop("tube_neon", 3.5f, 8.6f, 0f, 1.3f, 0f, k.second);
        }, 20f, -20f, 0f);
        s.Pair(k =>
        {
            k.Block(0f, 0f, 7f, 7f, 3f);
            k.Slope(0f, -10.1f, 0f, 5f, 3f, 6.6f, 0f, PieceShapes.Stairs, k.second);
            k.Table(-7.5f, 0.5f, 6f, 6f, 7f, k.accent, ObjectCatalog.Platform, 1.6f);
            k.Pad(1.5f, 1.4f, 4f, 3f);
            k.Table(-3.6f, 7.7f, 6f, 6f, 11f, k.second, PieceShapes.Hex, 1.6f);
            k.Pad(-7.9f, -0.4f, 4f, 7f);
            k.Prop("eclair", -3.6f, 8.6f, 0f, 0.8f, 11f, NeonStyle.Gold);
        }, 24f, 13f, 90f);

        // Le grand circuit : montée à droite sous les arches, passage devant la scène, retour à gauche.
        foreach (float z in new[] { -30f, -14f, 2f, 18f })
        {
            s.Floor(41f, z, 0f, 9f);
            s.Floor(-41f, z, 180f, 9f);
        }

        s.Floor(32f, 29f, 285f, 9f);
        s.Floor(-32f, 29f, 255f, 9f);
        s.Pair("arche", 41f, -6f, 0f, NeonStyle.Pink);
        s.Pair("arche", 41f, 10f, 0f, NeonStyle.Violet);
        s.Floor(-36f, -40.5f, 135f, 6f);
        s.Floor(-20f, -45.5f, 90f, 9f);
        s.Floor(20f, -45.5f, 90f, 9f);
        s.Floor(36f, -41.5f, 45f, 6f);

        // Deux murs à panneau se renvoient le joueur par-dessus le centre.
        s.Pair(k => { k.Wall(0f, 0f, 9f, 7f, 1.2f, 0f, k.accent); k.Boost(0f, -0.6f, 180f, 90f); }, 16f, 1f, 90f);
        s.Pair(MapStructures.Named("abri"), 27f, -36f, 0f);

        foreach (float x in new[] { -1f, 1f })
        {
            s.Spawn(x * 9f, 5f);
            s.Spawn(x * 10f, 26f);
            s.Spawn(x * 33f, -24f);
            s.Spawn(x * 33f, 1f);
        }

        s.Spawn(0f, 3f);

        for (int i = 0; i < 6; i++)
            s.Tubes(48.6f, -44f + i * 15f, i % 2 == 0 ? 1.8f : 1.2f, i % 2 == 0 ? NeonStyle.Cyan : NeonStyle.Pink);
        for (int i = 0; i < 3; i++)
            s.Tubes(8f + i * 14f, -48.6f, i % 2 == 0 ? 1.8f : 1.2f, i % 2 == 0 ? NeonStyle.Pink : NeonStyle.Cyan);
        return s.Done();
    }

    /// <summary>Petit carnet de croquis pour poser les choses à la main, à droite et à gauche d'un coup.</summary>
    class Sketch
    {
        readonly MapPlan plan;
        readonly Color accent, second;

        public Sketch(MapData map, Color accent, Color second)
        {
            plan = new MapPlan(map);
            this.accent = accent;
            this.second = second;
        }

        // Une position mal choisie dans le code se voit tout de suite dans la console.
        void Put(Stamp stamp, float x, float z, float yaw = 0f, bool mirror = false)
        {
            if (plan.Place(stamp, x, z, yaw, mirror) == 0)
                Debug.LogWarning($"Map « {plan.map.name} » : pas de place pour {stamp.objects[0].type} en ({x}, {z}).");
        }

        MapKit Kit(int seed = 1)
        {
            return new MapKit(seed, plan.map, accent, second);
        }

        public void Start(float x, float z)
        {
            plan.Place(ObjectCatalog.PlayerStart, x, 0f, z, 0f, Vector3.one);
            plan.Reserve(PlanBox.At(x, z, 12.4f, 12.4f, 0.05f, 12f));
        }

        public void Stage(float width, int seed, float z)
        {
            Put(MapStructures.Stage(Kit(seed), width, out _), 0f, z);
        }

        public void Floor(float x, float z, float yaw, float length)
        {
            MapKit kit = Kit();
            kit.SpeedFloor(0f, 0f, 0f, length, 28f);
            Put(kit.stamp, x, z, yaw);
        }

        public void One(Action<MapKit> build, float x, float z, float yaw)
        {
            MapKit kit = Kit();
            build(kit);
            Put(kit.stamp, x, z, yaw);
        }

        /// <summary>À droite telle quelle, à gauche en miroir.</summary>
        public void Pair(Action<MapKit> build, float x, float z, float yaw)
        {
            MapKit kit = Kit();
            build(kit);
            Put(kit.stamp, x, z, yaw);
            Put(kit.stamp, -x, z, -yaw, true);
        }

        public void Pair(string prop, float x, float z, float yaw, Color? color = null)
        {
            Pair(k => k.Prop(prop, 0f, 0f, 0f, 1f, 0f, color), x, z, yaw);
        }

        public void Tubes(float x, float z, float size, Color color)
        {
            Pair(k => k.Prop("tube_neon", 0f, 0f, 0f, size, 0f, color), x, z, 0f);
        }

        public void Spawn(float x, float z)
        {
            Stamp stamp = new Stamp();
            stamp.Add(ObjectCatalog.FruitSpawn, 0f, 0f, 0f).settings = new Dictionary<string, float> { { "rayon", 3f }, { "max", 3f } };
            Put(stamp, x, z);
        }

        public MapData Done()
        {
            plan.Write();
            return plan.map;
        }
    }
}
