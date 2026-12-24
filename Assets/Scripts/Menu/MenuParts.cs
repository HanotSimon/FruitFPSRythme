using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Les morceaux d'interface communs à plusieurs pages du menu.</summary>
public static class MenuParts
{
    /// <summary>Marge à gauche et à droite des pages, en px.</summary>
    public const float Side = 90f;
    /// <summary>Hauteur prise par l'en-tête.</summary>
    public const float Top = 150f;
    public const float Bottom = 56f;

    /// <summary>Le haut d'une page : voile, bouton retour et titre. Ajouter d'autres boutons dans la ligne renvoyée les cale à droite.</summary>
    public static RectTransform Header(RectTransform root, string title, Action back, Color? neon = null)
    {
        NeonUI.Veil(root, 0.68f);
        RectTransform row = NeonUI.Row(root, 22f).DockTop(84f, Side, 40f, Side);
        NeonUI.IconButton(row, UiIcon.Left, back, "Retour (Échap)", ButtonStyle.Normal, 60f).ClickSound = SoundId.UiBack;
        NeonUI.Title(row, title, 64f, neon);
        NeonUI.Space(row);
        return row;
    }

    /// <summary>Un nom qui peut être très long : il rétrécit, puis se coupe.</summary>
    public static T Shrink<T>(this T text, float smallest) where T : TMP_Text
    {
        text.enableAutoSizing = true;
        text.fontSizeMax = text.fontSize;
        text.fontSizeMin = smallest;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        return text;
    }

    public static T Centered<T>(this T text) where T : TMP_Text
    {
        text.alignment = TextAlignmentOptions.Center;
        return text;
    }

    public static Color ColorOf(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Easy: return NeonStyle.Green;
            case Difficulty.Hard: return NeonStyle.Orange;
            case Difficulty.Hell: return NeonStyle.Danger;
            default: return NeonStyle.Cyan;
        }
    }

    /// <summary>« 128 beats », « 1 beat »</summary>
    public static string Beats(int count)
    {
        return NeonUI.Number(count) + (count > 1 ? " beats" : " beat");
    }

    /// <summary>« Durée inconnue » tant que la musique d'un dossier n'a pas été ouverte.</summary>
    public static string LengthOf(SongInfo song)
    {
        if (song == null || song.duration <= 0f)
            return "durée inconnue";
        return NeonUI.Duration(song.duration);
    }

    /// <summary>Ce qui empêche de jouer cette map, ou null si tout va bien.</summary>
    public static string ProblemOf(MapData map, SongInfo song)
    {
        if (song == null)
        {
            return string.IsNullOrEmpty(map.music)
                ? "Aucune musique n'est choisie pour cette map. Ouvre-la dans le créateur et choisis-en une."
                : $"La musique « {NameIn(map.music)} » est introuvable. Remets son dossier dans Musiques, puis clique sur Actualiser.";
        }

        return song.IsPlayable ? null : song.errors[0];
    }

    // « dossier/Mon morceau » : le joueur ne connaît que « Mon morceau ».
    static string NameIn(string musicId)
    {
        int slash = musicId.IndexOf('/');
        return slash >= 0 ? musicId.Substring(slash + 1) : musicId;
    }

    /// <summary>Un titre de groupe dans une liste.</summary>
    public static void Section(Component list, string text, Color? color = null)
    {
        NeonUI.Heading(list, text, color).Height(40f);
    }

    /// <summary>Ouvre le dossier des musiques dans Windows, avec un mot d'explication.</summary>
    public static void OpenMusicFolder()
    {
        GameFolders.Open(GameFolders.Music);
        Toast.Info("Un sous-dossier par morceau : le fichier audio et le .txt des beats. Clique ensuite sur Actualiser.");
    }

    /// <summary>Relit le dossier des musiques et le dit.</summary>
    public static void RefreshMusic()
    {
        MusicLibrary.Refresh();

        int ready = 0, broken = 0;
        foreach (SongInfo song in MusicLibrary.Songs)
        {
            if (song.IsPlayable) ready++;
            else broken++;
        }

        string text = ready > 1 ? ready + " musiques prêtes" : ready + " musique prête";
        if (broken == 0)
            Toast.Success(text + ".");
        else
            Toast.Show(text + ", " + broken + " à corriger.", UiIcon.Warning, NeonStyle.Gold, 4f);
    }
}

/// <summary>Écouter ou couper l'extrait d'une musique. L'icône suit ce qu'on entend vraiment.</summary>
public class PreviewButton : MonoBehaviour
{
    SongInfo song;
    NeonButton button;
    bool shownPlaying;

    public static NeonButton Create(Component parent, SongInfo song, float size = 52f)
    {
        NeonButton button = null;
        button = NeonUI.IconButton(parent, UiIcon.Play, () => Toggle(song), "Écouter un extrait", ButtonStyle.Quiet, size);
        PreviewButton view = button.gameObject.AddComponent<PreviewButton>();
        view.song = song;
        view.button = button;
        button.interactable = song != null && song.IsPlayable;
        return button;
    }

    static void Toggle(SongInfo song)
    {
        MenuAudio audio = MenuAudio.Instance;
        if (audio == null)
            return;

        if (audio.Previewing == song)
            audio.StopPreview();
        else
            audio.Preview(song, 0f, message => Toast.Error(message));
    }

    void Update()
    {
        bool playing = song != null && MenuAudio.Instance != null && MenuAudio.Instance.Previewing == song;
        if (playing == shownPlaying)
            return;

        shownPlaying = playing;
        button.IconKind = playing ? UiIcon.Stop : UiIcon.Play;
        button.Lit = playing;
    }
}

/// <summary>Barre qui montre la part de chaque action dans une musique, aux couleurs choisies par le joueur.</summary>
public class BeatMixBar : NeonGraphic
{
    readonly int[] counts = new int[BeatActions.All.Length];
    int total;

    /// <summary>La barre et sa légende, dans un groupe en colonne.</summary>
    public static void Create(Component parent, SongInfo song)
    {
        BeatMixBar bar = NeonGraphic.Create<BeatMixBar>("Répartition", parent.transform);
        bar.FillWidth().Height(22f);
        foreach (BeatEvent beat in song.beats)
        {
            bar.counts[(int)beat.action]++;
            bar.total++;
        }

        RectTransform legend = NeonUI.Row(parent, 10f);
        legend.Height(30f);
        foreach (BeatAction action in BeatActions.All)
        {
            int count = bar.counts[(int)action];
            if (count == 0)
                continue;

            NeonUI.Picture(legend, NeonSprites.Circle, GameSettings.ColorOf(action)).Width(15f).Height(15f);
            NeonUI.Label(legend, action.Label() + " " + count, 21f);
            NeonUI.Space(legend, 8f);
        }
    }

    protected override void Draw(NeonPen pen)
    {
        Rect r = rectTransform.rect;
        const float gap = 4f;
        float lean = r.height * 0.5f;
        int parts = 0;
        foreach (int count in counts)
            parts += count > 0 ? 1 : 0;
        if (total == 0 || parts == 0)
            return;

        // Une action rare garde quelques pixels : elle existe, on doit la voir.
        const float smallest = 8f;
        float room = r.width - lean - gap * (parts - 1) - smallest * parts;
        float x = r.xMin;
        pen.Alpha = color.a;
        for (int i = 0; i < counts.Length; i++)
        {
            if (counts[i] == 0)
                continue;

            float width = smallest + room * counts[i] / total;
            Color neon = GameSettings.ColorOf((BeatAction)i);
            pen.Slant(x, r.yMin, width, r.height, lean);
            pen.Fill(Color.Lerp(neon, NeonStyle.Background, 0.3f), Color.Lerp(neon, Color.white, 0.2f));
            x += width + gap;
        }
    }
}
