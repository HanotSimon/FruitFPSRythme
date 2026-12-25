using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>La bibliothèque de musiques du créateur : écouter, choisir, et voir ce qui cloche dans son dossier.</summary>
public class SongLibrary : UiScreen
{
    readonly Dictionary<SongInfo, NeonButton> rows = new Dictionary<SongInfo, NeonButton>();

    SongInfo chosen;
    NeonScroll list;
    NeonButton use;

    protected override bool HidesPrevious => false;

    public static void Open()
    {
        // Le lecteur d'extraits du menu, sans sa musique : dans le créateur, on travaille au calme.
        if (MenuAudio.Instance == null)
            MenuAudio.Create(null, 100f);
        UiScreen.Open<SongLibrary>();
    }

    protected override void Build(RectTransform root)
    {
        NeonUI.Veil(root, 0.72f);
        NeonFrame panel = NeonUI.Panel(root, NeonStyle.Cyan).Place(TextAnchor.MiddleCenter, 0f, 0f, 1180f, 880f);
        panel.Slashes = 4;

        RectTransform header = NeonUI.Row(panel, 14f).DockTop(60f, 36f, 28f, 28f);
        NeonUI.Title(header, "MUSIQUES", 46f, NeonStyle.Cyan);
        NeonUI.Space(header);
        NeonUI.Button(header, "Ouvrir le dossier", MenuParts.OpenMusicFolder, ButtonStyle.Normal, UiIcon.Folder)
            .Tip("Un sous-dossier par morceau : le fichier audio et le .txt des beats exporté d'Audacity.");
        NeonUI.Button(header, "Actualiser", Reload, ButtonStyle.Normal, UiIcon.Refresh);
        NeonUI.IconButton(header, UiIcon.Cross, OnEscape, "Fermer (Échap)", ButtonStyle.Quiet).ClickSound = SoundId.UiBack;

        list = NeonUI.ScrollList(panel, 10f).Stretch(28f, 108f, 18f, 120f);

        RectTransform footer = NeonUI.Row(panel, 14f, TextAnchor.MiddleRight).DockBottom(68f, 36f, 28f, 36f);
        NeonUI.Button(footer, "Annuler", OnEscape, ButtonStyle.Quiet).ClickSound = SoundId.UiBack;
        use = NeonUI.Button(footer, "UTILISER CETTE MUSIQUE", Use, ButtonStyle.Primary, UiIcon.Check).TextSize(30f).Height(66f);

        Fill(CreatorSession.Map.music);
    }

    protected override void OnHidden()
    {
        if (MenuAudio.Instance != null)
            MenuAudio.Instance.StopPreview();
    }

    protected override void OnEnter()
    {
        Use();
    }

    // ---------- La liste ----------

    void Fill(string wanted)
    {
        rows.Clear();
        list.Content.Clear();

        // Les morceaux du joueur d'abord, ceux à corriger ensuite, ceux du jeu à la fin.
        foreach (SongInfo song in MusicLibrary.Songs.OrderBy(s => s.builtIn != null ? 2 : s.IsPlayable ? 0 : 1))
        {
            if (song.IsPlayable)
                AddSong(song);
            else
                AddBroken(song);
        }

        if (MusicLibrary.Songs.Count == 0)
            NeonUI.Paragraph(list.Content, "Aucune musique pour l'instant. Ouvre le dossier, crée un sous-dossier avec un fichier audio et le .txt de ses beats, puis clique sur Actualiser.", 25f);

        SongInfo current = rows.Keys.FirstOrDefault(s => s.id == wanted);
        Pick(current, false);
        if (current != null)
            list.RevealSoon(rows[current].Rect());
    }

    void AddSong(SongInfo song)
    {
        bool warned = song.warnings.Count > 0;
        NeonButton row = NeonUI.Button(list.Content, "", () => Pick(song, true)).Accent(NeonStyle.Cyan).Height(80f);
        rows[song] = row;

        NeonUI.Icon(row.Body, UiIcon.Music, 32f, NeonStyle.Cyan).Place(TextAnchor.MiddleLeft, 22f, 0f, 32f, 32f);
        NeonUI.Label(row.Body, NeonUI.Plain(song.title), 28f).Stretch(74f, 8f, 170f, 36f);
        NeonUI.Label(row.Body, MenuParts.LengthOf(song) + "  -  " + MenuParts.Beats(song.beats.Count) + (song.builtIn != null ? "  -  fournie avec le jeu" : ""),
            21f, NeonStyle.TextDim).Stretch(74f, 44f, 170f, 6f);
        PreviewButton.Create(row.Body, song).Place(TextAnchor.MiddleRight, 18f, 0f, 54f, 54f);

        if (warned)
        {
            NeonUI.Icon(row.Body, UiIcon.Warning, 30f, NeonStyle.Gold).Place(TextAnchor.MiddleRight, 92f, 0f, 30f, 30f);
            row.Tip(NeonUI.Plain(string.Join("\n", song.warnings)));
        }
    }

    // Une musique abîmée ne se choisit pas : on dit clairement quoi corriger.
    void AddBroken(SongInfo song)
    {
        NeonFrame card = NeonUI.Card(list.Content, 6f, 16f, NeonStyle.Danger);
        card.GlowStrength = 0.1f;
        RectTransform title = NeonUI.Row(card, 14f);
        NeonUI.Icon(title, UiIcon.Warning, 28f, NeonStyle.Danger);
        NeonUI.Label(title, NeonUI.Plain(song.title), 27f).FillWidth();
        NeonUI.Label(title, "à corriger", 21f, NeonStyle.Danger);
        foreach (string error in song.errors)
            NeonUI.Paragraph(card, NeonUI.Plain(error), 22f, Color.Lerp(NeonStyle.Danger, NeonStyle.Text, 0.4f));
    }

    void Reload()
    {
        if (MenuAudio.Instance != null)
            MenuAudio.Instance.StopPreview();
        string wanted = chosen != null ? chosen.id : CreatorSession.Map.music;
        MenuParts.RefreshMusic();
        Fill(wanted);
    }

    // ---------- Choisir ----------

    void Pick(SongInfo song, bool listen)
    {
        chosen = song;
        foreach (KeyValuePair<SongInfo, NeonButton> row in rows)
            row.Value.Lit = row.Key == song;
        use.interactable = song != null;

        if (listen && MenuAudio.Instance != null)
            MenuAudio.Instance.Preview(song, 0.2f, message => Toast.Error(message));
    }

    void Use()
    {
        if (chosen == null || IsClosing)
            return;

        string id = chosen.id;
        if (CreatorSession.Map.music != id)
        {
            bool manual = !CreatorSession.Map.rules.autoScore;
            CreatorSession.Change("Musique : " + NeonUI.Plain(chosen.title), () =>
            {
                CreatorSession.Map.music = id;
                // Un score réglé pour 300 beats serait impossible à atteindre sur un morceau de 40.
                CreatorSession.Map.rules.autoScore = true;
                CreatorSession.Map.rules.requiredScore = 0;
            });

            if (manual)
                Toast.Info("Le score à atteindre suit maintenant la nouvelle musique.");
        }

        Close();
    }
}
