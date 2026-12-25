using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>« Création de maps » : en créer une, et ranger les siennes.</summary>
public class CreationScreen : UiScreen
{
    NeonScroll list;
    bool shownBefore;

    protected override void Build(RectTransform root)
    {
        RectTransform header = MenuParts.Header(root, "CRÉATION DE MAPS", OnEscape);
        NeonUI.IconButton(header, UiIcon.Folder, () => GameFolders.Open(GameFolders.Maps), "Ouvrir le dossier des maps : un fichier par map, à envoyer à tes amis (et la Corbeille)");
        NeonUI.Button(header, "MES MUSIQUES", () => Open<MusicScreen>(), ButtonStyle.Normal, UiIcon.Music).Height(60f)
            .Tip("Les morceaux du dossier Musiques : écouter, ajouter, corriger");

        NeonUI.Button(root, "NOUVELLE MAP", () => Open<NewMapScreen>(), ButtonStyle.Primary, UiIcon.Plus).TextSize(44f)
            .DockTop(104f, MenuParts.Side, MenuParts.Top, MenuParts.Side);

        NeonFrame panel = NeonUI.Panel(root).Stretch(MenuParts.Side, MenuParts.Top + 130f, MenuParts.Side, MenuParts.Bottom);
        list = NeonUI.ScrollList(panel, 10f).Stretch(24f, 20f, 14f, 20f);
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

    void Fill()
    {
        List<MapData> maps = MapStorage.LoadAll();
        list.Content.Clear();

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
            NeonUI.Paragraph(list.Content, "Aucune map pour l'instant. « Nouvelle map » t'en prépare une complète, déjà jouable : il te reste à la rendre folle.", 24f);

        foreach (string problem in MapStorage.Problems)
            NeonUI.Paragraph(list.Content, NeonUI.Plain(problem), 21f, NeonStyle.Gold);

        NeonUI.Space(list.Content, 10f);
        MenuParts.Section(list.Content, "Niveaux fournis");
        foreach (MapData map in maps)
        {
            if (map.builtIn)
                AddRow(map);
        }
    }

    void AddRow(MapData map)
    {
        SongInfo song = MusicLibrary.Find(map.music);
        string problem = MenuParts.ProblemOf(map, song);

        NeonFrame card = NeonUI.Panel(list.Content).Height(88f);
        card.GlowStrength = 0.12f;
        NeonUI.Picture(card, null, MenuParts.ColorOf(map.difficulty)).DockLeft(6f, 14f, 14f, 14f);

        RectTransform row = NeonUI.Row(card, 12f).Stretch(36f, 0f, 20f, 0f);
        RectTransform texts = NeonUI.Column(row, 0f).FillWidth();
        TextMeshProUGUI name = NeonUI.Label(texts, NeonUI.Plain(map.name), 30f).Height(38f);
        name.font = NeonStyle.TitleFont;
        NeonUI.Label(texts, problem != null ? "Musique à corriger" : NeonUI.Plain(song.title) + "  -  " + MapRules.NameOf(map.difficulty),
            21f, problem != null ? NeonStyle.Danger : NeonStyle.TextDim).Height(28f);

        if (problem != null)
            NeonUI.Icon(row, UiIcon.Warning, 32f, NeonStyle.Danger).Tip(problem);

        if (map.builtIn)
        {
            NeonUI.Button(row, "Dupliquer pour modifier", () => EditCopy(map), ButtonStyle.Normal, UiIcon.Copy);
            return;
        }

        NeonButton play = NeonUI.IconButton(row, UiIcon.Play, () => { PlayScreen.Remember(map); GameSession.Play(map); }, "Jouer");
        play.interactable = problem == null;
        NeonUI.Button(row, "Modifier", () => GameSession.OpenCreator(map), ButtonStyle.Normal, UiIcon.Pencil).Accent(NeonStyle.Pink);
        NeonUI.IconButton(row, UiIcon.Copy, () => Duplicate(map), "Dupliquer");
        NeonUI.IconButton(row, UiIcon.Trash, () => AskDelete(map), "Supprimer", ButtonStyle.Danger);
    }

    // ---------- Actions ----------

    static void EditCopy(MapData map)
    {
        MapData copy = MapStorage.Duplicate(map, out string error);
        if (error != null)
            Modal.Message("Copie impossible", NeonUI.Plain(error));
        else
            GameSession.OpenCreator(copy);
    }

    void Duplicate(MapData map)
    {
        MapData copy = MapStorage.Duplicate(map, out string error);
        if (error != null)
        {
            Modal.Message("Copie impossible", NeonUI.Plain(error));
            return;
        }

        Toast.Success("« " + NeonUI.Plain(copy.name) + " » est prête.");
        Fill();
        list.ScrollToTop();     // la dernière modifiée est toujours la première
    }

    void AskDelete(MapData map)
    {
        Modal.Confirm("Supprimer cette map ?",
            "« " + NeonUI.Plain(map.name) + " » part dans le dossier Corbeille, à côté de tes maps. Tu pourras l'y récupérer à la main.",
            "SUPPRIMER", () => Delete(map), true);
    }

    void Delete(MapData map)
    {
        string error = MapStorage.Delete(map);
        if (error != null)
            Modal.Message("Suppression impossible", NeonUI.Plain(error));
        else
            Toast.Info("« " + NeonUI.Plain(map.name) + " » est à la corbeille.");
        Fill();
    }
}
