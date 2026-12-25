using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Les raccourcis clavier du créateur : copier, annuler, supprimer, pousser... Ils passent tous par <see cref="CreatorSession"/>.</summary>
public class CreatorShortcuts
{
    // Statique : ce qu'on a copié se colle encore au retour d'un test, ou dans une autre map.
    static readonly List<MapObject> clipboard = new List<MapObject>();

    readonly CreatorCamera camera;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        clipboard.Clear();
    }

    public CreatorShortcuts(CreatorCamera camera)
    {
        this.camera = camera;
    }

    /// <param name="pointerInScene">La souris vise la scène : on colle là où elle est.</param>
    public void Tick(bool pointerInScene)
    {
        if (CreatorInput.Ctrl)
        {
            WithCtrl(pointerInScene);
            return;
        }

        if (CreatorInput.Down(Key.Delete) || CreatorInput.Down(Key.Backspace))
            Delete();

        if (CreatorSession.Placing == null)
        {
            if (CreatorInput.Down(Key.Digit1) || CreatorInput.Down(Key.Numpad1) || CreatorInput.Letter("g"))
                SetTool(CreatorTool.Move);
            else if (CreatorInput.Down(Key.Digit2) || CreatorInput.Down(Key.Numpad2) || CreatorInput.Letter("r"))
                SetTool(CreatorTool.Rotate);
            else if (CreatorInput.Down(Key.Digit3) || CreatorInput.Down(Key.Numpad3) || CreatorInput.Letter("s"))
                SetTool(CreatorTool.Scale);

            Nudge();
        }

        if (CreatorInput.Letter("f"))
            camera.Focus(CreatorSession.SelectedObjects());
        else if (CreatorInput.Down(Key.Digit5) || CreatorInput.Down(Key.Numpad5))
            camera.ToggleTopView();
    }

    void WithCtrl(bool pointerInScene)
    {
        if (CreatorInput.Letter("z"))
        {
            if (CreatorInput.Shift) Redo();
            else Undo();
        }
        else if (CreatorInput.Letter("y"))
        {
            Redo();
        }
        else if (CreatorInput.Letter("d"))
        {
            Duplicate();
        }
        else if (CreatorInput.Letter("c"))
        {
            Copy();
        }
        else if (CreatorInput.Letter("v"))
        {
            Paste(pointerInScene ? camera.PointerRay : (Ray?)null);
        }
        else if (CreatorInput.Letter("a"))
        {
            CreatorSession.Placing = null;
            CreatorSession.SelectAll();
        }
        else if (CreatorInput.Letter("s"))
        {
            Save();
        }
    }

    static void SetTool(CreatorTool tool)
    {
        if (CreatorSession.Tool == tool)
            return;
        CreatorSession.Tool = tool;
        Sfx.Play(SoundId.UiHover, 0.8f);
    }

    // ---------- Actions ----------

    static void Undo()
    {
        if (!CreatorSession.CanUndo)
            return;
        CreatorSession.Undo();
        Sfx.Play(SoundId.CreatorUndo);
    }

    static void Redo()
    {
        if (!CreatorSession.CanRedo)
            return;
        CreatorSession.Redo();
        Sfx.Play(SoundId.CreatorUndo, 1f, 1.15f);
    }

    static void Save()
    {
        string error = CreatorSession.Save();
        if (error == null)
            Toast.Success("Map enregistrée");
        else
            Toast.Error(error);
    }

    static void Delete()
    {
        if (CreatorSession.Selection.Count == 0)
            return;

        List<MapObject> objects = CreatorSession.SelectedObjects();
        for (int i = 0; i < objects.Count && i < 8; i++)
        {
            MapObjectInstance instance = CreatorSession.InstanceOf(objects[i]);
            if (instance != null)
                Fx.Sparks(ScenePicker.WorldBox(instance).center, Vector3.up, NeonStyle.Danger, 10, 7f);
        }

        CreatorSession.DeleteSelection();
        Sfx.Play(SoundId.CreatorDelete);
    }

    /// <summary>Copie la sélection juste à côté, prête à être glissée.</summary>
    void Duplicate()
    {
        List<MapObject> objects = CreatorSession.SelectedObjects();
        if (!ScenePicker.WorldBox(objects, out Bounds box))
            return;

        // À côté, vers la droite de l'écran, bord à bord : dupliquer plusieurs fois aligne une rangée.
        Vector3 right = RightAxis();
        float width = Mathf.Abs(Vector3.Dot(box.size, right));
        float step = CreatorSession.Snap ? CreatorSession.SnapStep : 0.5f;
        Vector3 offset = right * Mathf.Max(step, Mathf.Ceil(width / step - 0.01f) * step);

        ArenaSettings arena = CreatorSession.Map.arena;
        if (!ArenaShapes.Contains(arena, box.center + offset) && ArenaShapes.Contains(arena, box.center - offset))
            offset = -offset;

        int before = CreatorSession.Map.objects.Count;
        CreatorSession.DuplicateSelection(offset);
        if (CreatorSession.Map.objects.Count == before)
        {
            Toast.Info("Il ne peut y en avoir qu'un dans la map");
            return;
        }

        foreach (MapObject o in CreatorSession.SelectedObjects())
            CreatorView.Pop(o);
        Sfx.Play(SoundId.CreatorPlace);
    }

    static void Copy()
    {
        List<MapObject> objects = CreatorSession.SelectedObjects();
        if (objects.Count == 0)
            return;

        clipboard.Clear();
        foreach (MapObject o in objects)
            clipboard.Add(JsonFiles.Clone(o));
        Sfx.Play(SoundId.UiClick, 0.7f);
    }

    static void Paste(Ray? ray)
    {
        List<MapObject> copies = new List<MapObject>();
        foreach (MapObject o in clipboard)
        {
            CatalogEntry entry = CreatorSession.EntryOf(o);
            if (entry != null && (entry.maxCount == 0 || CreatorSession.CountOf(o.type) < entry.maxCount))
                copies.Add(JsonFiles.Clone(o));
        }

        if (copies.Count == 0)
            return;

        Vector3 min = copies[0].position, max = min;
        foreach (MapObject copy in copies)
        {
            min = Vector3.Min(min, copy.position);
            max = Vector3.Max(max, copy.position);
        }

        float step = CreatorSession.Snap ? CreatorSession.SnapStep : 0f;
        Vector3 offset = new Vector3(1f, 0f, 1f) * CreatorSession.SnapStep;
        if (ray.HasValue && ScenePicker.Surface(ray.Value, null, out RaycastHit hit))
        {
            // Le groupe garde ses écarts et ses hauteurs ; il se pose là où on vise.
            offset = PlacementAim.SnapFlat(hit.point - new Vector3((min.x + max.x) * 0.5f, 0f, (min.z + max.z) * 0.5f), step);
            offset.y = hit.normal.y > 0.7f ? hit.point.y - CreatorCamera.GroundHeight : 0f;
        }

        CreatorSession.Change(copies.Count == 1 ? "Coller" : "Coller " + copies.Count + " objets", () =>
        {
            foreach (MapObject copy in copies)
            {
                copy.uid = 0;
                copy.position = PlacementAim.Clean(copy.position + offset);
                CreatorSession.Map.objects.Add(copy);
            }
        });

        CreatorSession.Placing = null;
        CreatorSession.SelectMany(copies);
        foreach (MapObject copy in copies)
            CreatorView.Pop(copy);

        Sfx.Play(SoundId.CreatorPlace);
    }

    /// <summary>Flèches : pousser d'une case, dans le sens de l'écran. Page haut et Page bas : monter et descendre.</summary>
    static void Nudge()
    {
        if (CreatorSession.Selection.Count == 0)
            return;

        Vector3 right = RightAxis();
        Vector3 forward = Vector3.Cross(right, Vector3.up);
        Vector3 way = Vector3.zero;
        if (CreatorInput.Repeat(Key.RightArrow)) way += right;
        if (CreatorInput.Repeat(Key.LeftArrow)) way -= right;
        if (CreatorInput.Repeat(Key.UpArrow)) way += forward;
        if (CreatorInput.Repeat(Key.DownArrow)) way -= forward;
        if (CreatorInput.Repeat(Key.PageUp)) way += Vector3.up;
        if (CreatorInput.Repeat(Key.PageDown)) way += Vector3.down;
        if (way == Vector3.zero)
            return;

        Vector3 offset = way * CreatorSession.SnapStep;
        CreatorSession.Change("Pousser", () =>
        {
            foreach (MapObject o in CreatorSession.SelectedObjects())
                o.position = PlacementAim.Clean(o.position + offset);
        }, "pousser");
        Sfx.Play(SoundId.CreatorMove, 0.6f);
    }

    // L'axe du monde le plus proche de la droite de l'écran.
    static Vector3 RightAxis()
    {
        return Quaternion.Euler(0f, Mathf.Round(CreatorSession.CameraYaw / 90f) * 90f, 0f) * Vector3.right;
    }
}
