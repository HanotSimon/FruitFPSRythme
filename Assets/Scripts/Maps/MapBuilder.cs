using System.Collections.Generic;
using UnityEngine;

/// <summary>Une map construite dans la scène.</summary>
public class BuiltMap
{
    public MapData data;
    public Transform root;
    /// <summary>Le sol et les murs du bord.</summary>
    public Transform arenaRoot;
    /// <summary>Les objets posés.</summary>
    public Transform objectsRoot;
    public readonly List<MapObjectInstance> objects = new List<MapObjectInstance>();

    /// <summary>Vrai dans le créateur : rien ne bouge, les repères (départ, apparitions) sont visibles.</summary>
    public bool editing;

    /// <summary>Où poser les pieds du joueur, et dans quelle direction il regarde.</summary>
    public Vector3 playerPosition;
    public float playerYaw;

    /// <summary>Sous cette hauteur, on est tombé hors de l'arène.</summary>
    public float killHeight = -20f;

    /// <summary>Ciel, lumière et matériaux de cette map.</summary>
    public MapLook look;
    public ArenaView arena;
    /// <summary>Endroit éteint où les objets sont préparés avant d'apparaître : leurs scripts démarrent déjà réglés.</summary>
    public Transform workshop;
}

/// <summary>
/// Construit une map dans la scène à partir de ses données : arène, ambiance, objets.
/// Utilisé à la fois par le jeu et par le créateur : ce qu'on voit en éditant est ce qu'on joue.
/// </summary>
public static class MapBuilder
{
    // Chaque problème n'est signalé qu'une fois, même si l'objet est posé cent fois.
    static readonly HashSet<string> warned = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        warned.Clear();
    }

    // ---------- La map entière ----------

    /// <param name="editing">Vrai dans le créateur de maps.</param>
    public static BuiltMap Build(MapData map, Transform parent, bool editing = false)
    {
        BuiltMap built = new BuiltMap { data = map, editing = editing };

        built.root = Child(parent, "Map");
        built.root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        built.look = built.root.gameObject.AddComponent<MapLook>();
        built.arenaRoot = Child(built.root, "Arène");
        built.arena = built.arenaRoot.gameObject.AddComponent<ArenaView>();
        built.arena.Setup(built.look);
        built.objectsRoot = Child(built.root, "Objets");
        built.workshop = Child(built.root, "Préparation");
        built.workshop.gameObject.SetActive(false);

        ApplyAmbience(built);
        RebuildArena(built);
        foreach (MapObject o in map.objects)
            AddObject(built, o);

        FindStart(built);
        return built;
    }

    /// <summary>Reconstruit le sol et les murs (forme ou taille changée).</summary>
    public static void RebuildArena(BuiltMap built)
    {
        ArenaSettings settings = built.data.arena;

        if (settings.shape != ArenaShape.Project)
        {
            built.killHeight = -15f;
            built.arena.Show(settings, built.editing);
            return;
        }

        built.killHeight = -20f;
        GameObject prefab = GameAssets.Instance != null ? GameAssets.Instance.FindArena(settings.prefab) : null;
        if (prefab == null)
        {
            // Mieux vaut un sol tout simple qu'une chute sans fin.
            WarnOnce("Arène introuvable : « " + settings.prefab + " ». Un sol carré la remplace.");
            built.arena.Show(new ArenaSettings { shape = ArenaShape.Square, size = settings.size, wallHeight = settings.wallHeight }, built.editing);
            return;
        }

        GameObject copy = Object.Instantiate(prefab, built.workshop, false);
        copy.name = prefab.name;
        if (built.editing)
            Freeze(copy);
        copy.transform.SetParent(built.arenaRoot, false);
        copy.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        built.arena.Show(copy);
    }

    /// <summary>Applique le ciel, la lumière et les couleurs.</summary>
    public static void ApplyAmbience(BuiltMap built)
    {
        built.look.Apply(built.data.ambience);
    }

    // Le joueur part de l'objet « départ », sinon du centre de l'arène.
    static void FindStart(BuiltMap built)
    {
        Physics.SyncTransforms();
        built.playerPosition = Vector3.zero;
        built.playerYaw = 0f;

        MapObject start = built.data.objects.Find(o => o.type == ObjectCatalog.PlayerStart);
        if (start != null)
        {
            built.playerPosition = start.position;
            built.playerYaw = start.rotation.y;
        }
        else if (Physics.Raycast(new Vector3(0f, 1.5f, 0f), Vector3.down, out RaycastHit ground, 3f, ~0, QueryTriggerInteraction.Ignore))
        {
            // Une arène faite à la main n'a pas forcément son sol pile à zéro.
            built.playerPosition = ground.point;
        }
    }

    // ---------- Les objets ----------

    /// <summary>Crée un objet. Null si le catalogue ne le connaît pas.</summary>
    public static MapObjectInstance AddObject(BuiltMap built, MapObject data)
    {
        ObjectCatalog catalog = GameAssets.Instance != null ? GameAssets.Instance.catalog : null;
        CatalogEntry entry = catalog != null ? catalog.Find(data.type) : null;
        if (entry == null || entry.prefab == null)
        {
            WarnOnce(entry == null
                ? "Objet inconnu, ignoré : « " + data.type + " »."
                : "L'objet « " + entry.id + " » du catalogue n'a pas de prefab : ignoré.");
            return null;
        }

        GameObject copy = Object.Instantiate(entry.prefab, built.workshop, false);
        copy.name = entry.Label;

        MapObjectInstance instance = copy.AddComponent<MapObjectInstance>();
        instance.data = data;
        instance.entry = entry;

        SetupColliders(copy, entry, built.editing);
        if (built.editing)
            Freeze(copy);
        copy.AddComponent<ObjectPaint>().Setup(built.look, ColorOf(instance));
        ApplySettings(instance);

        // L'objet s'allume ici : ses scripts démarrent à la bonne place, avec les bons réglages.
        Place(copy.transform, entry, data.position, data.rotation, data.scale);
        copy.transform.SetParent(built.objectsRoot, false);
        copy.SetActive(true);

        foreach (MapMarker marker in copy.GetComponentsInChildren<MapMarker>(true))
            marker.Show(built.editing);

        built.objects.Add(instance);
        return instance;
    }

    public static void RemoveObject(BuiltMap built, MapObjectInstance instance)
    {
        if (instance == null)
            return;

        built.objects.Remove(instance);
        // Destroy n'agit qu'en fin d'image : on l'éteint tout de suite pour qu'on ne puisse plus le viser.
        instance.gameObject.SetActive(false);
        Object.Destroy(instance.gameObject);
    }

    /// <summary>Remet un objet en accord avec ses données (position, taille, couleur, réglages).</summary>
    public static void Refresh(BuiltMap built, MapObjectInstance instance)
    {
        if (instance == null || instance.data == null)
            return;

        MapObject data = instance.data;
        Place(instance.transform, instance.entry, data.position, data.rotation, data.scale);
        ObjectPaint paint = instance.GetComponent<ObjectPaint>();
        if (paint != null)
            paint.SetColor(ColorOf(instance));
        ApplySettings(instance);
    }

    /// <summary>
    /// Place un objet (ou son fantôme dans le créateur). La taille et la rotation s'ajoutent à celles du prefab :
    /// taille 1 et rotation 0 = l'objet tel qu'il a été préparé dans Unity.
    /// </summary>
    public static void Place(Transform t, CatalogEntry entry, Vector3 position, Vector3 rotation, Vector3 scale)
    {
        // Une taille nulle casse les collisions et la lumière.
        scale = Vector3.Max(Vector3.one * 0.01f, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));

        t.localPosition = position;
        t.localRotation = Quaternion.Euler(rotation) * entry.prefab.transform.localRotation;
        t.localScale = Vector3.Scale(entry.prefab.transform.localScale, scale);
    }

    static Color? ColorOf(MapObjectInstance instance)
    {
        return instance.entry.tintable ? instance.data.color : null;
    }

    // Un réglage absent du fichier (ou annulé dans le créateur) reprend la valeur du prefab.
    static void ApplySettings(MapObjectInstance instance)
    {
        IMapConfigurable[] targets = instance.GetComponentsInChildren<IMapConfigurable>(true);
        if (targets.Length == 0)
            return;

        IMapConfigurable[] defaults = instance.entry.prefab.GetComponentsInChildren<IMapConfigurable>(true);
        for (int i = 0; i < targets.Length; i++)
        {
            foreach (ObjectSetting setting in targets[i].Settings)
            {
                float value;
                if (instance.data.settings != null && instance.data.settings.TryGetValue(setting.key, out float chosen))
                    value = Mathf.Clamp(chosen, setting.min, setting.max);
                else if (i < defaults.Length)
                    value = defaults[i].GetSetting(setting.key);
                else
                    continue;

                if (!Mathf.Approximately(targets[i].GetSetting(setting.key), value))
                    targets[i].SetSetting(setting.key, value);
            }
        }
    }

    /// <summary>
    /// Copie d'un objet du catalogue faite seulement pour être regardée (fantôme à poser, miniature) :
    /// rien ne bouge, rien ne se touche. Null si l'entrée n'a pas de prefab.
    /// </summary>
    public static GameObject CreatePreview(CatalogEntry entry, Transform parent)
    {
        if (entry == null || entry.prefab == null)
            return null;

        GameObject workshop = new GameObject("Préparation");
        workshop.SetActive(false);
        GameObject copy = Object.Instantiate(entry.prefab, workshop.transform, false);
        copy.name = entry.Label + " (aperçu)";
        Freeze(copy);
        foreach (Collider c in copy.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(c);

        Place(copy.transform, entry, Vector3.zero, Vector3.zero, Vector3.one);
        copy.transform.SetParent(parent, false);
        copy.SetActive(true);
        foreach (MapMarker marker in copy.GetComponentsInChildren<MapMarker>(true))
            marker.Show(true);
        Object.Destroy(workshop);
        return copy;
    }

    // ---------- Collisions ----------

    static void SetupColliders(GameObject copy, CatalogEntry entry, bool editing)
    {
        Collider[] existing = copy.GetComponentsInChildren<Collider>(true);

        switch (entry.collider)
        {
            case CatalogCollider.None:
                RemoveSolid(existing);
                break;

            case CatalogCollider.Box:
                RemoveSolid(existing);
                AddBox(copy);
                break;

            case CatalogCollider.Trunk:
                RemoveSolid(existing);
                AddTrunk(copy);
                break;

            default:
                if (existing.Length == 0 && copy.GetComponentInChildren<MapMarker>(true) == null)
                    AddBox(copy);
                break;
        }

        if (!editing)
            return;

        // Dans le créateur, tout doit pouvoir être cliqué en entier, même l'herbe et le feuillage d'un arbre.
        if (entry.collider == CatalogCollider.None || entry.collider == CatalogCollider.Trunk || copy.GetComponentInChildren<Collider>(true) == null)
            AddBox(copy).isTrigger = true;
    }

    static void RemoveSolid(Collider[] colliders)
    {
        foreach (Collider c in colliders)
        {
            if (!c.isTrigger)
                Object.DestroyImmediate(c);
        }
    }

    static BoxCollider AddBox(GameObject copy)
    {
        Bounds bounds = LocalBounds(copy.transform);
        BoxCollider box = copy.AddComponent<BoxCollider>();
        box.center = bounds.center;
        // Un objet tout plat garde un peu d'épaisseur.
        box.size = Vector3.Max(bounds.size, Vector3.one * 0.02f);
        return box;
    }

    static void AddTrunk(GameObject copy)
    {
        Bounds bounds = LocalBounds(copy.transform);
        float height = bounds.size.y * 0.85f;
        CapsuleCollider trunk = copy.AddComponent<CapsuleCollider>();
        trunk.radius = Mathf.Clamp(Mathf.Min(bounds.size.x, bounds.size.z) * 0.12f, 0.05f, height * 0.25f);
        trunk.height = height;
        // Le tronc part du pivot de l'arbre, pas du milieu de son feuillage.
        trunk.center = new Vector3(0f, bounds.min.y + height * 0.5f, 0f);
    }

    /// <summary>
    /// Boîte qui entoure ce qu'un objet affiche, dans son propre repère (sans sa taille ni sa rotation).
    /// Les faisceaux et les lueurs ne comptent pas.
    /// </summary>
    public static Bounds LocalBounds(Transform root)
    {
        if (TryBounds(root, false, out Bounds bounds) || TryBounds(root, true, out bounds))
            return bounds;
        return new Bounds(Vector3.up * 0.5f, Vector3.one);
    }

    static bool TryBounds(Transform root, bool withLights, out Bounds bounds)
    {
        bounds = new Bounds();
        bool found = false;
        Matrix4x4 toRoot = root.worldToLocalMatrix;

        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            Bounds box;
            if (r is SkinnedMeshRenderer skin)
            {
                box = skin.localBounds;
            }
            else
            {
                MeshFilter filter = r.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                    continue;
                box = filter.sharedMesh.bounds;
            }

            if (!withLights && r.sharedMaterial != null && r.sharedMaterial.renderQueue >= 3000)
                continue;

            Matrix4x4 matrix = toRoot * r.transform.localToWorldMatrix;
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

        return found;
    }

    // ---------- Aides ----------

    // Dans le créateur, rien ne bouge ni n'apparaît : on éteint les scripts du jeu, les animations et la physique.
    static void Freeze(GameObject copy)
    {
        foreach (MonoBehaviour script in copy.GetComponentsInChildren<MonoBehaviour>(true))
        {
            // Null : script manquant sur un vieux prefab. Les scripts des paquets (textes...) ne font qu'afficher.
            if (script != null && script.GetType().Assembly == typeof(MapBuilder).Assembly)
                script.enabled = false;
        }

        foreach (Animator animator in copy.GetComponentsInChildren<Animator>(true))
            animator.enabled = false;
        foreach (AudioSource source in copy.GetComponentsInChildren<AudioSource>(true))
            source.enabled = false;
        foreach (Rigidbody rb in copy.GetComponentsInChildren<Rigidbody>(true))
            rb.isKinematic = true;
        foreach (ParticleSystem particles in copy.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
        }
    }

    static Transform Child(Transform parent, string name)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    static void WarnOnce(string message)
    {
        if (warned.Add(message))
            Debug.LogWarning(message);
    }
}
