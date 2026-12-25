using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// La vue 3D du créateur de maps : elle montre la map et la modifie à la souris.
/// Elle ne connaît que <see cref="CreatorSession"/>, jamais l'interface. Chaque travail a sa classe dans View/ :
/// caméra, objet à poser, poignées, sélection à la souris, raccourcis, repères.
/// </summary>
[DefaultExecutionOrder(50)]     // après l'interface : on sait si elle a pris le clic ou la touche Échap
public class CreatorView : MonoBehaviour
{
    const float PopSeconds = 0.42f;

    static CreatorView instance;

    Camera view;
    CreatorCamera eye;
    PlacementGhost ghost;
    TransformHandles handles;
    ObjectDrag mouse;
    CreatorShortcuts shortcuts;
    CreatorMarks marks;
    CreatorOverlay overlay;
    LinePainter worldLines;
    LinePainter topLines;

    readonly List<KeyValuePair<int, float>> pops = new List<KeyValuePair<int, float>>();
    string idleHint, selectedHint;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    void Start()
    {
        instance = this;
        view = Camera.main;
        if (view == null)
        {
            Debug.LogError("Créateur : aucune caméra « MainCamera » dans la scène.");
            enabled = false;
            return;
        }

        CreatorSession.Enter();
        NeonUI.KeyboardNavigation = false;      // les flèches poussent les objets, elles ne parcourent pas les boutons

        worldLines = new LinePainter("Repères", transform, false);
        topLines = new LinePainter("Poignées", transform, true);
        eye = new CreatorCamera(view);
        eye.Release();      // au retour d'un test, la partie a pu laisser le curseur caché
        ghost = new PlacementGhost(transform);
        handles = new TransformHandles(view);
        mouse = new ObjectDrag(view);
        shortcuts = new CreatorShortcuts(eye);
        marks = new CreatorMarks(view);
        overlay = new CreatorOverlay();

        string keys = CreatorInput.MoveKeys;
        idleHint = "Choisis un objet à gauche, ou clique dans la scène  ·  Clic droit + " + keys + " : voler  ·  Molette : zoomer  ·  F : tout voir  ·  5 : vue de dessus";
        selectedHint = "Glisse l'objet ou ses poignées  ·  1 2 3 : déplacer, tourner, agrandir  ·  Ctrl+D : dupliquer  ·  Suppr : effacer  ·  Ctrl : sans la grille";
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
        if (eye == null)
            return;

        eye.Release();
        ghost.Destroy();
        marks.Destroy();
        overlay.Destroy();
        worldLines.Destroy();
        topLines.Destroy();
        CreatorSession.ForgetWorld();
    }

    void Update()
    {
        if (CreatorSession.Map == null || CreatorSession.World == null || CreatorSession.World.root == null || !CreatorInput.Ready)
            return;

        // Une fenêtre ouverte ou un changement de scène : la vue 3D ne réagit plus, mais reste belle.
        bool active = !NeonUI.AnythingOpen && !SceneChanger.Busy;
        bool overUI = NeonUI.PointerOverUI;
        bool dragging = handles.Dragging || mouse.Busy;
        bool placing = CreatorSession.Placing != null;

        eye.Tick(active && !dragging, overUI, !placing || eye.Busy);
        if (active && !eye.Busy && !NeonUI.IsTyping && !dragging)
            shortcuts.Tick(!overUI);

        // Escape et le clic droit bref sortent de ce qu'on est en train de faire.
        bool stop = active && !NeonUI.IsTyping && !NeonUI.EscapeUsed && CreatorInput.Down(UnityEngine.InputSystem.Key.Escape);
        if ((stop || (active && eye.QuickRightClick)) && CreatorSession.Placing != null)
            CreatorSession.Placing = null;

        Ray ray = eye.PointerRay;
        Vector2 pointer = CreatorInput.Pointer;
        bool free = active && !eye.Busy && !overUI;

        ghost.Tick(ray, free);

        worldLines.Begin(view);
        topLines.Begin(view);

        if (CreatorSession.Placing != null)
        {
            CancelDrags();
            mouse.Hover(ray, false);
        }
        else
        {
            Edit(ray, pointer, free, !active || stop);
        }

        AnimatePops();
        bool busy = handles.Dragging || mouse.Busy;
        marks.Draw(worldLines, topLines, busy || handles.Hovered ? null : mouse.Hovered, ghost, busy);
        ghost.Draw(worldLines, topLines);
        if (CreatorSession.Placing == null)
        {
            handles.Layout(CreatorSession.SelectedObjects(), topLines);
            if (!mouse.Moving)
                handles.Draw(topLines);
        }

        worldLines.End();
        topLines.End();

        overlay.ShowValue(handles.Dragging ? handles.Value : mouse.Moving ? mouse.Value : ghost.Visible && ghost.Lift != 0f ? "Hauteur " + TransformHandles.Meters(ghost.Lift) + " m" : null);
        overlay.ShowMarquee(mouse.Marquee);
        overlay.ShowTag(view, marks.TagPosition, marks.Tag);
        CreatorSession.Hint = HintNow();
    }

    // ---------- Sélectionner et transformer ----------

    void Edit(Ray ray, Vector2 pointer, bool free, bool cancel)
    {
        if (cancel)
            CancelDrags();

        handles.Layout(CreatorSession.SelectedObjects(), topLines);
        handles.Hover(pointer, free && !mouse.Busy);
        mouse.Hover(ray, free && !handles.Dragging && !handles.Hovered);

        if (free && CreatorInput.Left.wasPressedThisFrame && !handles.Grab(ray, pointer))
            mouse.Press(ray, pointer);

        if (CreatorInput.Left.isPressed)
        {
            handles.Drag(ray, pointer);
            mouse.Drag(ray, pointer);
            return;
        }

        if (handles.Dragging)
            handles.Release();
        if (mouse.Busy)
            mouse.Release();
    }

    void CancelDrags()
    {
        if (handles.Dragging)
            handles.Cancel();
        if (mouse.Busy)
            mouse.Cancel();
    }

    string HintNow()
    {
        if (CreatorSession.Placing != null)
        {
            if (PlacementAim.IsForWalls(CreatorSession.Placing))
                return "Vise un mur, puis clique  ·  Molette : tourner  ·  Échap : arrêter";
            return "Clic : poser  ·  Molette : tourner  ·  Page haut / Page bas : hauteur  ·  Échap ou clic droit : arrêter";
        }

        if (handles.Dragging || mouse.Moving)
            return CreatorSession.Tool == CreatorTool.Rotate && handles.Dragging
                ? "Maj : tourner plus finement  ·  Ctrl : sans cran  ·  Échap : annuler"
                : CreatorSession.Snap ? "Ctrl : sans la grille  ·  Échap : annuler" : "Ctrl : avec la grille  ·  Échap : annuler";
        if (mouse.Marquee.HasValue)
            return "Relâche pour sélectionner  ·  Échap : annuler";

        if (CreatorSession.Selection.Count == 0)
            return idleHint;

        if (CreatorSession.Tool == CreatorTool.Scale && CreatorSession.Selection.Count == 1)
        {
            CatalogEntry entry = CreatorSession.EntryOf(CreatorSession.Selected);
            if (entry != null && entry.fixedSize)
                return "La taille de cet objet est fixe  ·  1 : déplacer  ·  2 : tourner";
        }

        return selectedHint;
    }

    // ---------- Apparition élastique ----------

    /// <summary>L'objet arrive avec un petit rebond.</summary>
    public static void Pop(MapObject o)
    {
        if (instance == null || o == null)
            return;
        instance.pops.RemoveAll(p => p.Key == o.uid);
        instance.pops.Add(new KeyValuePair<int, float>(o.uid, Time.unscaledTime));
    }

    void AnimatePops()
    {
        for (int i = pops.Count - 1; i >= 0; i--)
        {
            // On repart des données : si l'objet a changé (ou disparu) pendant son rebond, rien ne se perd.
            MapObject o = CreatorSession.Find(pops[i].Key);
            MapObjectInstance target = CreatorSession.InstanceOf(o);
            float t = (Time.unscaledTime - pops[i].Value) / PopSeconds;
            if (target == null || t >= 1f)
            {
                if (target != null)
                    MapBuilder.Place(target.transform, target.entry, o.position, o.rotation, o.scale);
                pops.RemoveAt(i);
                continue;
            }

            float bounce = 1f - Mathf.Exp(-7f * t) * Mathf.Cos(t * 15f) * (1f - t * 0.5f);
            MapBuilder.Place(target.transform, target.entry, o.position, o.rotation, o.scale * Mathf.Max(0.05f, bounce));
        }
    }
}
