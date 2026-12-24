using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Un objet fabriqué par le code : son plan, ses composants et sa fiche du catalogue.</summary>
public class PropEntry
{
    public string id;
    public string category;
    public Func<Prop> model;
    public string help;
    public Action<GameObject> wire;
    /// <summary>Derniers réglages de sa fiche, quand elle est créée.</summary>
    public Action<CatalogEntry> tune;
}

/// <summary>Tous les objets fabriqués par le code, dans l'ordre de la palette.</summary>
public static class PropList
{
    public const string Starts = "Départs";
    public const string Platforms = "Plateformes";
    public const string Walls = "Murs";
    public const string Interactive = "Interactifs";
    public const string Metal = "Scène metal";
    public const string Nature = "Nature";

    /// <summary>L'ordre des onglets.</summary>
    public static readonly string[] Categories = { Starts, Platforms, Walls, Interactive, Metal, Nature };

    public static List<PropEntry> All()
    {
        List<PropEntry> list = new List<PropEntry>();

        // ---------- Départs ----------
        Add(ObjectCatalog.PlayerStart, Starts, PadModels.PlayerStart, "Le joueur commence ici, tourné vers la flèche.",
            root => root.AddComponent<MapMarker>(),
            entry => { entry.maxCount = 1; entry.fixedSize = true; entry.tintable = false; });
        Add(ObjectCatalog.FruitSpawn, Starts, PadModels.FruitSpawn, "Les fruits arrivent autour de ce point. Sans aucun point, ils apparaissent un peu partout.",
            root => { root.AddComponent<MapMarker>(); root.AddComponent<SpawnPoint>(); },
            entry => { entry.fixedSize = true; entry.tintable = false; });

        // ---------- Plateformes ----------
        Add(ObjectCatalog.Platform, Platforms, BlockModels.Platform, "Une dalle à étirer dans tous les sens.");
        Add("plateforme_ronde", Platforms, BlockModels.RoundPlatform, "Une dalle ronde.");
        Add("plateforme_hexagone", Platforms, BlockModels.HexPlatform, "Une dalle à six côtés.");
        Add(ObjectCatalog.Ramp, Platforms, BlockModels.Ramp, "Pour monter en courant.");
        Add("tremplin", Platforms, BlockModels.Kicker, "Une rampe courbe : on en décolle.");
        Add("escalier", Platforms, BlockModels.Stairs, "Il se monte en courant, comme une rampe.");
        Add("pont", Platforms, BlockModels.Bridge, "Un tablier et ses garde-corps, pour passer au-dessus du vide.");

        // ---------- Murs ----------
        Add(ObjectCatalog.Wall, Walls, BlockModels.Wall, "Un mur plein, bon support pour un wall boost.");
        Add("muret", Walls, BlockModels.LowWall, "Assez bas pour sauter par-dessus.");
        Add("mur_incline", Walls, BlockModels.LeaningWall, "Un mur en pente, difficile à gravir.");
        Add("mur_perce", Walls, BlockModels.Doorway, "Un mur avec un grand passage au milieu.");
        Add("pilier", Walls, BlockModels.Pillar, "Pour casser les lignes de tir, ou grimper dessus.");

        // ---------- Interactifs ----------
        Add(ObjectCatalog.JumpPad, Interactive, PadModels.JumpPad, "Envoie en l'air le joueur et les fruits. Plus haut en rythme.",
            root => Pad(root, "Dalle", 22f, 13f));
        Add("jump_pad_batterie", Interactive, PadModels.DrumPad, "Un tambour géant : il envoie encore plus haut que le jump pad.",
            root => Pad(root, "Fut", 28f, 16f));
        Add(ObjectCatalog.WallBoost, Interactive, PadModels.WallBoost, "À coller sur un mur : la touche F, à côté, propulse loin du mur.",
            root =>
            {
                WallBoost boost = root.AddComponent<WallBoost>();
                PropWriter.Set(boost, "panel", root.transform.Find("Panneau"));
                PropWriter.Set(boost, "launchPlayerForce", 70f);
                PropWriter.Set(boost, "launchOtherForce", 45f);
            },
            entry => { entry.defaultRotation = new Vector3(90f, 0f, 0f); entry.defaultHeight = 2.8f; });
        Add(ObjectCatalog.SpeedFloor, Interactive, PadModels.SpeedFloor, "Emporte tout ce qui est dessus dans le sens de ses flèches.",
            root => PropWriter.Set(root.AddComponent<SpeedFloor>(), "zone", root.GetComponent<BoxCollider>()));

        // ---------- Scène metal ----------
        Add("ampli", Metal, AmpModels.Amp, "Ses membranes battent sur le beat.", root => Speaker(root, "Membranes", 0.14f));
        Add("mur_amplis", Metal, AmpModels.AmpWall, "Le fond de scène des grands concerts.", root => Speaker(root, "Membranes", 0.14f));
        Add("caisson", Metal, AmpModels.Subwoofer, "Un gros caisson de basse, à empiler.", root => Speaker(root, "Membranes", 0.22f));
        Add("projecteur", Metal, LightModels.MovingHead, "Son faisceau balaie la salle et s'embrase sur le beat.", root =>
        {
            StageLight light = root.AddComponent<StageLight>();
            Transform arm = root.transform.Find("Bras");
            PropWriter.Set(light, "arm", arm);
            PropWriter.Set(light, "heads", new[] { arm.Find("Tete") });
        });
        Add("portique", Metal, LightModels.Gantry, "Cinq projecteurs accrochés à un portique de 18 mètres.", root =>
        {
            StageLight light = root.AddComponent<StageLight>();
            PropWriter.Set(light, "heads", Enumerable.Range(1, 5).Select(i => root.transform.Find("Tete " + i)).ToArray());
            PropWriter.Set(light, "sweep", 28f);
            PropWriter.Set(light, "lens", 0.58f);
            PropWriter.Set(light, "startWidth", 0.7f);
            PropWriter.Set(light, "endWidth", 4f);
            PropWriter.Set(light, "brightness", 0.26f);
        });
        Add("arche", Metal, LightModels.NeonArch, "Une porte de néon, visible de très loin.");
        Add("tube_neon", Metal, LightModels.NeonTube, "Un néon planté droit, à aligner ou à incliner.");
        Add("eclair", Metal, LightModels.NeonBolt, "Une enseigne en forme d'éclair.");
        Add("ecran", Metal, LightModels.Screen, "Un écran géant qui joue l'égaliseur de la musique.");
        Add("lance_flammes", Metal, StageModels.FlameThrower, "Crache une colonne de feu sur le beat. Il ne blesse personne.", root => root.AddComponent<StageFlame>());
        Add("crane", Metal, SkullModels.Skull, "Le crâne à crête de néon.");
        Add("guitare", Metal, GuitarModels.Guitar, "Une guitare de 13 mètres plantée dans le sol.");
        Add("cymbale", Metal, StageModels.Cymbal, "Elle oscille sur le beat. On peut monter dessus.",
            root => PropWriter.Set(root.AddComponent<BeatSwing>(), "part", root.transform.Find("Cymbale")));
        Add("micro", Metal, StageModels.Microphone, "Un micro sur pied, haut comme un fruit.");
        Add("mediator", Metal, StageModels.Pick, "Un médiator géant planté dans le sol.");
        Add("vinyle", Metal, StageModels.Vinyl, "Un disque géant qui tourne, plus vite sur le beat.",
            root => PropWriter.Set(root.AddComponent<Turntable>(), "part", root.transform.Find("Disque")));
        Add("flight_case", Metal, StageModels.FlightCase, "Une caisse de tournée : de quoi se couvrir ou grimper.");
        Add("barriere", Metal, StageModels.Barrier, "La barrière du premier rang.");

        return list;

        void Add(string id, string category, Func<Prop> model, string help, Action<GameObject> wire = null, Action<CatalogEntry> tune = null)
        {
            list.Add(new PropEntry { id = id, category = category, model = model, help = help, wire = wire, tune = tune });
        }
    }

    static void Pad(GameObject root, string plate, float player, float fruits)
    {
        JumpPad pad = root.AddComponent<JumpPad>();
        PropWriter.Set(pad, "plate", root.transform.Find(plate));
        PropWriter.Set(pad, "launchPlayerForce", player);
        PropWriter.Set(pad, "launchOtherForce", fruits);
    }

    static void Speaker(GameObject root, string part, float travel)
    {
        BeatSpeaker speaker = root.AddComponent<BeatSpeaker>();
        PropWriter.Set(speaker, "membranes", root.transform.Find(part));
        PropWriter.Set(speaker, "travel", travel);
    }
}
