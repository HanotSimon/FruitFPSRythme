using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Onglet OBJET : tout ce qui se règle sur l'objet sélectionné, ou les actions communes à plusieurs objets.</summary>
public class ObjectPage : CreatorPage
{
    const float SmallestSize = 0.1f, BiggestSize = 200f;

    static readonly Color[] AxisColors = { NeonStyle.Pink, NeonStyle.Green, NeonStyle.Cyan };
    static readonly string[] Axes = { "X", "Y", "Z" };
    static readonly string[] AxisTips = { "Gauche et droite", "Hauteur", "Avant et arrière" };
    static readonly string[] Sizes = { "L", "H", "P" };
    static readonly string[] SizeTips = { "Largeur", "Hauteur", "Profondeur" };

    int shown = -1;     // empreinte de la sélection affichée

    protected override void Build() { }

    public override void Refresh()
    {
        int wanted = 17;
        foreach (int uid in CreatorSession.Selection)
            wanted = wanted * 31 + uid;

        if (wanted == shown)
        {
            base.Refresh();
            return;
        }

        shown = wanted;
        ForgetFollowers();
        Content.Clear();
        Scroll.ScrollToTop();

        MapObject one = CreatorSession.Selected;
        if (one != null)
            BuildOne(one);
        else if (CreatorSession.Selection.Count > 1)
            BuildSeveral();
        else
            Note(Content, "Clique sur un objet de la map pour le régler ici.");
    }

    // ---------- Un seul objet ----------

    void BuildOne(MapObject selected)
    {
        // On garde le numéro, pas l'objet : après un « annuler », les données sont de nouvelles copies.
        int uid = selected.uid;
        CatalogEntry entry = CreatorSession.EntryOf(selected);

        RectTransform head = NeonUI.Row(Content, 14f).Height(92f);
        if (entry != null)
            NeonUI.Picture(head, Thumbnails.Of(entry)).Width(88f).Height(88f);
        TextMeshProUGUI title = NeonUI.Paragraph(head, entry != null ? entry.Label : "Objet inconnu", 28f).FillWidth();
        title.font = NeonStyle.TitleFont;
        title.fontStyle = FontStyles.Italic;
        title.alignment = TextAlignmentOptions.Left;

        if (entry == null)
            Note(Content, "Cet objet n'existe plus dans le catalogue du jeu. Tu peux le supprimer.", NeonStyle.Gold);
        else if (!string.IsNullOrEmpty(entry.help))
            Note(Content, entry.help);

        // Ses réglages à lui d'abord : c'est pour eux qu'on ouvre un jump pad.
        if (entry != null)
            BuildOwnSettings(uid, entry);

        Section(Content, "Position");
        Vector(uid, "Déplacer", Axes, AxisTips, -500f, 500f, 0.1f, o => o.position, (o, v) => o.position = v);

        Section(Content, "Rotation");
        Vector(uid, "Tourner", Axes, new[] { "Basculer en avant", "Tourner sur place", "Pencher sur le côté" }, -180f, 180f, 1f,
            o => Signed(o.rotation), (o, v) => o.rotation = v);
        TurnButtons();

        if (entry != null && !entry.fixedSize)
            BuildSize(uid, entry);
        if (entry != null && entry.tintable)
            BuildColor(uid);

        BuildActions(entry == null || entry.maxCount == 0 || CreatorSession.CountOf(entry.id) < entry.maxCount);
    }

    void BuildOwnSettings(int uid, CatalogEntry entry)
    {
        if (entry.prefab == null)
            return;

        bool first = true;
        foreach (IMapConfigurable part in entry.prefab.GetComponentsInChildren<IMapConfigurable>(true))
        {
            foreach (ObjectSetting setting in part.Settings)
            {
                if (first)
                    Section(Content, "Réglages");
                first = false;

                ObjectSetting s = setting;
                float usual = part.GetSetting(s.key);
                Slider(Content, s.label, entry.Label + " : " + s.label.ToLowerInvariant(), s.min, s.max, s.step, s.unit,
                    () => Read(uid, o => o.settings != null && o.settings.TryGetValue(s.key, out float v) ? v : usual, usual),
                    v => Write(uid, o => (o.settings ?? (o.settings = new Dictionary<string, float>()))[s.key] = v), " " + uid)
                    .Accent(NeonStyle.Gold);
            }
        }

        if (first)
            return;

        if (entry.id == ObjectCatalog.JumpPad)
        {
            TextMeshProUGUI height = Note(Content, "");
            Follow(() =>
            {
                float force = OwnValue(uid, "force");
                height.Show(force > 0f && Map.rules.gravity > 0f);
                if (Map.rules.gravity > 0f)
                    height.text = "Envoie à environ " + NeonUI.Number(JumpPad.HeightFor(force, Map.rules.gravity), 0) + " m de haut.";
            });
        }

        NeonButton usualButton = NeonUI.Button(Content, "Valeurs d'origine",
            () => Edit(uid, "Valeurs d'origine", o => o.settings = null), ButtonStyle.Quiet, UiIcon.Undo).TextSize(20f).Height(42f);
        Follow(() => usualButton.Show(Read(uid, o => o.settings != null && o.settings.Count > 0, false)));
    }

    static float OwnValue(int uid, string key)
    {
        MapObject o = CreatorSession.Find(uid);
        if (o == null)
            return 0f;
        if (o.settings != null && o.settings.TryGetValue(key, out float chosen))
            return chosen;

        CatalogEntry entry = CreatorSession.EntryOf(o);
        IMapConfigurable part = entry != null && entry.prefab != null ? entry.prefab.GetComponentInChildren<IMapConfigurable>(true) : null;
        return part != null ? part.GetSetting(key) : 0f;
    }

    void BuildSize(int uid, CatalogEntry entry)
    {
        Section(Content, "Taille");
        if (entry.stretchable)
        {
            Vector(uid, "Redimensionner", Sizes, SizeTips, SmallestSize, BiggestSize, 0.25f, o => o.scale, (o, v) => o.scale = v);
            return;
        }

        // Une seule taille : un multiple de celle du catalogue, les proportions ne bougent pas.
        Vector3 usual = entry.defaultScale.x > 0.001f ? entry.defaultScale : Vector3.one;
        Slider(Content, "", "Redimensionner", 0.25f, 5f, 0.05f, "", () => Read(uid, o => o.scale.x / usual.x, 1f),
            v => Write(uid, o => o.scale = usual * v), " " + uid).ShowAs(v => "×\u00A0" + NeonUI.Number(v, 2));
    }

    void BuildColor(int uid)
    {
        Section(Content, "Couleur");
        NeonToggle follow = NeonUI.Toggle(Content, "Celle de l'ambiance", true, on =>
            Edit(uid, "Couleur de l'objet", o => o.color = on ? (Color?)null : Map.ambience.neon));
        NeonColorField color = ColorPick(Content, "", "Couleur de l'objet",
            () => Read(uid, o => o.color ?? Map.ambience.neon, Color.white), c => Write(uid, o => o.color = c), " " + uid);
        Follow(() =>
        {
            bool automatic = Read(uid, o => !o.color.HasValue, true);
            follow.SetValue(automatic, false);
            color.Show(!automatic);
        });
    }

    // ---------- Plusieurs objets ----------

    void BuildSeveral()
    {
        List<MapObject> objects = CreatorSession.SelectedObjects();
        NeonUI.Title(Content, objects.Count + " OBJETS", 40f, NeonStyle.Pink);

        Dictionary<string, int> kinds = new Dictionary<string, int>();
        foreach (MapObject o in objects)
        {
            CatalogEntry entry = CreatorSession.EntryOf(o);
            string label = entry != null ? entry.Label : "Objet inconnu";
            kinds.TryGetValue(label, out int count);
            kinds[label] = count + 1;
        }

        const int longest = 6;
        int lines = 0;
        string text = "";
        foreach (KeyValuePair<string, int> kind in kinds)
        {
            if (++lines > longest)
            {
                text += "\net d'autres...";
                break;
            }

            text += (lines > 1 ? "\n" : "") + kind.Value + " × " + kind.Key;
        }

        Note(Content, text);
        Section(Content, "Tourner ensemble");
        TurnButtons();
        BuildActions(true);
    }

    // ---------- Actions ----------

    void TurnButtons()
    {
        RectTransform row = NeonUI.Row(Content, 6f);
        foreach (int angle in new[] { -90, -45, 45, 90 })
        {
            int turn = angle;
            NeonUI.Button(row, (turn > 0 ? "+" : "-") + Mathf.Abs(turn) + "°", () => TurnSelection(turn)).TextSize(21f).Height(42f).FillWidth();
        }
    }

    /// <summary>Tourne la sélection autour de son centre, comme un seul bloc.</summary>
    static void TurnSelection(float angle)
    {
        List<MapObject> objects = CreatorSession.SelectedObjects();
        if (objects.Count == 0)
            return;

        CreatorSession.Change(objects.Count == 1 ? "Tourner" : "Tourner " + objects.Count + " objets", () =>
        {
            Vector3 center = Vector3.zero;
            foreach (MapObject o in objects)
                center += o.position / objects.Count;

            Quaternion turn = Quaternion.Euler(0f, angle, 0f);
            foreach (MapObject o in objects)
            {
                if (objects.Count > 1)
                    o.position = Tidy(center + turn * (o.position - center));

                // Un objet bien droit garde des angles simples ; penché, il faut le vrai calcul.
                bool upright = Mathf.Approximately(o.rotation.x, 0f) && Mathf.Approximately(o.rotation.z, 0f);
                o.rotation = upright
                    ? new Vector3(0f, Mathf.Repeat(o.rotation.y + angle, 360f), 0f)
                    : Tidy((turn * Quaternion.Euler(o.rotation)).eulerAngles);
            }
        });
    }

    // Au millimètre : sans ça, quelques tours laissent des 2,9999997 dans le fichier.
    static Vector3 Tidy(Vector3 v)
    {
        return new Vector3(Mathf.Round(v.x * 1000f) / 1000f, Mathf.Round(v.y * 1000f) / 1000f, Mathf.Round(v.z * 1000f) / 1000f);
    }

    void BuildActions(bool canDuplicate)
    {
        NeonUI.Space(Content, 6f);
        NeonButton copy = NeonUI.Button(Content, "DUPLIQUER", () =>
        {
            CreatorSession.DuplicateSelection(new Vector3(Mathf.Max(2f, CreatorSession.SnapStep), 0f, 0f));
        }, ButtonStyle.Normal, UiIcon.Copy).TextSize(23f).Height(48f).Tip("Ctrl + D");
        copy.interactable = canDuplicate;
        copy.ClickSound = SoundId.CreatorPlace;

        NeonUI.Button(Content, "SUPPRIMER", CreatorSession.DeleteSelection, ButtonStyle.Danger, UiIcon.Trash)
            .TextSize(23f).Height(48f).Tip("Suppr").ClickSound = SoundId.CreatorDelete;
    }

    // ---------- Lire et modifier l'objet ----------

    void Vector(int uid, string change, string[] letters, string[] tips, float min, float max, float step,
        Func<MapObject, Vector3> get, Action<MapObject, Vector3> set)
    {
        NumberBox[] boxes = NumberBox.Three(Content, letters, tips, AxisColors, min, max, step, (axis, value) => Edit(uid, change, o =>
        {
            Vector3 v = get(o);
            v[axis] = value;
            set(o, v);
        }, change + axis), CreatorSession.EndChange);

        Follow(() =>
        {
            Vector3 v = Read(uid, get, Vector3.zero);
            for (int i = 0; i < boxes.Length; i++)
                boxes[i].Show(v[i]);
        });
    }

    static Vector3 Signed(Vector3 angles)
    {
        return new Vector3(Mathf.DeltaAngle(0f, angles.x), Mathf.DeltaAngle(0f, angles.y), Mathf.DeltaAngle(0f, angles.z));
    }

    static T Read<T>(int uid, Func<MapObject, T> get, T otherwise)
    {
        MapObject o = CreatorSession.Find(uid);
        return o != null ? get(o) : otherwise;
    }

    // Dans un Change déjà commencé.
    static void Write(int uid, Action<MapObject> set)
    {
        MapObject o = CreatorSession.Find(uid);
        if (o != null)
            set(o);
    }

    // Rien si l'objet a disparu entre-temps : une saisie peut se terminer parce qu'on vient de le supprimer.
    static void Edit(int uid, string change, Action<MapObject> set, string mergeKey = null)
    {
        MapObject o = CreatorSession.Find(uid);
        if (o != null)
            CreatorSession.Change(change, () => set(o), mergeKey != null ? mergeKey + " " + uid : null);
    }
}
