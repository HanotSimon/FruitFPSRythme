using System.Collections.Generic;
using UnityEngine;

/// <summary>Où et comment poser un objet, d'après ce que vise la souris.</summary>
public struct Aim
{
    public Vector3 position;
    public Vector3 rotation;
    /// <summary>La surface visée, sous l'objet ou derrière lui.</summary>
    public Vector3 surface;
    /// <summary>L'objet est accroché à un mur.</summary>
    public bool onWall;
    /// <summary>Faux : trop loin de l'arène.</summary>
    public bool valid;
}

/// <summary>
/// Pose un objet sur ce qu'on vise : à plat sur le sol et les plateformes, dans le sens de la pente pour les dalles
/// de vitesse, contre le mur pour les panneaux. Et aligne sur la grille.
/// </summary>
public static class PlacementAim
{
    /// <summary>Jusqu'où on peut poser autour de l'arène, en mètres.</summary>
    const float Margin = 25f;
    const float MaxHeight = 80f;

    /// <summary>Un objet glissé vers l'horizon s'arrête un peu après le bord de l'arène.</summary>
    public static Vector3 KeepNear(Vector3 p)
    {
        Bounds arena = ArenaShapes.Bounds(CreatorSession.Map.arena);
        p.x = Mathf.Clamp(p.x, arena.min.x - Margin, arena.max.x + Margin);
        p.z = Mathf.Clamp(p.z, arena.min.z - Margin, arena.max.z + Margin);
        return p;
    }

    static readonly Dictionary<CatalogEntry, bool> wallEntries = new Dictionary<CatalogEntry, bool>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        wallEntries.Clear();
    }

    /// <summary>Un objet fait pour être accroché à un mur.</summary>
    public static bool IsForWalls(CatalogEntry entry)
    {
        if (!wallEntries.TryGetValue(entry, out bool wall))
        {
            wall = entry.prefab != null && entry.prefab.GetComponentInChildren<WallBoost>(true) != null;
            wallEntries[entry] = wall;
        }

        return wall;
    }

    // Une dalle couchée dans la pente a plus de sens qu'une dalle qui la traverse.
    static bool LiesOnSlopes(CatalogEntry entry)
    {
        return entry.id == ObjectCatalog.SpeedFloor || entry.id == ObjectCatalog.JumpPad;
    }

    /// <param name="yaw">Rotation choisie par le joueur, en degrés.</param>
    /// <param name="lift">Hauteur ajoutée (Page haut, Page bas).</param>
    /// <param name="step">Pas de la grille, 0 pour poser librement.</param>
    /// <param name="ignored">Objet qu'on est en train de déplacer.</param>
    public static Aim Solve(Ray ray, CatalogEntry entry, Vector3 scale, float yaw, float lift, float step, MapObjectInstance ignored = null)
    {
        Aim aim = new Aim { valid = true };
        float ground = CreatorCamera.GroundHeight;
        Vector3 normal = Vector3.up;

        if (ScenePicker.Surface(ray, ignored, out RaycastHit hit))
        {
            aim.surface = hit.point;
            normal = Vector3.Dot(hit.normal, ray.direction) > 0f ? -hit.normal : hit.normal;
        }
        else if (ray.direction.y < -0.02f && ray.origin.y > ground)
        {
            // Au-dessus du vide : on pose à hauteur du sol (une île de plus, un pont...).
            aim.surface = ray.GetPoint((ground - ray.origin.y) / ray.direction.y);
        }
        else
        {
            aim.surface = ray.GetPoint(60f);
            aim.valid = false;
        }

        if (normal.y < 0.5f && normal.y > -0.5f)
            AgainstWall(ref aim, entry, scale, normal, yaw, lift, step);
        else
            OnGround(ref aim, entry, normal.y < 0f ? Vector3.up : normal, yaw, lift, step);

        Bounds arena = ArenaShapes.Bounds(CreatorSession.Map.arena);
        arena.Expand(new Vector3(Margin * 2f, 0f, Margin * 2f));
        Vector3 p = aim.position;
        if (p.x < arena.min.x || p.x > arena.max.x || p.z < arena.min.z || p.z > arena.max.z || p.y < ground - 20f || p.y > ground + MaxHeight)
            aim.valid = false;

        aim.rotation = CleanAngles(aim.rotation);
        return aim;
    }

    static void OnGround(ref Aim aim, CatalogEntry entry, Vector3 normal, float yaw, float lift, float step)
    {
        Vector3 p = SnapFlat(aim.surface, step);
        // Sur une pente, l'alignement sur la grille ne doit pas enfoncer l'objet : on suit le plan visé.
        if (normal.y < 0.999f)
            p.y = aim.surface.y - ((p.x - aim.surface.x) * normal.x + (p.z - aim.surface.z) * normal.z) / normal.y;

        aim.position = p + Vector3.up * (entry.defaultHeight + lift);
        Quaternion turn = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(entry.defaultRotation);
        if (LiesOnSlopes(entry) && lift == 0f && normal.y < 0.999f)
            turn = Quaternion.FromToRotation(Vector3.up, normal) * turn;
        aim.rotation = turn.eulerAngles;
        aim.surface = new Vector3(p.x, p.y, p.z);
    }

    static void AgainstWall(ref Aim aim, CatalogEntry entry, Vector3 scale, Vector3 normal, float yaw, float lift, float step)
    {
        Vector3 along = Vector3.Cross(Vector3.up, normal).normalized;
        Vector3 p = aim.surface;

        // On glisse le long du mur, par pas de grille.
        if (step > 0f)
        {
            float s = Vector3.Dot(p, along);
            p += along * (Mathf.Round(s / step) * step - s);
        }

        if (IsForWalls(entry))
        {
            float height = step > 0f ? Mathf.Round((p.y - 0.8f) / Half(step)) * Half(step) + 0.8f : p.y;
            height = Mathf.Max(height + lift, CreatorCamera.GroundHeight + 0.3f);
            // Mur penché : monter, c'est aussi suivre la pente.
            Vector3 up = Vector3.Cross(normal, along).normalized;
            p += up * ((height - p.y) / Mathf.Max(0.2f, up.y));

            // Le panneau est couché contre le mur : son « haut » sort du mur, et Molette le fait tourner sur place.
            aim.position = p;
            aim.rotation = (Quaternion.LookRotation(normal, Vector3.up) * Quaternion.Euler(entry.defaultRotation) * Quaternion.Euler(0f, yaw, 0f)).eulerAngles;
            aim.onWall = true;
            return;
        }

        // Tout le reste se range devant le mur, sans rentrer dedans.
        Vector3 flat = new Vector3(normal.x, 0f, normal.z).normalized;
        Quaternion turn = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(entry.defaultRotation);
        Vector3 half = ScenePicker.SizeOf(entry, scale) * 0.5f;
        Vector3 side = Quaternion.Inverse(turn) * flat;
        float depth = Mathf.Abs(side.x) * half.x + Mathf.Abs(side.y) * half.y + Mathf.Abs(side.z) * half.z;
        p += flat * (depth + 0.02f);

        if (entry.stretchable)
        {
            // Une plateforme peut s'accrocher en hauteur.
            if (step > 0f)
                p.y = Mathf.Round(p.y / step) * step;
        }
        else if (Physics.Raycast(p + Vector3.up * 0.1f, Vector3.down, out RaycastHit below, 200f, ~0, QueryTriggerInteraction.Ignore))
        {
            p.y = below.point.y;
        }
        else
        {
            p.y = CreatorCamera.GroundHeight;
        }

        aim.surface = p;
        aim.position = p + Vector3.up * (entry.defaultHeight + lift);
        aim.rotation = turn.eulerAngles;
    }

    static float Half(float step)
    {
        return Mathf.Min(step, 1f);
    }

    // ---------- Grille ----------

    /// <summary>Le pas de grille actif : 0 si l'aimantation est coupée. Ctrl l'inverse tant qu'on appuie.</summary>
    public static float GridStep
    {
        get
        {
            bool on = CreatorSession.Snap != (CreatorInput.Ready && CreatorInput.Ctrl);
            return on ? CreatorSession.SnapStep : 0f;
        }
    }

    public static float Snap(float value, float step)
    {
        return step > 0f ? Mathf.Round(value / step) * step : value;
    }

    public static Vector3 SnapFlat(Vector3 p, float step)
    {
        return new Vector3(Snap(p.x, step), p.y, Snap(p.z, step));
    }

    /// <summary>Angles entre -180 et 180, arrondis : le fichier et les champs restent propres.</summary>
    public static Vector3 CleanAngles(Vector3 euler)
    {
        for (int i = 0; i < 3; i++)
            euler[i] = Mathf.Round(Mathf.DeltaAngle(0f, euler[i]) * 100f) / 100f;
        return euler;
    }

    /// <summary>Au millimètre : pas de 2,9999998 dans les champs ni dans le fichier.</summary>
    public static Vector3 Clean(Vector3 p)
    {
        for (int i = 0; i < 3; i++)
            p[i] = Mathf.Round(p[i] * 1000f) / 1000f;
        return p;
    }
}
