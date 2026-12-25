using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>« Jouer » : la liste des maps à gauche, la fiche de la map choisie à droite.</summary>
public class PlayScreen : UiScreen
{
    const float DoubleClick = 0.4f;

    // La dernière map regardée reste choisie quand on revient.
    static string lastMapId;

    List<MapData> maps;
    readonly Dictionary<MapData, NeonButton> rows = new Dictionary<MapData, NeonButton>();
    MapData selected;
    float lastClick;
    bool shownBefore;

    NeonScroll list;
    NeonFrame sheet;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        lastMapId = null;
    }

    protected override void Build(RectTransform root)
    {
        MenuParts.Header(root, "JOUER", OnEscape);

        NeonFrame left = NeonUI.Panel(root).DockLeft(780f, MenuParts.Top, MenuParts.Bottom, MenuParts.Side);
        list = NeonUI.ScrollList(left, 10f).Stretch(20f, 18f, 12f, 18f);
        sheet = NeonUI.Panel(root, NeonStyle.Pink).Stretch(MenuParts.Side + 780f + 26f, MenuParts.Top, MenuParts.Side, MenuParts.Bottom);
        sheet.Corner = true;
        sheet.Slashes = 4;

        Fill();
    }

    // Au retour d'une page ouverte par-dessus, des maps ou des musiques ont pu changer.
    protected override void OnShown()
    {
        if (shownBefore)
            Fill();
        shownBefore = true;
    }

    protected override void OnHidden()
    {
        if (MenuAudio.Instance != null)
            MenuAudio.Instance.StopPreview();
    }

    protected override void OnEnter()
    {
        Play();
    }

    // ---------- La liste ----------

    void Fill()
    {
        maps = MapStorage.LoadAll();
        rows.Clear();
        list.Content.Clear();

        MenuParts.Section(list.Content, "Niveaux fournis");
        foreach (MapData map in maps)
        {
            if (map.builtIn)
                AddRow(map);
        }

        NeonUI.Space(list.Content, 6f);
        MenuParts.Section(list.Content, "Tes maps", NeonStyle.Pink);
        bool any = false;
        foreach (MapData map in maps)
        {
            if (map.builtIn)
                continue;
            any = true;
            AddRow(map);
        }

        if (!any)
            AddInvitation();
        AddProblems();

        string wanted = GameSession.Map != null && lastMapId == null ? GameSession.Map.id : lastMapId;
        MapData first = maps.Find(m => m.id == wanted) ?? (maps.Count > 0 ? maps[0] : null);
        Select(first, false);
        if (first != null && rows.TryGetValue(first, out NeonButton row))
            list.RevealSoon(row.Rect());
    }

    /// <summary>La map à montrer au retour d'une partie lancée depuis une autre page.</summary>
    public static void Remember(MapData map)
    {
        lastMapId = map.id;
    }

    void AddRow(MapData map)
    {
        SongInfo song = MusicLibrary.Find(map.music);
        bool broken = MenuParts.ProblemOf(map, song) != null;
        int best = BestScores.Get(map.id);

        NeonButton row = NeonUI.Button(list.Content, "", () => Click(map)).Height(88f);
        rows[map] = row;

        NeonUI.Picture(row.Body, null, MenuParts.ColorOf(map.difficulty)).DockLeft(6f, 14f, 14f, 14f);
        TextMeshProUGUI name = NeonUI.Label(row.Body, NeonUI.Plain(map.name), 30f).Stretch(36f, 8f, 200f, 38f);
        name.font = NeonStyle.TitleFont;
        NeonUI.Label(row.Body, broken ? "Musique à corriger" : NeonUI.Plain(song.title), 21f, broken ? NeonStyle.Danger : NeonStyle.TextDim)
            .Stretch(36f, 48f, 200f, 8f);

        if (broken)
        {
            NeonUI.Icon(row.Body, UiIcon.Warning, 34f, NeonStyle.Danger).Place(TextAnchor.MiddleRight, 26f, 0f, 34f, 34f);
            return;
        }

        TextMeshProUGUI score = NeonUI.Label(row.Body, best > 0 ? NeonUI.Number(best) : "à découvrir", best > 0 ? 28f : 20f, best > 0 ? NeonStyle.Gold : NeonStyle.TextDim);
        score.Place(TextAnchor.MiddleRight, 26f, 0f, 170f, 40f).alignment = TextAlignmentOptions.Right;
        if (best > 0)
            score.font = NeonStyle.TitleFont;
    }

    void AddInvitation()
    {
        NeonFrame card = NeonUI.Card(list.Content, 14f, 24f, NeonStyle.Pink);
        NeonUI.Paragraph(card, "Rien ici pour l'instant. Choisis une musique, le jeu s'occupe du reste : ta première map est prête en moins d'une minute.", 23f);
        NeonUI.Button(card, "CRÉER MA PREMIÈRE MAP", () => Open<NewMapScreen>(), ButtonStyle.Normal, UiIcon.Plus).Height(60f);
    }

    // Un fichier abîmé ne doit ni faire planter la page, ni disparaître sans un mot.
    void AddProblems()
    {
        if (MapStorage.Problems.Count == 0)
            return;

        int count = MapStorage.Problems.Count;
        string text = count > 1 ? count + " fichiers de maps à corriger" : "1 fichier de map à corriger";
        NeonUI.Space(list.Content, 6f);
        NeonUI.Button(list.Content, text, ShowProblems, ButtonStyle.Quiet, UiIcon.Warning).AlignLeft().Accent(NeonStyle.Gold);
    }

    static void ShowProblems()
    {
        Modal modal = Modal.Custom("Maps à corriger", 960f, 640f);
        NeonScroll scroll = NeonUI.ScrollList(modal.Content, 14f).FillHeight();
        foreach (string problem in MapStorage.Problems)
            NeonUI.Paragraph(scroll.Content, NeonUI.Plain(problem), 23f);
        modal.AddButton("Fermer", null, ButtonStyle.Quiet);
        modal.AddButton("Ouvrir le dossier", () => GameFolders.Open(GameFolders.Maps), ButtonStyle.Normal, false).IconKind = UiIcon.Folder;
    }

    // ---------- Choisir et jouer ----------

    void Click(MapData map)
    {
        bool again = selected == map && (UiRunner.KeyboardMode || Time.unscaledTime - lastClick < DoubleClick);
        lastClick = Time.unscaledTime;

        if (again)
            Play();
        else if (selected != map)
            Select(map, true);
    }

    void Select(MapData map, bool byPlayer)
    {
        selected = map;
        foreach (KeyValuePair<MapData, NeonButton> row in rows)
            row.Value.Lit = row.Key == map;

        if (map == null)
        {
            sheet.Clear();
            return;
        }

        if (byPlayer)
            lastMapId = map.id;

        SongInfo song = MusicLibrary.Find(map.music);
        ShowSheet(map, song);
        if (MenuAudio.Instance != null)
            MenuAudio.Instance.Preview(song, byPlayer ? 0.35f : 0.9f);
    }

    void Play()
    {
        if (selected == null || SceneChanger.Busy)
            return;

        if (MenuParts.ProblemOf(selected, MusicLibrary.Find(selected.music)) != null)
        {
            Sfx.Play(SoundId.UiError);
            return;
        }

        lastMapId = selected.id;
        GameSession.Play(selected);
    }

    // ---------- La fiche ----------

    void ShowSheet(MapData map, SongInfo song)
    {
        sheet.Clear();
        string problem = MenuParts.ProblemOf(map, song);

        RectTransform column = NeonUI.Column(sheet, 14f).Stretch(44f, 34f, 44f, 150f);
        NeonUI.Title(column, NeonUI.Plain(map.name), 62f).Shrink(34f).Height(76f);

        RectTransform music = NeonUI.Row(column, 12f);
        NeonUI.Icon(music, UiIcon.Music, 28f, NeonStyle.Cyan);
        NeonUI.Label(music, song != null ? NeonUI.Plain(song.title) : "Musique introuvable", 27f, song != null ? NeonStyle.Text : NeonStyle.Danger).FillWidth();
        if (song != null && song.IsPlayable)
        {
            NeonUI.Label(music, MenuParts.LengthOf(song), 24f, NeonStyle.TextDim);
            PreviewButton.Create(music, song);
        }

        NeonUI.Separator(column);

        if (problem != null)
        {
            ShowProblem(column, problem);
        }
        else
        {
            ShowNumbers(column, map, song);
            NeonUI.Space(column, 4f);
            BeatMixBar.Create(column, song);
            NeonUI.Space(column, 4f);
            ShowBest(column, map, song);
            if (song.warnings.Count > 0)
                NeonUI.Paragraph(column, NeonUI.Plain(song.warnings[0]), 20f, NeonStyle.Gold);
        }

        NeonButton play = NeonUI.Button(sheet, "JOUER", Play, ButtonStyle.Primary, UiIcon.Play).TextSize(48f);
        play.DockBottom(100f, 44f, 34f, 44f);
        play.interactable = problem == null;
        UiReveal.Cascade(sheet, 0f, 0.02f);
    }

    static void ShowNumbers(Component column, MapData map, SongInfo song)
    {
        RectTransform row = NeonUI.Row(column, 14f);
        Number(row, "Difficulté", MapRules.NameOf(map.difficulty), MenuParts.ColorOf(map.difficulty));
        Number(row, "Objectif", NeonUI.Number(MapRules.RequiredScore(map, song.beats)), NeonStyle.Text);
        Number(row, "Beats", NeonUI.Number(song.beats.Count), NeonStyle.Text);
        Number(row, "Vies", map.rules.health.ToString(), NeonStyle.Text);
    }

    static void Number(Component row, string label, string value, Color color)
    {
        NeonFrame box = NeonUI.Panel(row).FillWidth().Height(108f);
        box.GlowStrength = 0.1f;
        NeonUI.Label(box, label, 21f, NeonStyle.TextDim).DockTop(30f, 18f, 12f, 10f);
        TextMeshProUGUI number = NeonUI.Label(box, value, 38f, color).DockBottom(54f, 18f, 8f, 10f);
        number.font = NeonStyle.TitleFont;
        number.Shrink(22f);
    }

    static void ShowBest(Component column, MapData map, SongInfo song)
    {
        int best = BestScores.Get(map.id);
        int required = MapRules.RequiredScore(map, song.beats);
        bool reached = best > 0 && best >= required;

        RectTransform row = NeonUI.Row(column, 14f);
        NeonUI.Icon(row, reached ? UiIcon.Star : UiIcon.Target, 34f, best > 0 ? NeonStyle.Gold : NeonStyle.TextDim);
        NeonUI.Label(row, "Meilleur score", 25f);
        NeonUI.Space(row);
        TextMeshProUGUI score = NeonUI.Label(row, best > 0 ? NeonUI.Number(best) : "aucun, pour l'instant", best > 0 ? 40f : 24f, best > 0 ? NeonStyle.Gold : NeonStyle.TextDim);
        if (best > 0)
            score.font = NeonStyle.TitleFont;

        if (best > 0 && required > 0)
        {
            NeonUI.ProgressBar(column, Mathf.Clamp01(best / (float)required), reached ? NeonStyle.Gold : NeonStyle.Pink, 18f);
            NeonUI.Label(column, reached ? "Objectif atteint. Fais mieux." : "Encore " + NeonUI.Number(required - best) + " points pour gagner cette map.", 21f, NeonStyle.TextDim);
        }
    }

    void ShowProblem(Component column, string problem)
    {
        NeonFrame card = NeonUI.Card(column, 16f, 26f, NeonStyle.Danger);
        RectTransform title = NeonUI.Row(card, 14f);
        NeonUI.Icon(title, UiIcon.Warning, 34f, NeonStyle.Danger);
        NeonUI.Heading(title, "Injouable pour l'instant", NeonStyle.Danger);
        NeonUI.Paragraph(card, NeonUI.Plain(problem), 24f);

        RectTransform buttons = NeonUI.Row(card, 14f);
        NeonUI.Button(buttons, "Ouvrir le dossier", MenuParts.OpenMusicFolder, ButtonStyle.Normal, UiIcon.Folder);
        NeonUI.Button(buttons, "Actualiser", () =>
        {
            lastMapId = selected.id;
            MenuParts.RefreshMusic();
            Fill();
        }, ButtonStyle.Normal, UiIcon.Refresh);
    }
}
