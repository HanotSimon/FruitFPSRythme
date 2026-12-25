using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// La souris directement sur les objets : cliquer pour sélectionner, attraper et glisser au sol,
/// ou tirer un rectangle dans le vide pour en prendre plusieurs.
/// </summary>
public class ObjectDrag
{
    const float Threshold = 6f;         // px de référence avant qu'un clic devienne un glissement

    enum State { None, Pressed, Moving, Marquee }

    readonly Camera view;
    readonly StringBuilder text = new StringBuilder();
    State state;
    Vector2 pressPointer;
    MapObjectInstance pressed;
    bool additive;
    bool wasSelected;
    Vector3 grabPoint;
    SelectionEdit edit;
    Vector3 applied;
    Vector3 appliedTurn;

    /// <summary>L'objet sous la souris (null quand on fait autre chose).</summary>
    public MapObjectInstance Hovered { get; private set; }
    public bool Busy => state != State.None;
    public bool Moving => state == State.Moving;
    public string Value { get; private set; }

    /// <summary>Le rectangle de sélection en cours, en pixels.</summary>
    public Rect? Marquee { get; private set; }

    public ObjectDrag(Camera view)
    {
        this.view = view;
    }

    public void Hover(Ray ray, bool allowed)
    {
        if (state == State.None)
            Hovered = allowed ? ScenePicker.ObjectAt(ray) : null;
    }

    public void Press(Ray ray, Vector2 pointer)
    {
        pressPointer = pointer;
        pressed = ScenePicker.ObjectAt(ray);
        additive = CreatorInput.Shift || CreatorInput.Ctrl;
        state = State.Pressed;
        Value = null;

        if (pressed == null)
            return;

        wasSelected = CreatorSession.IsSelected(pressed.data);
        // Un objet pas encore sélectionné l'est tout de suite : on peut le glisser dans le même geste.
        if (!wasSelected)
        {
            CreatorSession.Select(pressed.data, additive);
            Sfx.Play(SoundId.UiHover, 0.8f);
        }

        grabPoint = PointOn(pressed, ray);
    }

    // Le point attrapé, sur la boîte de l'objet : il restera sous la souris.
    static Vector3 PointOn(MapObjectInstance instance, Ray ray)
    {
        Bounds box = ScenePicker.WorldBox(instance);
        return box.IntersectRay(ray, out float distance) && distance > 0f ? ray.GetPoint(distance) : instance.transform.position;
    }

    public void Drag(Ray ray, Vector2 pointer)
    {
        if (state == State.Pressed && Vector2.Distance(pointer, pressPointer) > Threshold * NeonUI.ScreenScale)
        {
            if (pressed == null)
            {
                state = State.Marquee;
            }
            else if (CreatorSession.IsSelected(pressed.data))
            {
                state = State.Moving;
                edit = new SelectionEdit("Déplacer");
                applied = Vector3.zero;
                appliedTurn = edit.Single ? edit.items[0].rotation : Vector3.zero;
            }
        }

        if (state == State.Marquee)
        {
            Vector2 min = Vector2.Min(pressPointer, pointer), max = Vector2.Max(pressPointer, pointer);
            Marquee = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        else if (state == State.Moving)
        {
            Move(ray);
            edit.KeepAlive();
        }
    }

    void Move(Ray ray)
    {
        float step = PlacementAim.GridStep;

        // Un panneau mural glisse sur les murs, et passe d'un mur à l'autre.
        if (edit.Single && PlacementAim.IsForWalls(edit.items[0].entry))
        {
            SelectionEdit.Item item = edit.items[0];
            MapObjectInstance self = CreatorSession.InstanceOf(CreatorSession.Find(item.uid));
            Aim aim = PlacementAim.Solve(ray, item.entry, item.scale, SpinOf(item), 0f, step, self);
            if (aim.valid && aim.onWall)
            {
                Apply(aim.position - item.position, aim.rotation, step);
                return;
            }
        }

        if (!new Plane(Vector3.up, grabPoint).Raycast(ray, out float enter) || enter > 800f)
            return;

        Vector3 delta = PlacementAim.KeepNear(ray.GetPoint(enter)) - grabPoint;
        delta.y = 0f;
        Apply(TransformHandles.SnapMove(edit, delta, step, 0b101), edit.Single ? edit.items[0].rotation : Vector3.zero, step);
    }

    void Apply(Vector3 delta, Vector3 rotation, float step)
    {
        if ((delta - applied).sqrMagnitude > 1e-8f || (rotation - appliedTurn).sqrMagnitude > 1e-4f)
        {
            applied = delta;
            appliedTurn = rotation;
            edit.Apply((o, item) =>
            {
                o.position = item.position + delta;
                if (edit.Single)
                    o.rotation = rotation;
            });
            if (step > 0f)
                Sfx.Play(SoundId.CreatorMove, 0.5f);
        }

        Value = TransformHandles.MoveText(text, delta);
    }

    // De combien le panneau est tourné sur son mur.
    static float SpinOf(SelectionEdit.Item item)
    {
        Quaternion rotation = Quaternion.Euler(item.rotation);
        Vector3 normal = rotation * Vector3.up;
        normal.y = 0f;
        if (normal.sqrMagnitude < 0.01f)
            return 0f;
        Quaternion flat = Quaternion.LookRotation(normal) * Quaternion.Euler(item.entry.defaultRotation);
        return (Quaternion.Inverse(flat) * rotation).eulerAngles.y;
    }

    public void Release()
    {
        switch (state)
        {
            case State.Pressed when pressed == null:
                if (!additive)
                    CreatorSession.SelectNone();
                break;

            // Clic sans glisser sur un objet déjà sélectionné : on ne garde que lui, ou on le retire du groupe.
            case State.Pressed when wasSelected && (additive || CreatorSession.Selection.Count > 1):
                CreatorSession.Select(pressed.data, additive);
                break;

            case State.Marquee:
                SelectInside(Marquee ?? default);
                break;

            case State.Moving:
                edit.Finish();
                break;
        }

        Forget();
    }

    /// <summary>Échap : tout revient comme avant le geste.</summary>
    public void Cancel()
    {
        if (state == State.Moving)
            edit.Cancel();
        Forget();
    }

    void Forget()
    {
        state = State.None;
        edit = null;
        pressed = null;
        Marquee = null;
        Value = null;
    }

    void SelectInside(Rect pixels)
    {
        List<MapObject> inside = new List<MapObject>();
        foreach (MapObjectInstance instance in CreatorSession.World.objects)
        {
            if (instance == null)
                continue;
            Vector3 center = view.WorldToScreenPoint(ScenePicker.WorldBox(instance).center);
            if (center.z > 0f && pixels.Contains(center))
                inside.Add(instance.data);
        }

        CreatorSession.SelectMany(inside, additive);
        if (inside.Count > 0)
            Sfx.Play(SoundId.UiClick, 0.7f);
    }
}
