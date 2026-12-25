using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// La caméra du créateur : clic droit pour regarder et voler, molette pour avancer vers la souris,
/// clic molette pour glisser, Alt + clic pour tourner autour d'un point. Elle ne passe jamais sous le sol
/// et ne peut pas se perdre loin de l'arène.
/// </summary>
public class CreatorCamera
{
    const float FlySpeed = 22f;
    const float FastFactor = 3f;
    const float LookSpeed = 0.13f;          // degrés par pixel
    const float Smoothing = 16f;
    const float TravelSmoothing = 6f;       // plus doux quand elle se déplace toute seule (cadrer, vue de dessus)
    const float ClickSeconds = 0.25f;       // clic droit plus court que ça : ce n'était pas pour regarder

    readonly Camera view;
    readonly Transform eye;

    // Où elle va ; la vraie caméra la rejoint en douceur.
    Vector3 position;
    float yaw, pitch;
    float shownYaw, shownPitch;
    bool travelling;

    enum Move { None, Look, Pan, Orbit }
    Move move;
    float pressTime;
    float dragged;
    Vector2 pressPointer;
    Vector3 pivot;
    float pivotDistance;

    bool hasReturnView;
    Vector3 returnPosition;
    float returnYaw, returnPitch;

    /// <summary>La souris pilote la caméra : elle ne sert à rien d'autre.</summary>
    public bool Busy => move != Move.None;

    /// <summary>Vue de dessus en cours.</summary>
    public bool IsTopView => pitch > 85f;

    /// <summary>Le clic droit vient d'être relâché sans avoir bougé (« arrêter de poser »).</summary>
    public bool QuickRightClick { get; private set; }

    public CreatorCamera(Camera view)
    {
        this.view = view;
        eye = view.transform;
    }

    public Ray PointerRay => view.ScreenPointToRay(CreatorInput.Pointer);

    // ---------- À chaque image ----------

    /// <param name="input">Faux quand une fenêtre est ouverte : la caméra finit juste son mouvement.</param>
    /// <param name="overUI">La souris est sur un panneau : on ne commence rien.</param>
    /// <param name="wheelZooms">Faux pendant la pose : la molette tourne l'objet.</param>
    public void Tick(bool input, bool overUI, bool wheelZooms)
    {
        QuickRightClick = false;

        // Première arrivée, ou autre map ouverte : belle vue d'ensemble. Au retour d'un test : la vue d'avant.
        if (!CreatorSession.HasCamera)
            ShowArena(true);
        else if (position == Vector3.zero && yaw == 0f && pitch == 0f)
            Jump(CreatorSession.CameraPosition, CreatorSession.CameraYaw, CreatorSession.CameraPitch);

        if (input)
        {
            if (move == Move.None && !overUI)
                Begin();
            if (move != Move.None)
                Continue();
            if (wheelZooms && !overUI && move != Move.Pan)
                Zoom(CreatorInput.Wheel);
        }
        else if (move != Move.None)
        {
            Stop();
        }

        Limit();
        Follow();

        CreatorSession.HasCamera = true;
        CreatorSession.CameraPosition = position;
        CreatorSession.CameraYaw = yaw;
        CreatorSession.CameraPitch = pitch;
    }

    void Begin()
    {
        if (CreatorInput.Right.wasPressedThisFrame)
            move = Move.Look;
        else if (CreatorInput.Middle.wasPressedThisFrame)
            move = Move.Pan;
        else if (CreatorInput.Left.wasPressedThisFrame && CreatorInput.Alt)
            move = Move.Orbit;
        else
            return;

        travelling = false;
        hasReturnView = false;
        pressTime = Time.unscaledTime;
        pressPointer = CreatorInput.Pointer;
        dragged = 0f;

        pivot = PointUnder(PointerRay);
        pivotDistance = Vector3.Distance(position, pivot);
    }

    void Continue()
    {
        bool held = move == Move.Look ? CreatorInput.Right.isPressed
            : move == Move.Pan ? CreatorInput.Middle.isPressed
            : CreatorInput.Left.isPressed;
        if (!held)
        {
            if (move == Move.Look && dragged < 5f && Time.unscaledTime - pressTime < ClickSeconds)
                QuickRightClick = true;
            Stop();
            return;
        }

        Vector2 delta = CreatorInput.Delta;
        dragged += delta.magnitude;

        switch (move)
        {
            case Move.Look:
                Look(delta);
                Fly();
                break;

            case Move.Pan:
                float perPixel = 2f * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * Mathf.Clamp(pivotDistance, 3f, 250f) / Screen.height;
                position -= (Rotation * Vector3.right * delta.x + Rotation * Vector3.up * delta.y) * perPixel;
                break;

            case Move.Orbit:
                // On garde l'écart entre la vue et le point visé : l'image ne saute pas au départ.
                Vector3 offset = Quaternion.Inverse(Rotation) * (position - pivot);
                yaw += delta.x * LookSpeed * 1.6f;
                pitch = Mathf.Clamp(pitch - delta.y * LookSpeed * 1.6f, 4f, 89f);
                position = pivot + Rotation * offset;
                break;
        }
    }

    void Look(Vector2 delta)
    {
        // Le curseur ne disparaît qu'une fois qu'on tourne vraiment la tête.
        if (dragged >= 5f && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (dragged < 5f)
            return;
        yaw += delta.x * LookSpeed;
        pitch = Mathf.Clamp(pitch - delta.y * LookSpeed, -80f, 89f);
    }

    void Fly()
    {
        Vector3 way = Vector3.zero;
        if (CreatorInput.Held(Key.W)) way += Vector3.forward;
        if (CreatorInput.Held(Key.S)) way += Vector3.back;
        if (CreatorInput.Held(Key.A)) way += Vector3.left;
        if (CreatorInput.Held(Key.D)) way += Vector3.right;
        float up = 0f;
        if (CreatorInput.Held(Key.E) || CreatorInput.Held(Key.Space)) up += 1f;
        if (CreatorInput.Held(Key.Q) || CreatorInput.Held(Key.LeftCtrl)) up -= 1f;
        if (way == Vector3.zero && up == 0f)
            return;

        // Voler compte comme un vrai mouvement : relâcher le clic droit n'arrêtera pas la pose en cours.
        dragged += 10f;
        // Plus on est haut, plus on va vite : traverser une grande arène reste rapide.
        float speed = FlySpeed * Mathf.Clamp(position.y / 15f, 0.7f, 2.5f) * (CreatorInput.Shift ? FastFactor : 1f);
        position += (Rotation * way.normalized + Vector3.up * up) * (speed * DeltaTime);
    }

    void Zoom(float wheel)
    {
        if (Mathf.Abs(wheel) < 0.01f)
            return;

        travelling = false;
        hasReturnView = false;
        Ray ray = move == Move.Look ? new Ray(position, Rotation * Vector3.forward) : PointerRay;
        float distance = Mathf.Clamp(Vector3.Distance(position, PointUnder(ray)), 4f, 200f);
        // Un pas proportionnel à la distance : précis de près, rapide de loin.
        float step = wheel > 0f ? distance * (1f - Mathf.Pow(0.84f, wheel)) : -distance * (Mathf.Pow(1.19f, -wheel) - 1f);
        position += ray.direction * step;
    }

    void Stop()
    {
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.None;
            // Windows replace la souris au centre : on la remet où elle était.
            if (Mouse.current != null)
                Mouse.current.WarpCursorPosition(pressPointer);
        }

        Cursor.visible = true;
        move = Move.None;
    }

    /// <summary>La scène se ferme : on rend le curseur.</summary>
    public void Release()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        move = Move.None;
    }

    // ---------- Cadrer ----------

    /// <summary>Vue plongeante de trois quarts sur toute l'arène.</summary>
    public void ShowArena(bool immediately = false)
    {
        Bounds arena = ArenaShapes.Bounds(CreatorSession.Map.arena);
        Vector3 center = new Vector3(arena.center.x, GroundHeight, arena.center.z);
        float radius = Mathf.Max(arena.extents.x, arena.extents.z);
        Frame(center, radius * 1.2f, 32f, 44f, immediately);
    }

    /// <summary>Cadre la sélection, ou toute l'arène si rien n'est sélectionné.</summary>
    public void Focus(List<MapObject> objects)
    {
        if (!ScenePicker.WorldBox(objects, out Bounds box))
        {
            ShowArena();
            return;
        }

        float angle = IsTopView ? 90f : Mathf.Clamp(pitch, 15f, 60f);
        Frame(box.center, Mathf.Max(3f, box.extents.magnitude * 1.35f), yaw, angle, false);
    }

    /// <summary>Vue de dessus, et retour à la vue d'avant au second appui.</summary>
    public void ToggleTopView()
    {
        if (IsTopView && hasReturnView)
        {
            hasReturnView = false;
            Travel(returnPosition, returnYaw, returnPitch);
            return;
        }

        if (IsTopView)
        {
            ShowArena();
            return;
        }

        Vector3 savedPosition = position;
        float savedYaw = yaw, savedPitch = pitch;
        Bounds arena = ArenaShapes.Bounds(CreatorSession.Map.arena);
        // La map reste orientée comme on la regardait, au quart de tour près.
        Frame(new Vector3(arena.center.x, GroundHeight, arena.center.z), Mathf.Max(arena.extents.x, arena.extents.z) * 1.12f,
            Mathf.Round(yaw / 90f) * 90f, 90f, false);
        hasReturnView = true;
        returnPosition = savedPosition;
        returnYaw = savedYaw;
        returnPitch = savedPitch;
    }

    void Frame(Vector3 center, float radius, float wantedYaw, float wantedPitch, bool immediately)
    {
        hasReturnView = false;
        float distance = radius / Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
        Vector3 from = center - Quaternion.Euler(wantedPitch, wantedYaw, 0f) * Vector3.forward * distance;
        if (immediately)
            Jump(from, wantedYaw, wantedPitch);
        else
            Travel(from, wantedYaw, wantedPitch);
    }

    void Travel(Vector3 to, float wantedYaw, float wantedPitch)
    {
        position = to;
        // Le plus court chemin : jamais un tour complet sur soi-même.
        yaw = shownYaw + Mathf.DeltaAngle(shownYaw, wantedYaw);
        pitch = wantedPitch;
        travelling = true;
    }

    /// <summary>Va tout de suite à cet endroit, sans mouvement.</summary>
    public void Jump(Vector3 to, float newYaw, float newPitch)
    {
        position = to;
        yaw = shownYaw = newYaw;
        pitch = shownPitch = newPitch;
        travelling = false;
        Limit();
        eye.SetPositionAndRotation(position, Quaternion.Euler(shownPitch, shownYaw, 0f));
    }

    // ---------- Aides ----------

    Quaternion Rotation => Quaternion.Euler(pitch, yaw, 0f);
    static float DeltaTime => Mathf.Min(Time.unscaledDeltaTime, 0.05f);

    void Follow()
    {
        float share = 1f - Mathf.Exp(-(travelling ? TravelSmoothing : Smoothing) * DeltaTime);
        shownYaw = Mathf.Lerp(shownYaw, yaw, share);
        shownPitch = Mathf.Lerp(shownPitch, pitch, share);
        eye.SetPositionAndRotation(Vector3.Lerp(eye.position, position, share), Quaternion.Euler(shownPitch, shownYaw, 0f));
    }

    void Limit()
    {
        Bounds arena = ArenaShapes.Bounds(CreatorSession.Map.arena);
        float size = Mathf.Max(arena.size.x, arena.size.z);
        float margin = size * 1.3f + 30f;
        position.x = Mathf.Clamp(position.x, arena.center.x - margin, arena.center.x + margin);
        position.z = Mathf.Clamp(position.z, arena.center.z - margin, arena.center.z + margin);
        position.y = Mathf.Clamp(position.y, GroundHeight + 0.6f, GroundHeight + size * 1.8f + 60f);
    }

    // Le point visé, ou à défaut le sol, ou à défaut un point devant.
    static Vector3 PointUnder(Ray ray)
    {
        if (ScenePicker.Surface(ray, null, out RaycastHit hit))
            return hit.point;
        if (ray.direction.y < -0.03f)
        {
            float distance = (GroundHeight - ray.origin.y) / ray.direction.y;
            if (distance > 0f && distance < 400f)
                return ray.GetPoint(distance);
        }

        return ray.GetPoint(40f);
    }

    static BuiltMap measuredWorld;
    static string measuredPrefab;
    static float ground;

    /// <summary>Hauteur du sol : 0, sauf pour une arène faite dans Unity.</summary>
    public static float GroundHeight
    {
        get
        {
            ArenaSettings arena = CreatorSession.Map.arena;
            if (arena.shape != ArenaShape.Project)
                return 0f;

            BuiltMap world = CreatorSession.World;
            if (world == null || (measuredWorld == world && measuredPrefab == arena.prefab))
                return ground;

            measuredWorld = world;
            measuredPrefab = arena.prefab;
            ground = 0f;
            Physics.SyncTransforms();
            Vector3 center = ArenaShapes.Bounds(arena).center;
            float best = float.MaxValue;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(center.x, 60f, center.z), Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore))
            {
                // Un pont ou une plateforme au milieu n'est pas le sol : on garde la surface la plus proche de zéro.
                if (hit.transform.IsChildOf(world.arenaRoot) && Mathf.Abs(hit.point.y) < best)
                {
                    best = Mathf.Abs(hit.point.y);
                    ground = hit.point.y;
                }
            }

            return ground;
        }
    }
}
