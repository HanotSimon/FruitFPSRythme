using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// L'objet qu'on est en train de poser : un hologramme qui suit la souris, vert quand on peut poser, rouge sinon.
/// Clic pour poser (et continuer), molette pour tourner, Page haut et Page bas pour la hauteur.
/// </summary>
public class PlacementGhost
{
    const float TurnStep = 15f;
    const float FineTurnStep = 5f;
    const float Follow = 28f;

    static readonly Color Allowed = NeonStyle.Green;
    static readonly Color Refused = NeonStyle.Danger;

    readonly Transform parent;
    readonly GlowOutline green = new GlowOutline(Allowed, 0.85f, 0.32f, 0f);
    readonly GlowOutline red = new GlowOutline(Refused, 0.85f, 0.32f, 0f);

    CatalogEntry entry;
    GameObject ghost;
    readonly List<Renderer> renderers = new List<Renderer>();
    bool shownValid;
    float yaw;
    float lift;
    float wheelRest;
    bool fresh;
    Vector3 shownPosition;
    Quaternion shownRotation;

    public Aim Aim { get; private set; }
    public bool Visible { get; private set; }
    public CatalogEntry Entry => entry;
    /// <summary>Hauteur ajoutée par Page haut et Page bas.</summary>
    public float Lift => lift;
    public Transform Shape => ghost != null ? ghost.transform : null;

    public PlacementGhost(Transform parent)
    {
        this.parent = parent;
    }

    public void Destroy()
    {
        Clear();
        green.Destroy();
        red.Destroy();
    }

    void Clear()
    {
        if (ghost != null)
            Object.Destroy(ghost);
        ghost = null;
        renderers.Clear();
        entry = null;
        Visible = false;
    }

    void Create(CatalogEntry wanted)
    {
        Clear();
        entry = wanted;
        lift = 0f;
        fresh = true;
        // La rotation choisie est gardée d'un objet à l'autre : on aligne souvent plusieurs choses dans le même sens.

        ghost = MapBuilder.CreatePreview(entry, parent);
        if (ghost == null)
            return;

        foreach (Renderer r in ghost.GetComponentsInChildren<Renderer>())
        {
            if (r.sharedMaterial != null && r.sharedMaterial.renderQueue >= 3000)
                r.enabled = false;
            else
                renderers.Add(r);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        Paint(true);
    }

    void Paint(bool valid)
    {
        shownValid = valid;
        Material material = (valid ? green : red).Material;
        foreach (Renderer r in renderers)
        {
            Material[] all = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < all.Length; i++)
                all[i] = material;
            r.sharedMaterials = all;
        }
    }

    /// <param name="input">Faux quand la souris est sur l'interface ou pilote la caméra.</param>
    public void Tick(Ray ray, bool input)
    {
        CatalogEntry wanted = CreatorSession.Placing;
        if (wanted != entry)
            Create(wanted);
        if (entry == null || ghost == null)
        {
            Visible = false;
            return;
        }

        if (input)
            ReadKeys();

        Aim = PlacementAim.Solve(ray, entry, entry.defaultScale, yaw, lift, PlacementAim.GridStep);
        if (Aim.valid != shownValid)
            Paint(Aim.valid);

        Visible = input;
        if (ghost.activeSelf != Visible)
        {
            ghost.SetActive(Visible);
            fresh = true;
        }

        if (!Visible)
            return;

        // Il glisse vers sa place au lieu de sauter de case en case.
        Quaternion rotation = Quaternion.Euler(Aim.rotation);
        float share = fresh ? 1f : 1f - Mathf.Exp(-Follow * Time.unscaledDeltaTime);
        shownPosition = Vector3.Lerp(shownPosition, Aim.position, share);
        shownRotation = Quaternion.Slerp(shownRotation, rotation, share);
        fresh = false;
        MapBuilder.Place(ghost.transform, entry, shownPosition, shownRotation.eulerAngles, entry.defaultScale);

        if (CreatorInput.Left.wasPressedThisFrame && !CreatorInput.Alt)
            Put();
    }

    void ReadKeys()
    {
        float step = CreatorInput.Shift ? FineTurnStep : TurnStep;

        // Un pavé tactile envoie des miettes de cran : on les additionne.
        wheelRest += CreatorInput.Wheel;
        int clicks = (int)wheelRest;
        if (clicks != 0)
        {
            wheelRest -= clicks;
            Turn(clicks * step);
        }

        if (CreatorInput.Letter("r"))
            Turn(step);

        float rise = Mathf.Max(0.25f, PlacementAim.GridStep > 0f ? CreatorSession.SnapStep : 0.25f);
        if (CreatorInput.Repeat(Key.PageUp))
            Raise(rise);
        else if (CreatorInput.Repeat(Key.PageDown))
            Raise(-rise);
    }

    void Turn(float degrees)
    {
        // On repart toujours d'un multiple du pas.
        yaw = Mathf.Repeat(Mathf.Round((yaw + degrees) / Mathf.Abs(degrees)) * Mathf.Abs(degrees), 360f);
        Sfx.Play(SoundId.CreatorMove, 0.6f);
    }

    void Raise(float height)
    {
        lift = Mathf.Clamp(lift + height, -10f, 60f);
        Sfx.Play(SoundId.CreatorMove, 0.6f);
    }

    void Put()
    {
        if (!Aim.valid)
        {
            Sfx.Play(SoundId.UiError, 0.7f);
            return;
        }

        CatalogEntry placing = entry;
        MapObject placed = CreatorSession.Place(placing, PlacementAim.Clean(Aim.position), Aim.rotation, placing.defaultScale);
        CreatorView.Pop(placed);

        Vector3 up = Aim.onWall ? Quaternion.Euler(Aim.rotation) * Vector3.up : Vector3.up;
        Vector3 size = ScenePicker.SizeOf(placing, placing.defaultScale);
        float radius = Mathf.Clamp(Mathf.Max(size.x, size.z) * 0.5f, 0.6f, 10f);
        Fx.Ring(Aim.position + up * 0.08f, up, Allowed, radius * 0.7f, radius * 1.7f, 0.4f);
        Sfx.Play(SoundId.CreatorPlace, 1f, Random.Range(0.96f, 1.05f));
    }

    /// <summary>Ligne de repère jusqu'au sol, ombre et direction de l'objet.</summary>
    public void Draw(LinePainter world, LinePainter top)
    {
        if (!Visible)
            return;

        Color color = shownValid ? Allowed : Refused;
        Vector3 size = ScenePicker.SizeOf(entry, entry.defaultScale);
        top.Box(ghost.transform.localToWorldMatrix, ScenePicker.BoxOf(entry), NeonStyle.Fade(color, 0.55f), 1.5f);

        if (Aim.onWall)
            return;

        // L'ombre et la verticale donnent la hauteur d'un coup d'œil.
        Vector3 below = new Vector3(shownPosition.x, Aim.surface.y, shownPosition.z);
        if (Mathf.Abs(shownPosition.y - below.y) > 0.05f)
        {
            top.Dashed(below, shownPosition, NeonStyle.Fade(color, 0.9f), 2f, 0.25f);
            world.Circle(below + Vector3.up * 0.04f, Vector3.up, Mathf.Clamp(Mathf.Max(size.x, size.z) * 0.35f, 0.4f, 6f), NeonStyle.Fade(color, 0.7f), 2f, 32);
        }

        world.Disc(below + Vector3.up * 0.03f, Vector3.up, Mathf.Clamp(Mathf.Max(size.x, size.z) * 0.6f, 0.5f, 12f), new Color(0f, 0f, 0f, 0.35f));
    }
}
