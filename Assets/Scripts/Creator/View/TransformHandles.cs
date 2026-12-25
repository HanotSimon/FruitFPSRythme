using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Les poignées de l'objet sélectionné : flèches pour déplacer, anneaux pour tourner, carrés pour redimensionner.
/// Toujours de la même taille à l'écran, et visibles à travers le décor.
/// </summary>
public class TransformHandles
{
    enum Handle { None = -1, X = 0, Y = 1, Z = 2, Center = 3 }

    const float Length = 118f;          // px de référence
    const float GrabDistance = 13f;
    const float TurnStep = 15f;
    const float FineTurnStep = 5f;
    const float MinSize = 0.25f;
    const float MaxSize = 200f;     // comme MapRules, qui relit les fichiers
    const int RingSides = 60;

    static readonly Color[] AxisColors =
    {
        new Color32(255, 72, 88, 255), new Color32(130, 245, 80, 255), new Color32(70, 150, 255, 255)
    };
    static readonly Color Hot = new Color32(255, 235, 140, 255);
    static readonly string[] AxisNames = { "X", "Y", "Z" };

    readonly Camera view;
    readonly StringBuilder text = new StringBuilder();

    // Disposition de cette image.
    bool visible;
    Vector3 origin;
    readonly Vector3[] axes = new Vector3[3];
    readonly bool[] usable = new bool[3];
    bool centerUsable;
    float size;
    Vector3 planeX, planeZ;
    CreatorTool tool;
    Handle hovered = Handle.None;

    // Geste en cours.
    SelectionEdit edit;
    Handle held = Handle.None;
    Vector3 startOrigin;
    Vector3 startAxis;
    float startParameter;
    Vector3 startPoint;
    Vector2 startPointer;
    Vector3 firstSpoke;
    Vector3 lastSpoke;
    bool moved;                         // un simple clic sur une poignée ne change rien
    float turned;
    bool sideways;                      // anneau vu par la tranche : on suit la souris le long de sa tangente
    Vector2 tangent;
    Vector4 applied;

    public bool Dragging => edit != null;
    public bool Hovered => hovered != Handle.None;
    /// <summary>« X +3 m », « 45° », « 8 × 1 × 4 m » : à écrire près de la souris pendant le geste.</summary>
    public string Value { get; private set; }

    public TransformHandles(Camera view)
    {
        this.view = view;
    }

    // ---------- Disposition ----------

    /// <summary>Place les poignées sur la sélection.</summary>
    public void Layout(List<MapObject> objects, LinePainter painter)
    {
        visible = objects.Count > 0;
        if (!visible)
        {
            hovered = Handle.None;
            return;
        }

        tool = CreatorSession.Tool;
        MapObject single = objects.Count == 1 ? objects[0] : null;
        CatalogEntry entry = CreatorSession.EntryOf(single);

        origin = Center(objects);
        size = painter.WorldSize(origin, Length);
        axes[0] = Vector3.right;
        axes[1] = Vector3.up;
        axes[2] = Vector3.forward;
        usable[0] = usable[1] = usable[2] = centerUsable = true;

        if (tool == CreatorTool.Rotate)
        {
            centerUsable = false;
            // Le départ du joueur et les apparitions ne font que pivoter.
            if (entry != null && entry.prefab != null && entry.prefab.GetComponentInChildren<MapMarker>(true) != null)
                usable[0] = usable[2] = false;
        }
        else if (tool == CreatorTool.Scale)
        {
            MapObjectInstance instance = CreatorSession.InstanceOf(single);
            if (instance != null)
            {
                for (int i = 0; i < 3; i++)
                    axes[i] = instance.transform.rotation * Axis(i);
            }

            bool stretch = entry != null && entry.stretchable && !entry.fixedSize;
            usable[0] = usable[1] = usable[2] = stretch;
            uniformScale = !stretch;
            centerUsable = objects.Exists(o => { CatalogEntry e = CreatorSession.EntryOf(o); return e != null && !e.fixedSize; });
            visible = centerUsable;
        }

        // Le carré « plan du sol » reste du côté de la caméra.
        Vector3 toEye = view.transform.position - origin;
        planeX = Vector3.right * (toEye.x >= 0f ? 1f : -1f);
        planeZ = Vector3.forward * (toEye.z >= 0f ? 1f : -1f);

        // Une flèche pointée droit sur l'œil ne se laisse pas tirer.
        if (tool != CreatorTool.Rotate)
        {
            for (int i = 0; i < 3; i++)
                usable[i] &= Mathf.Abs(Vector3.Dot(axes[i], toEye.normalized)) < 0.985f;
        }
    }

    // Un objet qui ne s'étire pas, ou un groupe : les trois branches font la même chose, grandir d'un bloc.
    bool uniformScale;
    bool UniformOnly => tool == CreatorTool.Scale && uniformScale;

    static Vector3 Axis(int i)
    {
        return i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
    }

    static Vector3 Center(List<MapObject> objects)
    {
        if (objects.Count == 1)
            return objects[0].position;

        Vector3 min = objects[0].position, max = min;
        foreach (MapObject o in objects)
        {
            min = Vector3.Min(min, o.position);
            max = Vector3.Max(max, o.position);
        }

        return new Vector3((min.x + max.x) * 0.5f, min.y, (min.z + max.z) * 0.5f);
    }

    // ---------- Viser ----------

    /// <summary>Cherche la poignée sous la souris.</summary>
    public void Hover(Vector2 pointer, bool allowed)
    {
        if (!Dragging)
            hovered = allowed && visible ? HandleAt(pointer) : Handle.None;
    }

    Handle HandleAt(Vector2 pointer)
    {
        float reach = GrabDistance * NeonUI.ScreenScale;
        Handle best = Handle.None;

        if (tool == CreatorTool.Rotate)
        {
            for (int i = 0; i < 3; i++)
            {
                float distance = usable[i] ? RingDistance(i, pointer) : float.MaxValue;
                // L'anneau vertical, de loin le plus utile, gagne en cas de doute.
                if (i == 1) distance *= 0.6f;
                if (distance < reach)
                {
                    reach = distance;
                    best = (Handle)i;
                }
            }

            return best;
        }

        if (centerUsable && Vector2.Distance(Screen(origin), pointer) < reach * 1.1f)
            return Handle.Center;
        if (tool == CreatorTool.Move && InPlane(pointer))
            return Handle.Center;

        bool uniform = UniformOnly;
        for (int i = 0; i < 3; i++)
        {
            if (!usable[i] && !uniform)
                continue;

            float distance = SegmentDistance(pointer, Screen(origin + axes[i] * size * 0.12f), Screen(origin + axes[i] * size * (uniform ? 0.64f : 1.08f)));
            if (distance < reach)
            {
                reach = distance;
                best = uniform ? Handle.Center : (Handle)i;
            }
        }

        return best;
    }

    Vector2 Screen(Vector3 point)
    {
        Vector3 screen = view.WorldToScreenPoint(point);
        return screen.z > 0f ? new Vector2(screen.x, screen.y) : new Vector2(-99999f, -99999f);
    }

    bool InPlane(Vector2 pointer)
    {
        Ray ray = view.ScreenPointToRay(pointer);
        if (!new Plane(Vector3.up, origin).Raycast(ray, out float enter))
            return false;
        Vector3 local = ray.GetPoint(enter) - origin;
        float x = Vector3.Dot(local, planeX) / size, z = Vector3.Dot(local, planeZ) / size;
        return x > 0f && z > 0f && x < 0.44f && z < 0.44f;
    }

    float RingRadius(int axis) => size * (axis == 1 ? 1f : 0.84f);

    float RingDistance(int axis, Vector2 pointer)
    {
        LinePainter.Frame(axes[axis], out Vector3 u, out Vector3 v);
        Vector3 toEye = (view.transform.position - origin).normalized;
        float radius = RingRadius(axis), best = float.MaxValue;
        Vector2 previous = default;
        for (int i = 0; i <= RingSides; i++)
        {
            float angle = i * Mathf.PI * 2f / RingSides;
            Vector3 spoke = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
            Vector2 next = Screen(origin + spoke * radius);
            if (i > 0 && Vector3.Dot(spoke, toEye) > -0.15f)
                best = Mathf.Min(best, SegmentDistance(pointer, previous, next));
            previous = next;
        }

        return best;
    }

    static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = ab.sqrMagnitude > 0.01f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
        return Vector2.Distance(p, a + ab * t);
    }

    // ---------- Tirer ----------

    /// <summary>Attrape la poignée sous la souris. Faux s'il n'y en a pas.</summary>
    public bool Grab(Ray ray, Vector2 pointer)
    {
        if (hovered == Handle.None || !visible)
            return false;

        held = hovered;
        edit = new SelectionEdit(tool == CreatorTool.Move ? "Déplacer" : tool == CreatorTool.Rotate ? "Tourner" : "Redimensionner");
        startOrigin = origin;
        startPointer = pointer;
        applied = Vector4.zero;
        turned = 0f;
        moved = false;
        Value = null;

        if (held == Handle.Center)
        {
            new Plane(Vector3.up, startOrigin).Raycast(ray, out float enter);
            startPoint = ray.GetPoint(enter);
            return true;
        }

        startAxis = axes[(int)held];
        if (tool == CreatorTool.Rotate)
            GrabRing(ray, pointer);
        else
            startParameter = AlongAxis(ray);
        return true;
    }

    void GrabRing(Ray ray, Vector2 pointer)
    {
        sideways = Mathf.Abs(Vector3.Dot(ray.direction, startAxis)) < 0.18f;
        if (!sideways && Spoke(ray, out firstSpoke))
        {
            lastSpoke = firstSpoke;
            return;
        }

        // Vu par la tranche : la tangente du point le plus proche donne le sens du geste.
        sideways = true;
        Vector3 toEye = Vector3.ProjectOnPlane(view.transform.position - startOrigin, startAxis).normalized;
        float radius = RingRadius((int)held);
        Vector3 front = startOrigin + toEye * radius;
        Vector2 ahead = Screen(front + Vector3.Cross(startAxis, toEye) * radius * 0.1f) - Screen(front);
        // Pixels parcourus pour un degré.
        tangent = ahead.sqrMagnitude > 0.01f ? ahead / ahead.sqrMagnitude * (0.1f * Mathf.Rad2Deg) : Vector2.right * 0.4f;
    }

    // Direction du centre vers le point visé, dans le plan de l'anneau.
    bool Spoke(Ray ray, out Vector3 spoke)
    {
        spoke = Vector3.zero;
        if (!new Plane(startAxis, startOrigin).Raycast(ray, out float enter))
            return false;
        spoke = ray.GetPoint(enter) - startOrigin;
        return spoke.sqrMagnitude > 1e-6f;
    }

    // Position, le long de l'axe, du point le plus proche du rayon de la souris.
    float AlongAxis(Ray ray)
    {
        Vector3 w = startOrigin - ray.origin;
        float b = Vector3.Dot(startAxis, ray.direction);
        float parallel = Mathf.Max(0.0005f, 1f - b * b);
        float t = (b * Vector3.Dot(ray.direction, w) - Vector3.Dot(startAxis, w)) / parallel;
        return Mathf.Clamp(t, -500f, 500f);
    }

    /// <summary>À chaque image tant que le bouton est tenu.</summary>
    public void Drag(Ray ray, Vector2 pointer)
    {
        if (edit == null)
            return;

        if (!moved)
        {
            if (Vector2.Distance(pointer, startPointer) < 3f * NeonUI.ScreenScale)
                return;
            moved = true;
        }

        if (tool == CreatorTool.Move)
            DragMove(ray);
        else if (tool == CreatorTool.Rotate)
            DragTurn(ray, pointer);
        else if (held == Handle.Center)
            DragUniform(pointer);
        else
            DragStretch(ray);
        edit.KeepAlive();
    }

    public void Release()
    {
        edit?.Finish();
        Forget();
    }

    public void Cancel()
    {
        edit?.Cancel();
        Forget();
    }

    void Forget()
    {
        edit = null;
        held = Handle.None;
        Value = null;
    }

    // Vrai si la valeur a changé depuis la dernière fois : on ne touche à la map, et on ne fait de bruit, que dans ce cas.
    bool IsNew(Vector4 value, bool grid)
    {
        if ((value - applied).sqrMagnitude < 1e-8f)
            return false;
        applied = value;
        if (grid)
            Sfx.Play(SoundId.CreatorMove, 0.5f);
        return true;
    }

    void DragMove(Ray ray)
    {
        float step = PlacementAim.GridStep;
        Vector3 delta;
        if (held == Handle.Center)
        {
            if (!new Plane(Vector3.up, startOrigin).Raycast(ray, out float enter) || enter > 1500f)
                return;
            delta = PlacementAim.KeepNear(ray.GetPoint(enter)) - startPoint;
            delta.y = 0f;
        }
        else
        {
            delta = startAxis * (AlongAxis(ray) - startParameter);
        }

        delta = SnapMove(edit, delta, step, held == Handle.Center ? 0b101 : 1 << (int)held);
        if (IsNew(delta, step > 0f))
            edit.Apply((o, item) => o.position = item.position + delta);
        Value = MoveText(text, delta);
    }

    /// <summary>
    /// Aligne un déplacement sur la grille : un objet seul se cale sur les lignes,
    /// un groupe garde ses écarts et avance d'un nombre entier de cases.
    /// </summary>
    public static Vector3 SnapMove(SelectionEdit edit, Vector3 delta, float step, int axisMask)
    {
        if (step <= 0f)
            return PlacementAim.Clean(delta);

        for (int i = 0; i < 3; i++)
        {
            if ((axisMask & (1 << i)) == 0)
                continue;
            float from = edit.Single ? edit.items[0].position[i] : 0f;
            // Tant qu'on n'a pas bougé d'une demi-case, un objet hors de la grille reste où il est.
            delta[i] = Mathf.Abs(delta[i]) < step * 0.5f && !IsOnGrid(from, step) ? 0f : PlacementAim.Snap(from + delta[i], step) - from;
        }

        return PlacementAim.Clean(delta);
    }

    static bool IsOnGrid(float value, float step)
    {
        return Mathf.Abs(value - PlacementAim.Snap(value, step)) < 0.001f;
    }

    /// <summary>« X +3 m · Z -2 m ».</summary>
    public static string MoveText(StringBuilder text, Vector3 delta)
    {
        text.Clear();
        for (int i = 0; i < 3; i++)
        {
            if (Mathf.Abs(delta[i]) < 0.005f)
                continue;
            if (text.Length > 0)
                text.Append("  ·  ");
            text.Append(AxisNames[i]).Append(delta[i] > 0f ? " +" : " -").Append(Meters(Mathf.Abs(delta[i]))).Append(" m");
        }

        return text.Length == 0 ? "0 m" : text.ToString();
    }

    /// <summary>Sans zéro inutile : 3 · 2,5 · 1,25.</summary>
    public static string Meters(float value)
    {
        float hundredths = Mathf.Round(value * 100f);
        int decimals = hundredths % 100f == 0f ? 0 : hundredths % 10f == 0f ? 1 : 2;
        return NeonUI.Number(hundredths / 100f, decimals);
    }

    void DragTurn(Ray ray, Vector2 pointer)
    {
        if (sideways)
        {
            turned = Vector2.Dot(pointer - startPointer, tangent);
        }
        else if (Spoke(ray, out Vector3 spoke))
        {
            // On additionne les petits écarts : plusieurs tours d'affilée restent possibles.
            turned += Vector3.SignedAngle(lastSpoke, spoke, startAxis);
            lastSpoke = spoke;
        }

        bool grid = PlacementAim.GridStep > 0f;
        float step = CreatorInput.Shift ? FineTurnStep : TurnStep;
        float angle = turned;
        float shown = angle;
        SelectionEdit.Item first = edit.items[0];
        bool upright = edit.Single && held == Handle.Y && Mathf.Abs(first.rotation.x) < 0.01f && Mathf.Abs(first.rotation.z) < 0.01f;

        if (upright)
        {
            // Un objet droit se cale sur les vrais 0°, 15°, 30°...
            float yaw = grid && Mathf.Abs(turned) > step * 0.5f ? PlacementAim.Snap(first.rotation.y + turned, step) : grid ? first.rotation.y : first.rotation.y + turned;
            angle = yaw - first.rotation.y;
            shown = Mathf.Repeat(yaw + 180f, 360f) - 180f;
        }
        else if (grid)
        {
            angle = shown = PlacementAim.Snap(turned, step);
        }

        if (IsNew(new Vector4(angle, 0f), grid))
        {
            Quaternion turn = Quaternion.AngleAxis(angle, startAxis);
            edit.Apply((o, item) =>
            {
                o.position = edit.Single ? item.position : startOrigin + turn * (item.position - startOrigin);
                o.rotation = (turn * Quaternion.Euler(item.rotation)).eulerAngles;
            });
        }

        Value = Mathf.Round(shown) + "°";
    }

    // Pas des tailles, en mètres : fin quand la grille est fine.
    static float SizeStep => PlacementAim.GridStep <= 0f ? 0f : CreatorSession.SnapStep <= 0.5f ? 0.25f : 0.5f;

    void DragStretch(Ray ray)
    {
        int axis = (int)held;
        SelectionEdit.Item item = edit.items[0];
        Bounds box = ScenePicker.BoxOf(item.entry);
        float prefabScale = Mathf.Max(0.001f, item.entry.prefab.transform.localScale[axis]);
        float unit = Mathf.Max(0.001f, box.size[axis] * prefabScale);

        float step = SizeStep;
        float length = item.scale[axis] * unit + AlongAxis(ray) - startParameter;
        length = Mathf.Clamp(PlacementAim.Snap(length, step), Mathf.Max(MinSize, step), MaxSize);

        Vector3 scale = item.scale;
        scale[axis] = Mathf.Round(length / unit * 10000f) / 10000f;
        // La face d'en face ne bouge pas : on étire l'objet du côté de la poignée.
        Vector3 shift = startAxis * (box.min[axis] * prefabScale * (item.scale[axis] - scale[axis]));

        if (IsNew(new Vector4(length - item.scale[axis] * unit, 0f), step > 0f))
        {
            edit.Apply((o, start) =>
            {
                o.scale = scale;
                o.position = start.position + shift;
            });
        }

        Value = SizeText(item.entry, scale);
    }

    void DragUniform(Vector2 pointer)
    {
        Vector2 moved = (pointer - startPointer) / NeonUI.ScreenScale;
        float factor = Mathf.Max(0.05f, 1f + (moved.x + moved.y) / 220f);
        bool grid = SizeStep > 0f;

        if (edit.Single)
        {
            // Une seule taille pour tout l'objet : 1 = normale, 1,25, 1,5...
            float start = Mathf.Max(0.01f, edit.items[0].scale.x);
            factor = edit.items[0].entry.stretchable
                ? (grid ? Mathf.Max(0.1f, PlacementAim.Snap(factor, 0.1f)) : factor)
                : Mathf.Clamp(grid ? PlacementAim.Snap(start * factor, 0.25f) : start * factor, 0.25f, 20f) / start;
        }
        else if (grid)
        {
            factor = Mathf.Max(0.1f, PlacementAim.Snap(factor, 0.1f));
        }

        if (IsNew(new Vector4(factor - 1f, 0f), grid))
        {
            edit.Apply((o, item) =>
            {
                if (!item.entry.fixedSize)
                    o.scale = Rounded(item.scale * factor);
                o.position = edit.Single ? item.position : startOrigin + (item.position - startOrigin) * factor;
            });
        }

        Value = edit.Single ? SizeText(edit.items[0].entry, edit.items[0].scale * factor) : "× " + Meters(factor);
    }

    static Vector3 Rounded(Vector3 scale)
    {
        for (int i = 0; i < 3; i++)
            scale[i] = Mathf.Round(Mathf.Clamp(scale[i], 0.02f, MaxSize) * 1000f) / 1000f;
        return scale;
    }

    static string SizeText(CatalogEntry entry, Vector3 scale)
    {
        Vector3 meters = ScenePicker.SizeOf(entry, scale);
        return Meters(meters.x) + " × " + Meters(meters.y) + " × " + Meters(meters.z) + " m";
    }

    // ---------- Dessin ----------

    public void Draw(LinePainter top)
    {
        if (!visible)
            return;

        if (tool == CreatorTool.Rotate)
        {
            DrawRings(top);
            return;
        }

        if (tool == CreatorTool.Move)
            DrawPlane(top);

        bool uniformOnly = UniformOnly;
        for (int i = 0; i < 3; i++)
        {
            if (!usable[i] && !uniformOnly)
                continue;
            if (Dragging && held != (Handle)i && held != Handle.Center)
                continue;

            // Une flèche qui pointe presque vers l'œil s'efface en douceur.
            float facing = Mathf.Abs(Vector3.Dot(axes[i], (view.transform.position - origin).normalized));
            float alpha = Mathf.InverseLerp(0.99f, 0.93f, facing);
            Color color = uniformOnly ? ColorOf(Handle.Center, NeonStyle.Gold) : ColorOf((Handle)i, AxisColors[i]);
            color.a *= alpha;
            float px = IsHot(uniformOnly ? Handle.Center : (Handle)i) ? 6f : 4f;
            Vector3 from = origin + axes[i] * size * 0.1f, to = origin + axes[i] * size * (uniformOnly ? 0.6f : 1f);

            if (Dragging && held == (Handle)i)
                top.Line(startOrigin - startAxis * 300f, startOrigin + startAxis * 300f, NeonStyle.Fade(color, 0.35f), 1.5f);

            if (tool == CreatorTool.Move)
            {
                top.Line(from, to, color, px);
                top.Head(to + axes[i] * size * 0.2f, axes[i], color, size * 0.24f, size * 0.085f);
            }
            else
            {
                top.Line(from, to, color, px);
                DrawBox(top, to, color, uniformOnly ? 0.035f : 0.06f);
            }
        }

        if (tool == CreatorTool.Scale)
            DrawBox(top, origin, ColorOf(Handle.Center, NeonStyle.Gold), 0.085f);
        else
            top.Dot(origin, ColorOf(Handle.Center, Color.white), 13f);
    }

    void DrawBox(LinePainter top, Vector3 center, Color color, float half)
    {
        Transform eye = view.transform;
        Vector3 x = eye.right * size * half, y = eye.up * size * half;
        top.Fill(center - x - y, center + x - y, center + x + y, center - x + y, color);
    }

    void DrawPlane(LinePainter top)
    {
        if (Dragging && held != Handle.Center)
            return;

        // Rasant : le carré deviendrait un trait illisible.
        float flat = Mathf.Abs((view.transform.position - origin).normalized.y);
        if (flat < 0.08f)
            return;

        Color color = ColorOf(Handle.Center, NeonStyle.Gold);
        Vector3 x = planeX * size, z = planeZ * size;
        Vector3 a = origin + (x + z) * 0.14f, b = origin + x * 0.42f + z * 0.14f, c = origin + (x + z) * 0.42f, d = origin + x * 0.14f + z * 0.42f;
        top.Fill(a, b, c, d, NeonStyle.Fade(color, IsHot(Handle.Center) ? 0.6f : 0.28f));
        top.Line(a, b, color, 2f);
        top.Line(b, c, color, 2f);
        top.Line(c, d, color, 2f);
        top.Line(d, a, color, 2f);
    }

    void DrawRings(LinePainter top)
    {
        Vector3 toEye = (view.transform.position - origin).normalized;
        for (int axis = 0; axis < 3; axis++)
        {
            if (!usable[axis] || (Dragging && held != (Handle)axis))
                continue;

            Color color = ColorOf((Handle)axis, AxisColors[axis]);
            float px = axis == 1 ? 5.5f : 3f;
            if (IsHot((Handle)axis))
                px += 2f;

            // Pendant le geste, l'axe reste celui du départ même si l'objet tourne.
            Vector3 normal = Dragging ? startAxis : axes[axis];
            LinePainter.Frame(normal, out Vector3 u, out Vector3 v);
            float radius = RingRadius(axis);
            Vector3 previous = origin + u * radius;
            for (int i = 1; i <= RingSides; i++)
            {
                float angle = i * Mathf.PI * 2f / RingSides;
                Vector3 spoke = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
                Vector3 next = origin + spoke * radius;
                // L'arrière de l'anneau s'estompe : on lit la profondeur.
                float front = Mathf.InverseLerp(-0.35f, 0.1f, Vector3.Dot(spoke, toEye));
                top.Line(previous, next, NeonStyle.Fade(color, color.a * Mathf.Lerp(0.18f, 1f, front)), px);
                previous = next;
            }

            if (Dragging && !sideways)
            {
                // La part de tarte montre de combien on a tourné.
                Vector3 before = firstSpoke.normalized * radius;
                Vector3 now = Quaternion.AngleAxis(applied.x, startAxis) * before;
                top.Line(origin, origin + before, NeonStyle.Fade(color, 0.5f), 2f);
                top.Line(origin, origin + now, color, 3f);
                int slices = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(applied.x) / 8f), 1, 45);
                float sweep = Mathf.Clamp(applied.x, -360f, 360f);
                for (int i = 0; i < slices; i++)
                {
                    Vector3 from = Quaternion.AngleAxis(sweep * i / slices, startAxis) * before;
                    Vector3 to = Quaternion.AngleAxis(sweep * (i + 1) / slices, startAxis) * before;
                    top.Triangle(origin, origin + from, origin + to, NeonStyle.Fade(color, 0.22f));
                }
            }
        }

        top.Dot(origin, Color.white, 9f);
    }

    bool IsHot(Handle handle)
    {
        return (Dragging ? held : hovered) == handle;
    }

    Color ColorOf(Handle handle, Color normal)
    {
        return IsHot(handle) ? Hot : normal;
    }
}
