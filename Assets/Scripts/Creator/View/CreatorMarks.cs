using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Les repères dessinés dans la scène du créateur : grille au sol, contours de la sélection et du survol,
/// zones d'apparition, sens des sols accélérateurs et des panneaux, saut d'un jump pad.
/// </summary>
public class CreatorMarks
{
    const int MaxShells = 40;           // au-delà, la boîte suffit : la scène reste fluide avec tout sélectionné

    static readonly Color SelectedColor = NeonStyle.Gold;
    static readonly Color HoverColor = NeonStyle.Cyan;
    static readonly Color GridColor = new Color32(150, 120, 255, 255);

    readonly Camera view;
    readonly GlowOutline selected = new GlowOutline(SelectedColor, 0.9f, 0.06f, 0.03f);
    readonly GlowOutline hover = new GlowOutline(HoverColor, 0.8f, 0.1f, 0.03f);

    /// <summary>Texte à accrocher dans le décor (hauteur d'un saut), et sa place.</summary>
    public string Tag { get; private set; }
    public Vector3 TagPosition { get; private set; }

    public CreatorMarks(Camera view)
    {
        this.view = view;
    }

    public void Destroy()
    {
        selected.Destroy();
        hover.Destroy();
    }

    public void Draw(LinePainter world, LinePainter top, MapObjectInstance hovered, PlacementGhost ghost, bool dragging)
    {
        Tag = null;
        if (CreatorSession.Snap)
            Grid(world, ghost);

        selected.SetStrength(0.75f + 0.2f * Mathf.Sin(Time.unscaledTime * 4f));
        int shells = 0;
        IReadOnlyList<int> selection = CreatorSession.Selection;
        foreach (MapObjectInstance instance in CreatorSession.World.objects)
        {
            if (instance == null || instance.data == null)
                continue;

            bool isSelected = Contains(selection, instance.data.uid);
            bool isHovered = instance == hovered;
            Role(world, top, instance, isSelected, isHovered);

            if (isSelected)
            {
                top.Box(instance.transform.localToWorldMatrix, ScenePicker.BoxOf(instance.entry), NeonStyle.Fade(SelectedColor, dragging ? 0.35f : 0.75f), 2f);
                if (shells++ < MaxShells)
                    selected.Draw(instance.gameObject);
            }
            else if (isHovered)
            {
                top.Box(instance.transform.localToWorldMatrix, ScenePicker.BoxOf(instance.entry), NeonStyle.Fade(HoverColor, 0.6f), 1.5f);
                hover.Draw(instance.gameObject);
            }
        }

        if (ghost.Visible)
            Role(world, top, ghost.Entry, ghost.Shape, null, 0.9f);
    }

    static bool Contains(IReadOnlyList<int> selection, int uid)
    {
        for (int i = 0; i < selection.Count; i++)
        {
            if (selection[i] == uid)
                return true;
        }

        return false;
    }

    // ---------- Ce que fait chaque objet ----------

    void Role(LinePainter world, LinePainter top, MapObjectInstance instance, bool isSelected, bool isHovered)
    {
        Role(world, top, instance.entry, instance.transform, isSelected ? instance : null, isSelected ? 1f : isHovered ? 0.8f : 0.42f);
    }

    void Role(LinePainter world, LinePainter top, CatalogEntry entry, Transform t, MapObjectInstance selectedInstance, float alpha)
    {
        if (entry.id == ObjectCatalog.PlayerStart)
        {
            PlayerStart(world, t, alpha);
        }
        else if (t.TryGetComponent(out SpawnPoint spawn))
        {
            SpawnZone(world, t.position, spawn.spawnRadius, alpha);
        }
        else if (t.TryGetComponent(out SpeedFloor _))
        {
            Vector3 size = ScenePicker.SizeOf(entry, Vector3.one);
            float length = Mathf.Max(2f, size.z * t.localScale.z / Mathf.Max(0.001f, entry.prefab.transform.localScale.z));
            Flow(world, t.position + t.up * 0.35f, t.forward, t.up, length, NeonStyle.Fade(NeonStyle.Cyan, alpha));
        }
        else if (t.TryGetComponent(out WallBoost _))
        {
            Vector3 from = t.position + t.up * 0.3f;
            Push(alpha > 0.7f ? top : world, from, t.up, NeonStyle.Fade(NeonStyle.Violet, alpha));
        }
        else if (selectedInstance != null && t.TryGetComponent(out JumpPad pad))
        {
            Jump(top, t, pad);
        }
    }

    // Anneau qui respire et flèche du regard : on repère le départ de loin.
    static void PlayerStart(LinePainter world, Transform t, float alpha)
    {
        Vector3 ground = t.position + Vector3.up * 0.06f;
        Color color = NeonStyle.Fade(NeonStyle.Good, Mathf.Max(0.7f, alpha));
        float breath = Mathf.Repeat(Time.unscaledTime * 0.6f, 1f);
        world.Circle(ground, Vector3.up, 1.5f, color, 3f, 40);
        world.Circle(ground, Vector3.up, 1.5f + breath * 1.6f, NeonStyle.Fade(color, (1f - breath) * 0.7f), 2f, 40);

        Vector3 forward = Quaternion.Euler(0f, t.eulerAngles.y, 0f) * Vector3.forward;
        Vector3 side = Vector3.Cross(Vector3.up, forward);
        world.Line(ground + forward * 1.7f, ground + forward * 3.6f, color, 5f);
        world.Triangle(ground + forward * 4.9f, ground + forward * 3.5f - side * 0.7f, ground + forward * 3.5f + side * 0.7f, color);
    }

    static void SpawnZone(LinePainter world, Vector3 center, float radius, float alpha)
    {
        Vector3 ground = center + Vector3.up * 0.06f;
        Color color = NeonStyle.Fade(NeonStyle.Orange, alpha);
        int sides = Mathf.Clamp(Mathf.RoundToInt(radius * 8f), 24, 72);
        if (radius > 0.05f)
            world.Circle(ground, Vector3.up, radius, color, alpha > 0.7f ? 3f : 2f, sides);

        // Des petits crans vers l'intérieur : une zone, pas un simple rond.
        for (int i = 0; i < 8 && radius > 1f; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 45f + Time.unscaledTime * 12f, 0f) * Vector3.forward;
            world.Line(ground + way * radius, ground + way * (radius - Mathf.Min(0.8f, radius * 0.3f)), color, 2.5f);
        }
    }

    // Chevrons qui défilent dans le sens de la poussée.
    static void Flow(LinePainter world, Vector3 center, Vector3 forward, Vector3 up, float length, Color color)
    {
        const int count = 4;
        for (int i = 0; i < count; i++)
        {
            float t = Mathf.Repeat((i + Time.unscaledTime * 1.6f) / count, 1f);
            float fade = Mathf.Sin(t * Mathf.PI);
            world.Chevron(center + forward * ((t - 0.5f) * length), forward, up, 0.9f, NeonStyle.Fade(color, color.a * fade), 4f);
        }

        world.Arrow(center + forward * length * 0.5f, center + forward * (length * 0.5f + 2.2f), color, 3f, 26f);
    }

    static void Push(LinePainter painter, Vector3 from, Vector3 way, Color color)
    {
        float slide = Mathf.Repeat(Time.unscaledTime * 1.4f, 1f);
        painter.Arrow(from, from + way * 4f, color, 4f, 30f);
        painter.Dot(from + way * (slide * 3.4f), NeonStyle.Fade(Color.white, color.a * (1f - slide)), 9f);
    }

    /// <summary>La trajectoire d'un saut : en trait plein sans le rythme, en pointillés avec.</summary>
    void Jump(LinePainter top, Transform t, JumpPad pad)
    {
        RuleSettings rules = CreatorSession.Map.rules;
        float gravity = rules.gravity > 0f ? rules.gravity : 20f;
        float speed = rules.playerSpeed > 0f ? rules.playerSpeed : 11f;
        Vector3 from = t.position + Vector3.up * 0.2f;
        // L'avant de l'objet donne le sens du saut dessiné : le joueur, lui, va où il veut.
        Vector3 way = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
        if (way == Vector3.zero)
            way = Vector3.forward;

        float height = JumpPad.HeightFor(pad.Force, gravity);
        float best = JumpPad.HeightFor(pad.Force * JumpPad.RhythmBonus, gravity);
        Arc(top, from, way, pad.Force, gravity, speed, NeonStyle.Green, false);
        Arc(top, from, way, pad.Force * JumpPad.RhythmBonus, gravity, speed, NeonStyle.Gold, true);

        top.Dashed(from, from + Vector3.up * best, new Color(1f, 1f, 1f, 0.45f), 1.5f, 0.4f);
        top.Circle(from + Vector3.up * height, Vector3.up, 1.1f, NeonStyle.Green, 3f, 32);
        top.Circle(from + Vector3.up * best, Vector3.up, 0.8f, NeonStyle.Gold, 2f, 32);

        Tag = "Saut : " + TransformHandles.Meters(Mathf.Round(height * 2f) * 0.5f) + " m  ·  en rythme : " + TransformHandles.Meters(Mathf.Round(best * 2f) * 0.5f) + " m";
        TagPosition = from + Vector3.up * best;
    }

    static void Arc(LinePainter top, Vector3 from, Vector3 way, float force, float gravity, float speed, Color color, bool dashed)
    {
        const int steps = 40;
        float duration = 2f * force / gravity;
        Vector3 previous = from;
        for (int i = 1; i <= steps; i++)
        {
            float time = duration * i / steps;
            Vector3 next = from + way * (speed * time) + Vector3.up * (force * time - gravity * time * time * 0.5f);
            if (!dashed || i % 2 == 0)
                top.Line(previous, next, NeonStyle.Fade(color, 0.85f), dashed ? 2f : 3f);
            previous = next;
        }
    }

    // ---------- Grille ----------

    void Grid(LinePainter world, PlacementGhost ghost)
    {
        float ground = CreatorCamera.GroundHeight;
        Transform eye = view.transform;
        float height = Mathf.Max(1f, eye.position.y - ground);
        float slope = Mathf.Max(0.35f, -eye.forward.y);
        float distance = height / slope;

        Bounds arena = ArenaShapes.Bounds(CreatorSession.Map.arena);
        Vector3 focus = eye.position + eye.forward * distance;
        focus = new Vector3(Mathf.Clamp(focus.x, arena.min.x, arena.max.x), ground, Mathf.Clamp(focus.z, arena.min.z, arena.max.z));

        // De loin, on saute des lignes : jamais un moiré illisible.
        float step = CreatorSession.SnapStep;
        while (step / world.WorldSize(focus, 1f) < 13f && step < 64f)
            step *= 2f;

        float reach = Mathf.Clamp(distance * 1.5f, 20f, 160f);
        Lines(world, focus, ground + 0.025f, step, reach, arena, 0.34f, GridColor);

        // Une petite grille à la hauteur où on pose : sur une plateforme, on voit aussi ses cases.
        if (ghost.Visible && !ghost.Aim.onWall && Mathf.Abs(ghost.Aim.surface.y - ground) > 0.1f)
            Lines(world, ghost.Aim.surface, ghost.Aim.surface.y + 0.03f, CreatorSession.SnapStep, CreatorSession.SnapStep * 4f, new Bounds(ghost.Aim.surface, Vector3.one * 500f), 0.8f, NeonStyle.Green);
    }

    static void Lines(LinePainter world, Vector3 focus, float y, float step, float reach, Bounds arena, float alpha, Color color)
    {
        const int pieces = 8;
        for (int axis = 0; axis < 2; axis++)
        {
            int across = axis == 0 ? 0 : 2, along = axis == 0 ? 2 : 0;
            int first = Mathf.CeilToInt(Mathf.Max(arena.min[across], focus[across] - reach) / step);
            int last = Mathf.FloorToInt(Mathf.Min(arena.max[across], focus[across] + reach) / step);
            float from = Mathf.Max(arena.min[along], focus[along] - reach), to = Mathf.Min(arena.max[along], focus[along] + reach);

            for (int i = first; i <= last; i++)
            {
                bool major = i % 5 == 0;
                float offset = i * step - focus[across];
                Color line = i == 0 ? Color.Lerp(color, Color.white, 0.5f) : color;
                Vector3 a = new Vector3(0f, y, 0f);
                a[across] = i * step;
                a[along] = from;
                Color shade = NeonStyle.Fade(line, FadeAt(offset, from - focus[along], reach) * alpha * (major ? 1.7f : 1f));

                for (int p = 1; p <= pieces; p++)
                {
                    Vector3 b = a;
                    b[along] = Mathf.Lerp(from, to, p / (float)pieces);
                    Color next = NeonStyle.Fade(line, FadeAt(offset, b[along] - focus[along], reach) * alpha * (major ? 1.7f : 1f));
                    if (shade.a > 0.004f || next.a > 0.004f)
                        world.Line(a, b, shade, next, major ? 1.6f : 1f);
                    a = b;
                    shade = next;
                }
            }
        }
    }

    static float FadeAt(float x, float z, float reach)
    {
        float t = Mathf.Clamp01(Mathf.Sqrt(x * x + z * z) / reach);
        return (1f - t) * (1f - t);
    }
}
