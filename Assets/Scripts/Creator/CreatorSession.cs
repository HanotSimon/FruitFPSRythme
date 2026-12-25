using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Poignées affichées sur l'objet sélectionné.</summary>
public enum CreatorTool { Move, Rotate, Scale }

/// <summary>
/// L'état du créateur : la map en cours, la sélection, l'outil, l'historique.
/// Il est statique, donc il survit au passage dans le jeu quand on clique sur « Tester » :
/// au retour, tout est exactement comme on l'avait laissé.
///
/// Principe : toute modification passe par <see cref="Change"/>, qui garde une copie de la map,
/// change les données, puis remet la scène 3D en accord avec elles. Annuler, c'est reprendre une copie.
/// La vue 3D et l'interface ne se parlent jamais directement : elles lisent et modifient cet état.
/// </summary>
public static class CreatorSession
{
    const int MaxHistory = 100;
    // Deux changements de même nature plus rapprochés que ça n'en font qu'un dans l'historique (curseurs, poignées).
    const float MergeSeconds = 0.8f;

    class Step
    {
        public string label;
        public MapData map;
        public List<int> selection;
    }

    /// <summary>La map en cours. Ne jamais la modifier directement : passer par <see cref="Change"/>.</summary>
    public static MapData Map { get; private set; }

    /// <summary>La map construite dans la scène du créateur (null pendant un test).</summary>
    public static BuiltMap World { get; private set; }

    /// <summary>Des changements n'ont pas encore été enregistrés.</summary>
    public static bool Dirty { get; private set; }

    // ---------- Événements ----------

    /// <summary>Quelque chose a changé dans la map (y compris annuler, rétablir, ouvrir).</summary>
    public static event Action MapChanged;
    public static event Action SelectionChanged;
    /// <summary>L'outil, la grille, l'objet à poser ou l'aide ont changé.</summary>
    public static event Action ToolsChanged;

    static readonly List<Step> undo = new List<Step>();
    static readonly List<Step> redo = new List<Step>();
    static readonly List<int> selection = new List<int>();
    static readonly Dictionary<int, MapObjectInstance> instances = new Dictionary<int, MapObjectInstance>();
    static int nextUid = 1;
    static string lastMergeKey;
    static float lastChangeTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Map = null;
        World = null;
        Dirty = false;
        MapChanged = null;
        SelectionChanged = null;
        ToolsChanged = null;
        undo.Clear();
        redo.Clear();
        selection.Clear();
        instances.Clear();
        nextUid = 1;
        lastMergeKey = null;
        placing = null;
        tool = CreatorTool.Move;
        snap = true;
        snapStep = 1f;
        hint = "";
        HasCamera = false;
    }

    // ---------- Ouvrir et construire ----------

    /// <summary>Commence à travailler sur une map (historique vidé).</summary>
    public static void Open(MapData map)
    {
        Map = map;
        MapRules.Repair(Map);
        GiveUids();

        undo.Clear();
        redo.Clear();
        selection.Clear();
        lastMergeKey = null;
        placing = null;
        Dirty = string.IsNullOrEmpty(map.filePath);
        HasCamera = false;

        if (World != null)
            Sync();
        MapChanged?.Invoke();
        SelectionChanged?.Invoke();
        ToolsChanged?.Invoke();
    }

    /// <summary>
    /// À appeler à l'arrivée dans la scène du créateur (par la vue 3D ET par l'interface : seul le premier appel agit).
    /// Ouvre la map demandée par le menu, ou reprend celle en cours au retour d'un test, puis la construit.
    /// </summary>
    public static void Enter()
    {
        if (World != null && World.root != null)
            return;

        MapData requested = GameSession.TakeCreatorMap();
        if (requested != null)
            Open(requested);
        else if (Map == null)
            Open(MapTemplates.CreateDefault("Ma map", FirstPlayableSong()));   // scène lancée directement depuis Unity

        BuildWorld();
    }

    static string FirstPlayableSong()
    {
        foreach (SongInfo song in MusicLibrary.Songs)
        {
            if (song.IsPlayable)
                return song.id;
        }

        return "";
    }

    static void BuildWorld()
    {
        instances.Clear();
        World = MapBuilder.Build(Map, null, true);
        appliedArena = Copy(Map.arena);
        appliedAmbience = Copy(Map.ambience);

        foreach (MapObjectInstance instance in World.objects)
        {
            instances[instance.data.uid] = instance;
            applied[instance.data.uid] = new Applied(instance.data);
        }
    }

    /// <summary>La scène du créateur se ferme.</summary>
    public static void ForgetWorld()
    {
        World = null;
        instances.Clear();
        applied.Clear();
    }

    static void GiveUids()
    {
        HashSet<int> used = new HashSet<int>();
        foreach (MapObject o in Map.objects)
        {
            if (o.uid <= 0 || !used.Add(o.uid))
            {
                o.uid = nextUid++;
                used.Add(o.uid);
            }

            nextUid = Mathf.Max(nextUid, o.uid + 1);
        }
    }

    // ---------- Modifier ----------

    /// <summary>
    /// Modifie la map. Exemple : Change("Changer la gravité", () => Map.rules.gravity = value, "gravite")
    /// </summary>
    /// <param name="label">Nom affiché par « Annuler ».</param>
    /// <param name="mergeKey">Change répété avec la même clé (curseur, poignée qu'on tire) : une seule étape dans l'historique.</param>
    public static void Change(string label, Action edit, string mergeKey = null)
    {
        if (Map == null)
            return;

        float now = Time.unscaledTime;
        bool merge = mergeKey != null && mergeKey == lastMergeKey && undo.Count > 0
            && (now - lastChangeTime < MergeSeconds || (Mouse.current != null && Mouse.current.leftButton.isPressed));
        if (!merge)
        {
            undo.Add(Snapshot(label));
            if (undo.Count > MaxHistory)
                undo.RemoveAt(0);
        }

        lastMergeKey = mergeKey;
        lastChangeTime = now;
        redo.Clear();

        edit();
        GiveUids();
        Dirty = true;

        Sync();
        MapChanged?.Invoke();
    }

    /// <summary>Termine un changement continu (souris relâchée) : le suivant sera une nouvelle étape de l'historique.</summary>
    public static void EndChange()
    {
        lastMergeKey = null;
    }

    static Step Snapshot(string label)
    {
        return new Step { label = label, map = Map.Clone(), selection = new List<int>(selection) };
    }

    public static bool CanUndo => undo.Count > 0;
    public static bool CanRedo => redo.Count > 0;
    /// <summary>Ce que « Annuler » va défaire, par exemple « Poser un jump pad ».</summary>
    public static string UndoLabel => CanUndo ? undo[undo.Count - 1].label : "";
    public static string RedoLabel => CanRedo ? redo[redo.Count - 1].label : "";

    public static void Undo()
    {
        Travel(undo, redo);
    }

    public static void Redo()
    {
        Travel(redo, undo);
    }

    static void Travel(List<Step> from, List<Step> to)
    {
        if (from.Count == 0)
            return;

        Step step = from[from.Count - 1];
        from.RemoveAt(from.Count - 1);
        to.Add(Snapshot(step.label));

        // Le fichier et l'identité de la map ne changent pas en remontant l'historique.
        step.map.filePath = Map.filePath;
        step.map.id = Map.id;
        Map = step.map;

        selection.Clear();
        selection.AddRange(step.selection);
        selection.RemoveAll(uid => Find(uid) == null);
        lastMergeKey = null;
        Dirty = true;

        Sync();
        MapChanged?.Invoke();
        SelectionChanged?.Invoke();
    }

    /// <summary>Remplace toute la map (bouton « Surprends-moi »), en gardant l'identité, le nom et la musique. Annulable.</summary>
    public static void Replace(string label, MapData newMap)
    {
        Change(label, () =>
        {
            newMap.id = Map.id;
            newMap.name = Map.name;
            newMap.music = Map.music;
            newMap.audioOffsetMs = Map.audioOffsetMs;
            newMap.filePath = Map.filePath;
            newMap.builtIn = false;
            foreach (MapObject o in newMap.objects)
                o.uid = 0;
            Map = newMap;
            selection.Clear();
        });
        SelectionChanged?.Invoke();
    }

    // ---------- Objets ----------

    public static MapObject Find(int uid)
    {
        foreach (MapObject o in Map.objects)
        {
            if (o.uid == uid)
                return o;
        }

        return null;
    }

    /// <summary>L'objet de la scène qui représente ces données.</summary>
    public static MapObjectInstance InstanceOf(MapObject o)
    {
        return o != null && instances.TryGetValue(o.uid, out MapObjectInstance instance) ? instance : null;
    }

    public static CatalogEntry EntryOf(MapObject o)
    {
        ObjectCatalog catalog = GameAssets.Instance != null ? GameAssets.Instance.catalog : null;
        return o != null && catalog != null ? catalog.Find(o.type) : null;
    }

    public static int CountOf(string type)
    {
        int count = 0;
        foreach (MapObject o in Map.objects)
        {
            if (o.type == type)
                count++;
        }

        return count;
    }

    /// <summary>
    /// Pose un objet et le sélectionne. Si le maximum est atteint (un seul départ du joueur),
    /// c'est l'objet existant qui est déplacé.
    /// </summary>
    public static MapObject Place(CatalogEntry entry, Vector3 position, Vector3 rotation, Vector3 scale)
    {
        MapObject placed = null;

        if (entry.maxCount > 0 && CountOf(entry.id) >= entry.maxCount)
        {
            placed = Map.objects.Find(o => o.type == entry.id);
            Change("Déplacer : " + entry.Label, () =>
            {
                placed.position = position;
                placed.rotation = rotation;
            });
        }
        else
        {
            placed = new MapObject { type = entry.id, position = position, rotation = rotation, scale = scale };
            Change("Poser : " + entry.Label, () => Map.objects.Add(placed));
        }

        Select(placed);
        return placed;
    }

    /// <summary>Copie les objets sélectionnés à côté, et sélectionne les copies.</summary>
    public static void DuplicateSelection(Vector3 offset)
    {
        List<MapObject> sources = SelectedObjects();
        sources.RemoveAll(o =>
        {
            CatalogEntry entry = EntryOf(o);
            return entry != null && entry.maxCount > 0 && CountOf(o.type) >= entry.maxCount;
        });
        if (sources.Count == 0)
            return;

        List<MapObject> copies = new List<MapObject>();
        Change(sources.Count == 1 ? "Dupliquer" : "Dupliquer " + sources.Count + " objets", () =>
        {
            foreach (MapObject source in sources)
            {
                MapObject copy = JsonFiles.Clone(source);
                copy.uid = 0;
                copy.position += offset;
                Map.objects.Add(copy);
                copies.Add(copy);
            }
        });

        selection.Clear();
        foreach (MapObject copy in copies)
            selection.Add(copy.uid);
        SelectionChanged?.Invoke();
    }

    public static void DeleteSelection()
    {
        if (selection.Count == 0)
            return;

        Change(selection.Count == 1 ? "Supprimer" : "Supprimer " + selection.Count + " objets",
            () => Map.objects.RemoveAll(o => selection.Contains(o.uid)));
        SelectNone();
    }

    // ---------- Sélection ----------

    public static IReadOnlyList<int> Selection => selection;

    /// <summary>Le seul objet sélectionné (null si aucun ou plusieurs).</summary>
    public static MapObject Selected => selection.Count == 1 ? Find(selection[0]) : null;

    public static List<MapObject> SelectedObjects()
    {
        List<MapObject> objects = new List<MapObject>();
        foreach (int uid in selection)
        {
            MapObject o = Find(uid);
            if (o != null)
                objects.Add(o);
        }

        return objects;
    }

    public static bool IsSelected(MapObject o)
    {
        return o != null && selection.Contains(o.uid);
    }

    /// <param name="additive">Vrai (Maj ou Ctrl enfoncée) : ajoute ou retire l'objet de la sélection.</param>
    public static void Select(MapObject o, bool additive = false)
    {
        if (o == null)
        {
            if (!additive)
                SelectNone();
            return;
        }

        if (!additive)
        {
            selection.Clear();
            selection.Add(o.uid);
        }
        else if (!selection.Remove(o.uid))
        {
            selection.Add(o.uid);
        }

        SelectionChanged?.Invoke();
    }

    /// <summary>Plusieurs objets d'un coup (rectangle, collage) : l'affichage ne se met à jour qu'une fois.</summary>
    public static void SelectMany(IEnumerable<MapObject> objects, bool additive = false)
    {
        if (!additive)
            selection.Clear();
        foreach (MapObject o in objects)
        {
            if (!selection.Contains(o.uid))
                selection.Add(o.uid);
        }

        SelectionChanged?.Invoke();
    }

    public static void SelectAll()
    {
        selection.Clear();
        foreach (MapObject o in Map.objects)
            selection.Add(o.uid);
        SelectionChanged?.Invoke();
    }

    public static void SelectNone()
    {
        if (selection.Count == 0)
            return;

        selection.Clear();
        SelectionChanged?.Invoke();
    }

    // ---------- Outils ----------

    static CatalogEntry placing;
    static CreatorTool tool = CreatorTool.Move;
    static bool snap = true;
    static float snapStep = 1f;
    static string hint = "";

    /// <summary>L'objet de la palette en cours de pose, sous la souris (null = on sélectionne).</summary>
    public static CatalogEntry Placing
    {
        get => placing;
        set
        {
            if (placing == value) return;
            placing = value;
            if (value != null) SelectNone();
            ToolsChanged?.Invoke();
        }
    }

    public static CreatorTool Tool
    {
        get => tool;
        set { if (tool != value) { tool = value; ToolsChanged?.Invoke(); } }
    }

    /// <summary>Grille magnétique.</summary>
    public static bool Snap
    {
        get => snap;
        set { if (snap != value) { snap = value; ToolsChanged?.Invoke(); } }
    }

    /// <summary>Pas de la grille, en mètres (0,5, 1, 2 ou 5).</summary>
    public static float SnapStep
    {
        get => snapStep;
        set { if (!Mathf.Approximately(snapStep, value)) { snapStep = value; ToolsChanged?.Invoke(); } }
    }

    /// <summary>Ligne d'aide : ce que la souris et le clavier font à cet instant.</summary>
    public static string Hint
    {
        get => hint;
        set { if (hint != value) { hint = value; ToolsChanged?.Invoke(); } }
    }

    // ---------- Caméra gardée pendant un test ----------

    public static bool HasCamera;
    public static Vector3 CameraPosition;
    public static float CameraYaw;
    public static float CameraPitch;

    // ---------- Enregistrer et tester ----------

    /// <summary>Enregistre la map. Renvoie un message d'erreur, ou null si tout va bien.</summary>
    public static string Save()
    {
        string error = MapStorage.Save(Map);
        if (error == null)
        {
            Dirty = false;
            MapChanged?.Invoke();
        }

        return error;
    }

    /// <summary>Lance la map tout de suite. Elle est enregistrée au passage : rien ne se perd si le jeu est fermé.</summary>
    public static string Test()
    {
        string error = Save();
        placing = null;
        GameSession.Test(Map.Clone());
        return error;
    }

    // ---------- Scène en accord avec les données ----------

    // Dernier état appliqué à la scène : on ne touche qu'à ce qui a vraiment changé.
    struct Applied
    {
        readonly string type;
        readonly Vector3 position;
        readonly Vector3 rotation;
        readonly Vector3 scale;
        readonly Color? color;
        readonly int settings;

        public Applied(MapObject o)
        {
            type = o.type;
            position = o.position;
            rotation = o.rotation;
            scale = o.scale;
            color = o.color;
            settings = HashOf(o.settings);
        }

        public bool SameType(MapObject o) => type == o.type;

        public bool Same(MapObject o)
        {
            return position == o.position && rotation == o.rotation && scale == o.scale
                && Nullable.Equals(color, o.color) && settings == HashOf(o.settings);
        }

        static int HashOf(Dictionary<string, float> settings)
        {
            int hash = 0;
            if (settings != null)
            {
                foreach (KeyValuePair<string, float> pair in settings)
                    hash ^= pair.Key.GetHashCode() * 397 ^ pair.Value.GetHashCode();
            }

            return hash;
        }
    }

    static readonly Dictionary<int, Applied> applied = new Dictionary<int, Applied>();
    static ArenaSettings appliedArena;
    static AmbienceSettings appliedAmbience;

    static void Sync()
    {
        if (World == null)
            return;

        World.data = Map;

        if (!Same(appliedArena, Map.arena))
        {
            appliedArena = Copy(Map.arena);
            MapBuilder.RebuildArena(World);
            MapBuilder.ApplyAmbience(World);
        }

        if (!Same(appliedAmbience, Map.ambience))
        {
            appliedAmbience = Copy(Map.ambience);
            MapBuilder.ApplyAmbience(World);
        }

        // Objets disparus (ou dont le type a changé).
        HashSet<int> alive = new HashSet<int>();
        foreach (MapObject o in Map.objects)
        {
            if (applied.TryGetValue(o.uid, out Applied state) && state.SameType(o))
                alive.Add(o.uid);
        }

        foreach (int uid in new List<int>(applied.Keys))
        {
            if (alive.Contains(uid))
                continue;

            if (instances.TryGetValue(uid, out MapObjectInstance gone) && gone != null)
                MapBuilder.RemoveObject(World, gone);
            instances.Remove(uid);
            applied.Remove(uid);
        }

        // Objets nouveaux ou modifiés.
        foreach (MapObject o in Map.objects)
        {
            if (!alive.Contains(o.uid))
            {
                MapObjectInstance created = MapBuilder.AddObject(World, o);
                if (created != null)
                    instances[o.uid] = created;
                applied[o.uid] = new Applied(o);
                continue;
            }

            if (!instances.TryGetValue(o.uid, out MapObjectInstance instance) || instance == null)
                continue;

            // Après un retour en arrière, les données sont de nouveaux objets : on rebranche.
            instance.data = o;
            if (!applied[o.uid].Same(o))
            {
                MapBuilder.Refresh(World, instance);
                applied[o.uid] = new Applied(o);
            }
        }
    }

    static bool Same(ArenaSettings a, ArenaSettings b)
    {
        return a != null && a.shape == b.shape && a.prefab == b.prefab && a.size == b.size && a.wallHeight == b.wallHeight;
    }

    static bool Same(AmbienceSettings a, AmbienceSettings b)
    {
        return a != null && a.preset == b.preset && a.skyTop == b.skyTop && a.skyHorizon == b.skyHorizon
            && a.floor == b.floor && a.walls == b.walls && a.neon == b.neon && a.light == b.light
            && a.lightIntensity == b.lightIntensity && a.fog == b.fog;
    }

    static T Copy<T>(T settings) where T : class
    {
        return JsonFiles.Clone(settings);
    }
}
