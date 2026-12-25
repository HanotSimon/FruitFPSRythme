using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// « Nouvelle map » : une musique, un nom, une difficulté, et c'est jouable.
/// Tout est déjà rempli : deux clics suffisent.
/// </summary>
public class NewMapScreen : UiScreen
{
    static readonly Difficulty[] Levels = { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Hell };
    static readonly string[] LevelHints =
    {
        "Huit vies, et le rythme pardonne beaucoup.",
        "Cinq vies. Il faut suivre le tempo.",
        "Quatre vies, plus de fruits, moins de marge.",
        "Trois vies. Précision de machine, foule en furie."
    };

    readonly Dictionary<SongInfo, NeonButton> rows = new Dictionary<SongInfo, NeonButton>();
    readonly List<NeonButton> levelButtons = new List<NeonButton>();
    readonly List<NeonButton> actions = new List<NeonButton>();

    SongInfo song;
    Difficulty difficulty = Difficulty.Normal;
    NeonScroll list;
    NeonTextField nameField;
    TMPro.TextMeshProUGUI hint;

    protected override void Build(RectTransform root)
    {
        MenuParts.Header(root, "NOUVELLE MAP", OnEscape);

        // 1. La musique, à gauche
        NeonFrame left = NeonUI.Panel(root).DockLeft(900f, MenuParts.Top, MenuParts.Bottom, MenuParts.Side);
        Step(left, "1", "Choisis ta musique");
        list = NeonUI.ScrollList(left, 8f).Stretch(24f, 92f, 14f, 104f);
        RectTransform folder = NeonUI.Row(left, 14f).DockBottom(60f, 24f, 24f, 24f);
        NeonUI.Button(folder, "Ajouter une musique", () => Open<MusicScreen>(), ButtonStyle.Normal, UiIcon.Plus)
            .Tip("Comment ajouter tes propres morceaux");
        NeonUI.Button(folder, "Actualiser", Refresh, ButtonStyle.Quiet, UiIcon.Refresh);

        // 2 et 3. Le reste, à droite
        NeonFrame right = NeonUI.Panel(root, NeonStyle.Pink).Stretch(MenuParts.Side + 900f + 26f, MenuParts.Top, MenuParts.Side, MenuParts.Bottom);
        right.Corner = true;
        Step(right, "2", "Donne-lui un nom");
        nameField = NeonUI.TextField(right, "", FreeName(), null, "Ma map", 40).DockTop(64f, 30f, 92f, 30f);

        RectTransform third = NeonUI.NewRect("Difficulté", right).DockTop(260f, 0f, 186f, 0f);
        Step(third, "3", "Choisis la difficulté");
        RectTransform levels = NeonUI.Row(third, 10f).DockTop(64f, 30f, 92f, 30f);
        foreach (Difficulty level in Levels)
        {
            Difficulty chosen = level;
            levelButtons.Add(NeonUI.Button(levels, MapRules.NameOf(level), () => SetDifficulty(chosen))
                .Accent(MenuParts.ColorOf(level)).TextSize(24f).Height(64f).FillWidth());
        }
        hint = NeonUI.Label(third, "", 22f, NeonStyle.TextDim).DockTop(32f, 30f, 170f, 30f);

        RectTransform buttons = NeonUI.Column(right, 14f).DockBottom(322f, 30f, 30f, 30f);
        actions.Add(NeonUI.Button(buttons, "JOUER TOUT DE SUITE", () => Create(CreateMap, false), ButtonStyle.Primary, UiIcon.Play).TextSize(38f).Height(100f));
        actions.Add(NeonUI.Button(buttons, "MODIFIER", () => Create(CreateMap, true), ButtonStyle.Normal, UiIcon.Pencil).TextSize(34f).Height(84f)
            .Tip("Ouvre la map dans le créateur : arène, objets, ambiance, fruits, règles"));
        actions.Add(NeonUI.Button(buttons, "SURPRENDS-MOI", () => Create(CreateSurprise, false), ButtonStyle.Normal, UiIcon.Dice).Accent(NeonStyle.Gold).TextSize(28f).Height(68f)
            .Tip("Une arène inventée au hasard sur cette musique, et on joue"));

        FillSongs();
        SetDifficulty(Difficulty.Normal);
    }

    static void Step(Component panel, string number, string text)
    {
        RectTransform row = NeonUI.Row(panel, 16f).DockTop(48f, 26f, 26f, 26f);
        NeonUI.Title(row, number, 46f, NeonStyle.Pink);
        NeonUI.Label(row, text, 30f);
    }

    protected override void OnHidden()
    {
        if (MenuAudio.Instance != null)
            MenuAudio.Instance.StopPreview();
    }

    // Au retour de « Mes musiques », la liste a pu changer.
    protected override void OnShown()
    {
        if (rows.Count != MusicLibrary.Songs.Count || rows.Keys.Any(s => !MusicLibrary.Songs.Contains(s)))
            FillSongs();
    }

    // ---------- La musique ----------

    void FillSongs()
    {
        string wanted = song?.id;
        rows.Clear();
        list.Content.Clear();
        song = null;

        // Les morceaux du joueur d'abord : il vient de les ajouter. Ceux à corriger, à la fin.
        foreach (SongInfo s in MusicLibrary.Songs.OrderBy(s => s.IsPlayable ? 0 : 1).ThenBy(s => s.builtIn != null ? 1 : 0))
            AddRow(s);

        SongInfo first = rows.Keys.FirstOrDefault(s => s.id == wanted && s.IsPlayable) ?? rows.Keys.FirstOrDefault(s => s.IsPlayable);
        if (first == null)
            NeonUI.Paragraph(list.Content, "Aucune musique jouable. Clique sur « Ajouter une musique » pour voir comment faire.", 24f, NeonStyle.Gold);

        Select(first, false);
    }

    void AddRow(SongInfo s)
    {
        NeonButton row = NeonUI.Button(list.Content, "", () => Select(s, true)).Height(78f);
        rows[s] = row;

        NeonUI.Icon(row.Body, s.IsPlayable ? UiIcon.Music : UiIcon.Warning, 32f, s.IsPlayable ? NeonStyle.Cyan : NeonStyle.Danger)
            .Place(TextAnchor.MiddleLeft, 20f, 0f, 32f, 32f);
        NeonUI.Label(row.Body, NeonUI.Plain(s.title), 27f).Stretch(70f, 8f, 90f, 34f);
        NeonUI.Label(row.Body, s.IsPlayable ? MenuParts.LengthOf(s) + "  -  " + MenuParts.Beats(s.beats.Count) : NeonUI.Plain(s.errors[0]), 20f,
            s.IsPlayable ? NeonStyle.TextDim : NeonStyle.Danger).Stretch(70f, 42f, 90f, 6f);

        if (s.IsPlayable)
            PreviewButton.Create(row.Body, s).Place(TextAnchor.MiddleRight, 16f, 0f, 52f, 52f);
        else
            row.Tip(s.errors[0]);
        row.interactable = s.IsPlayable;
    }

    void Select(SongInfo s, bool listen)
    {
        song = s;
        foreach (KeyValuePair<SongInfo, NeonButton> row in rows)
            row.Value.Lit = row.Key == s;
        foreach (NeonButton action in actions)
            action.interactable = s != null;

        if (listen && MenuAudio.Instance != null)
            MenuAudio.Instance.Preview(s, 0.2f, message => Toast.Error(message));
    }

    void Refresh()
    {
        MenuParts.RefreshMusic();
        FillSongs();
    }

    // ---------- Le nom et la difficulté ----------

    // « Ma map 1 », ou le premier numéro libre.
    static string FreeName()
    {
        HashSet<string> used = new HashSet<string>(MapStorage.LoadAll().Select(m => m.name), StringComparer.CurrentCultureIgnoreCase);
        int number = 1;
        while (used.Contains("Ma map " + number))
            number++;
        return "Ma map " + number;
    }

    void SetDifficulty(Difficulty level)
    {
        difficulty = level;
        for (int i = 0; i < Levels.Length; i++)
        {
            levelButtons[i].Lit = Levels[i] == level;
            if (Levels[i] == level)
                hint.text = LevelHints[i];
        }
    }

    // ---------- Créer ----------

    MapData CreateMap(string mapName)
    {
        MapData map = MapTemplates.CreateDefault(mapName, song.id);
        MapRules.ApplyDifficulty(map, difficulty);
        return map;
    }

    MapData CreateSurprise(string mapName)
    {
        Sfx.Play(SoundId.CreatorSurprise);
        return RandomMapGenerator.Generate(UnityEngine.Random.Range(1, int.MaxValue), mapName, song.id, difficulty);
    }

    void Create(Func<string, MapData> make, bool edit)
    {
        if (song == null || SceneChanger.Busy)
            return;

        string mapName = nameField.Value.Trim();
        MapData map = make(mapName.Length > 0 ? mapName : FreeName());

        string error = MapStorage.Save(map);
        if (error != null)
        {
            Modal.Message("Map non enregistrée", NeonUI.Plain(error));
            return;
        }

        PlayScreen.Remember(map);
        if (edit)
            GameSession.OpenCreator(map);
        else
            GameSession.Play(map);
    }
}
