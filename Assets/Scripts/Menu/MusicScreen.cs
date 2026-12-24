using System.Linq;
using UnityEngine;

/// <summary>« Mes musiques » : ce que le jeu a trouvé dans le dossier, et quoi corriger quand un morceau ne marche pas.</summary>
public class MusicScreen : UiScreen
{
    // Dans l'ordre de BeatActions.All.
    static readonly string[] What = { "tirer", "dash", "finisher", "flammes (long son)", "tronçonneuse (long son)" };

    NeonScroll list;

    protected override void Build(RectTransform root)
    {
        RectTransform header = MenuParts.Header(root, "MES MUSIQUES", OnEscape, NeonStyle.Cyan);
        NeonUI.Button(header, "ACTUALISER", Refresh, ButtonStyle.Normal, UiIcon.Refresh).Height(60f);
        NeonUI.Button(header, "OUVRIR LE DOSSIER", MenuParts.OpenMusicFolder, ButtonStyle.Primary, UiIcon.Folder).Height(60f);

        NeonFrame panel = NeonUI.Panel(root).Stretch(MenuParts.Side, MenuParts.Top, MenuParts.Side + 556f, MenuParts.Bottom);
        list = NeonUI.ScrollList(panel, 10f).Stretch(24f, 20f, 14f, 20f);

        NeonFrame help = NeonUI.Panel(root, NeonStyle.Cyan).DockRight(530f, MenuParts.Top, MenuParts.Bottom, MenuParts.Side);
        help.Corner = true;
        RectTransform column = NeonUI.Column(NeonUI.ScrollList(help).Stretch(30f, 28f, 20f, 24f).Content, 18f);
        NeonUI.Heading(column, "Ajouter un morceau");
        Step(column, "1", "Ouvre le dossier et crée un sous-dossier au nom du morceau.");
        Step(column, "2", "Mets-y le fichier audio : .mp3, .ogg ou .wav.");
        Step(column, "3", "Ajoute le .txt des beats : une piste de labels exportée depuis Audacity.");
        Step(column, "4", "Reviens ici et clique sur Actualiser.");
        NeonUI.Separator(column, NeonStyle.Cyan);
        NeonUI.Heading(column, "Les labels");
        string[] labels = { "Shoot", "Dash", "Finisher", "Scream", "Chainsaw" };
        for (int i = 0; i < labels.Length; i++)
        {
            RectTransform row = NeonUI.Row(column, 14f);
            NeonUI.Picture(row, NeonSprites.Circle, GameSettings.ColorOf(BeatActions.All[i])).Width(18f).Height(18f);
            NeonUI.Label(row, labels[i], 24f).Width(120f);
            NeonUI.Label(row, What[i], 22f, NeonStyle.TextDim).FillWidth();
        }
        NeonUI.Paragraph(column, "Pour Scream et Chainsaw, étire le label sur toute la durée du son. Le fichier LISEZ-MOI du dossier explique tout, pas à pas.", 21f);

        Fill();
    }

    static void Step(Component column, string number, string text)
    {
        RectTransform row = NeonUI.Row(column, 16f, TextAnchor.UpperLeft);
        NeonUI.Title(row, number, 34f, NeonStyle.Pink).Width(28f);
        NeonUI.Paragraph(row, text, 23f).FillWidth();
    }

    protected override void OnHidden()
    {
        if (MenuAudio.Instance != null)
            MenuAudio.Instance.StopPreview();
    }

    void Refresh()
    {
        if (MenuAudio.Instance != null)
            MenuAudio.Instance.StopPreview();
        MenuParts.RefreshMusic();
        Fill();
    }

    void Fill()
    {
        list.Content.Clear();

        // Ce qui demande une correction passe devant : c'est pour ça qu'on ouvre cette page.
        foreach (SongInfo song in MusicLibrary.Songs.OrderBy(s => s.IsPlayable ? 1 : 0).ThenBy(s => s.builtIn != null ? 1 : 0))
            AddCard(song);

        if (MusicLibrary.Songs.Count == 0)
            NeonUI.Paragraph(list.Content, "Le dossier est vide. Suis les étapes à droite pour ajouter ton premier morceau.", 24f);
    }

    void AddCard(SongInfo song)
    {
        bool ready = song.IsPlayable;
        bool warned = ready && song.warnings.Count > 0;
        Color state = !ready ? NeonStyle.Danger : warned ? NeonStyle.Gold : NeonStyle.Success;

        NeonFrame card = NeonUI.Card(list.Content, 8f, 18f, ready ? (Color?)null : NeonStyle.Danger);
        card.GlowStrength = 0.12f;
        RectTransform row = NeonUI.Row(card, 14f);
        NeonUI.Icon(row, ready && !warned ? UiIcon.Check : UiIcon.Warning, 30f, state);
        NeonUI.Label(row, NeonUI.Plain(song.title), 28f).FillWidth();
        if (ready)
        {
            NeonUI.Label(row, MenuParts.LengthOf(song) + "  -  " + MenuParts.Beats(song.beats.Count), 22f, NeonStyle.TextDim);
            PreviewButton.Create(row, song);
        }

        foreach (string text in song.errors)
            NeonUI.Paragraph(card, NeonUI.Plain(text), 22f, Color.Lerp(NeonStyle.Danger, NeonStyle.Text, 0.35f));
        foreach (string text in song.warnings)
            NeonUI.Paragraph(card, NeonUI.Plain(text), 21f, Color.Lerp(NeonStyle.Gold, NeonStyle.Text, 0.3f));
    }
}
