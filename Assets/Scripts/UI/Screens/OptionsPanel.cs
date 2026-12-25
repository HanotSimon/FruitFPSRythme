using System;
using UnityEngine;

/// <summary>
/// Les options, ouvertes depuis le menu ou la pause : <c>UiScreen.Open&lt;OptionsPanel&gt;()</c>.
/// Chaque changement agit tout de suite ; tout est enregistré en quittant la page.
/// </summary>
public class OptionsPanel : UiScreen
{
    static readonly string[] Pages = { "Jeu", "Son", "Rythme", "Couleurs", "Touches" };
    static readonly UiIcon[] Icons = { UiIcon.Gear, UiIcon.Speaker, UiIcon.Bolt, UiIcon.Eye, UiIcon.Mouse };

    static int lastPage;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        lastPage = 0;
    }

    static SettingsData Current => GameSettings.Current;

    bool built;

    protected override void Build(RectTransform root)
    {
        if (!built)
            ScreenMode.Sync();
        built = true;

        // Par-dessus une partie en pause, le fond doit être assez sombre pour lire.
        if (GameStateManager.Instance != null)
            NeonUI.Veil(root, 0.6f);

        RectTransform header = MenuParts.Header(root, "OPTIONS", OnEscape, NeonStyle.Cyan);
        NeonUI.Button(header, "Tout remettre par défaut", AskReset, ButtonStyle.Quiet, UiIcon.Undo);

        NeonFrame panel = NeonUI.Panel(root).Stretch(MenuParts.Side, MenuParts.Top, MenuParts.Side, MenuParts.Bottom);
        int page = lastPage;
        NeonTabs tabs = NeonUI.Tabs(panel, Pages, Icons, 62f, index => lastPage = index).Stretch(30f, 26f, 30f, 26f);

        BuildGame(Padded(tabs.Page(0)));
        BuildSound(Padded(tabs.Page(1)));
        BuildRhythm(tabs.Page(2));
        BuildColors(tabs.Page(3));
        KeysPage.Build(Padded(tabs.Page(4)));
        tabs.Select(page, false);
    }

    static RectTransform Padded(RectTransform page)
    {
        return NeonUI.Column(page, 14f).Stretch(40f, 40f, 40f, 20f);
    }

    // ---------- Appliquer ----------

    // En direct, sans écrire le fichier à chaque pixel du curseur.
    static void Change(Action change)
    {
        change();
        GameSettings.Apply(false);
    }

    protected override void OnHidden()
    {
        GameSettings.Apply();
    }

    // Jeu fermé d'un Alt+F4 sans quitter la page : les réglages sont gardés quand même.
    void OnApplicationQuit()
    {
        GameSettings.Apply();
    }

    void AskReset()
    {
        Modal.Confirm("Tout remettre par défaut ?", "Sensibilité, volumes, couleurs, touches : toutes tes options reviennent à celles du départ.",
            "TOUT REMETTRE", () =>
            {
                GameSettings.ResetToDefaults();
                Root.Clear();
                Build(Root);
                Toast.Success("Options remises à zéro.");
            }, true);
    }

    // ---------- Les pages ----------

    static void BuildGame(RectTransform page)
    {
        NeonUI.Slider(page, "Sensibilité de la souris", 0.1f, 3f, Current.sensitivity, v => Change(() => Current.sensitivity = v), "", 0.05f);
        NeonUI.Slider(page, "Champ de vision", 60f, 110f, Current.fieldOfView, v => Change(() => Current.fieldOfView = v), "°", 1f)
            .Tip("Plus large : on voit plus de fruits et on se sent plus rapide");
        NeonUI.Slider(page, "Tremblements de caméra", 0f, 1f, Current.cameraShake, v => Change(() => Current.cameraShake = v)).Percent()
            .Tip("À zéro si l'image qui bouge te fatigue");
        NeonUI.Toggle(page, "Plein écran", Current.fullscreen, v => Change(() => Current.fullscreen = v));
        NeonUI.Toggle(page, "Afficher les touches pendant la partie", Current.showKeys, v => Change(() => Current.showKeys = v))
            .Tip("Les actions et leurs touches, en bas de l'écran");
    }

    static void BuildSound(RectTransform page)
    {
        NeonUI.Slider(page, "Musique", 0f, 1f, Current.musicVolume, v => Change(() => Current.musicVolume = v)).Percent();
        // Un essai au relâchement : on règle le volume des effets à l'oreille.
        NeonUI.Slider(page, "Effets", 0f, 1f, Current.sfxVolume, v => Change(() => Current.sfxVolume = v),
            "", 0f, _ => PauseSound.Play(SoundId.ShootPerfect)).Percent();

        NeonUI.Space(page, 10f);
        NeonUI.Separator(page, NeonStyle.Cyan);
        NeonUI.Space(page, 4f);
        NeonUI.Heading(page, "Le son arrive en retard ?");
        NeonUI.Paragraph(page, "C'est courant avec un casque sans fil : les beats semblent justes à l'œil mais jamais à l'oreille. Mesure le décalage une fois, le jeu s'en souvient.", 23f);
        NeonSlider latency = LatencySlider(page);
        NeonUI.Button(page, "MESURER LE DÉCALAGE", () => Open<LatencyScreen>(s => s.Done = () => latency.SetValue(Current.audioLatencyMs, false)),
            ButtonStyle.Normal, UiIcon.Clock).Height(66f);
    }

    /// <summary>Le curseur du décalage du son, le même dans les options et dans l'outil de mesure.</summary>
    public static NeonSlider LatencySlider(Component parent)
    {
        return NeonUI.Slider(parent, "Décalage du son", -100f, 500f, Current.audioLatencyMs, v => Change(() => Current.audioLatencyMs = v), "ms", 5f);
    }

    static void BuildRhythm(RectTransform page)
    {
        RectTransform left = NeonUI.Column(page, 14f).Stretch(40f, 40f, 660f, 20f);
        NeonUI.Slider(left, "Temps d'approche des cercles", 0.7f, 2.5f, Current.approachTime, v => Change(() => Current.approachTime = v), "s", 0.05f)
            .Tip("Combien de temps un cercle est visible avant son beat");
        NeonUI.Paragraph(left, "Court : les cercles filent et se croisent peu. Long : on voit venir de loin.", 21f, NeonStyle.TextDim);
        NeonUI.Toggle(left, "Afficher la zone de tolérance", Current.showTolerance, v => Change(() => Current.showTolerance = v));
        NeonUI.Paragraph(left, "La bande dorée vaut Perfect, la menthe vaut Good. Cachée, il ne reste que l'anneau blanc : pour ceux qui ont le rythme dans la peau.", 21f, NeonStyle.TextDim);

        NeonFrame frame = NeonUI.Panel(page, NeonStyle.Violet).DockRight(580f, 40f, 20f, 40f);
        CirclePreview.Create(frame, 230f);
        NeonUI.Label(frame, "Aperçu", 21f, NeonStyle.TextDim).DockBottom(34f, 20f, 12f, 20f).Centered();
    }

    static void BuildColors(RectTransform page)
    {
        RectTransform left = NeonUI.Column(page, 16f).Stretch(40f, 40f, 660f, 20f);
        NeonFrame frame = NeonUI.Panel(page, NeonStyle.Violet).DockRight(580f, 40f, 20f, 40f);
        CirclePreview preview = CirclePreview.Create(frame, 230f);
        preview.hideTolerance = true;
        NeonUI.Label(frame, "Aperçu", 21f, NeonStyle.TextDim).DockBottom(34f, 20f, 12f, 20f).Centered();

        NeonColorField[] fields = new NeonColorField[BeatActions.All.Length];
        for (int i = 0; i < fields.Length; i++)
        {
            BeatAction action = BeatActions.All[i];
            RectTransform row = NeonUI.Row(left, 20f);
            CircleSample.Create(row, action, 0.72f).Width(92f).Height(88f);
            // Choisir une couleur montre cette action dans l'aperçu (les actions longues n'ont que leur cercle, à gauche).
            fields[i] = NeonUI.ColorField(row, action.Label(), GameSettings.ColorOf(action), c =>
            {
                Change(() => GameSettings.SetColor(action, c));
                preview.only = action.IsHold() ? (BeatAction?)null : action;
            }, _ => preview.only = null).FillWidth();
        }

        NeonUI.Button(NeonUI.Row(left), "Reprendre les couleurs d'origine", () =>
        {
            Change(() => Current.colors.Clear());
            for (int i = 0; i < fields.Length; i++)
                fields[i].SetValue(GameSettings.ColorOf(BeatActions.All[i]), false);
        }, ButtonStyle.Quiet, UiIcon.Undo);
    }
}
