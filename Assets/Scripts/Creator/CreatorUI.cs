using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// L'interface du créateur de maps, entièrement créée par code : barre du haut, palette à gauche,
/// réglages à droite, ligne d'aide en bas. À poser seul dans CreatorScene.
/// Elle lit et modifie <see cref="CreatorSession"/>, et ne connaît pas la vue 3D.
/// </summary>
public class CreatorUI : MonoBehaviour
{
    // En px de référence (1920 × 1080). La vue 3D garde un peu plus de 60 % de l'écran.
    const float BarHeight = 72f, LeftWidth = 252f, RightWidth = 384f, Gap = 8f;

    const int MapTab = 0, ObjectTab = 3;

    // L'onglet ouvert est gardé au retour d'un test.
    static int openTab;

    CreatorTopBar bar;
    PalettePanel palette;
    NeonTabs tabs;
    CreatorPage[] pages;
    TextMeshProUGUI hint;
    FirstVisit visit;

    int tabBeforeObject;
    bool mapChanged, selectionChanged, toolsChanged, quitAnyway;
    bool calm;      // à l'image d'avant : rien d'ouvert, rien à poser, rien de sélectionné

    /// <summary>Les onglets de réglages : 0 = map, 1 = fruits, 2 = règles, 3 = objet.</summary>
    public NeonTabs Tabs => tabs;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        openTab = MapTab;
    }

    void Start()
    {
        CreatorSession.Enter();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Build();
        // Les flèches poussent les objets, elles ne parcourent pas les boutons.
        NeonUI.KeyboardNavigation = false;

        CreatorSession.MapChanged += OnMap;
        CreatorSession.SelectionChanged += OnSelection;
        CreatorSession.ToolsChanged += OnTools;
        MusicLibrary.Refreshed += OnMap;
        Application.wantsToQuit += AskBeforeQuit;
        mapChanged = selectionChanged = toolsChanged = true;

        if (FirstVisit.Needed)
            ShowFirstVisit();
    }

    void OnDestroy()
    {
        CreatorSession.MapChanged -= OnMap;
        CreatorSession.SelectionChanged -= OnSelection;
        CreatorSession.ToolsChanged -= OnTools;
        MusicLibrary.Refreshed -= OnMap;
        Application.wantsToQuit -= AskBeforeQuit;
    }

    // Alt+F4 ou la croix de la fenêtre : la même question que le bouton Menu, pour ne jamais perdre une map.
    bool AskBeforeQuit()
    {
        if (quitAnyway || !CreatorSession.Dirty || SceneChanger.Busy)
            return true;

        if (!NeonUI.AnythingOpen)
            CreatorDialogs.AskBeforeQuit(Quit);
        return false;
    }

    void Quit()
    {
        quitAnyway = true;
        Application.Quit();
    }

    // On note seulement : l'affichage se met à jour une fois, à la fin de l'image.
    void OnMap() { mapChanged = true; }
    void OnSelection() { selectionChanged = true; }
    void OnTools() { toolsChanged = true; }

    // ---------- Construction ----------

    void Build()
    {
        RectTransform root = NeonUI.CreateCanvas("Créateur", NeonUI.HudOrder);

        NeonFrame top = NeonUI.Panel(root).DockTop(BarHeight, Gap, Gap, Gap);
        NeonFrame left = NeonUI.Panel(root).DockLeft(LeftWidth, BarHeight + Gap * 2f, Gap, Gap);
        NeonFrame right = NeonUI.Panel(root).DockRight(RightWidth, BarHeight + Gap * 2f, Gap, Gap);
        foreach (NeonFrame panel in new[] { top, left, right })
        {
            panel.Cut = 14f;
            panel.GlowSize = 14f;
        }

        bar = CreatorTopBar.Create(top);
        palette = PalettePanel.Create(left);
        BuildTabs(right);
        BuildHint(root);
    }

    void BuildTabs(NeonFrame panel)
    {
        string[] names = { "MAP", "FRUITS", "RÈGLES", "OBJET" };
        tabs = NeonUI.Tabs(panel, new[] { "", "", "", "" }, null, 48f).Stretch(12f, 12f, 12f, 12f);
        for (int i = 0; i < names.Length; i++)
        {
            // Écrit par-dessus le bouton : ses marges à lui ne laisseraient pas la place de « RÈGLES ».
            TextMeshProUGUI label = NeonUI.Label(tabs.Tab(i).Body, names[i], 23f).Stretch(2f, 0f, 2f, 0f);
            label.font = NeonStyle.TitleFont;
            label.fontStyle = FontStyles.Italic;
            label.alignment = TextAlignmentOptions.Center;
        }

        tabs.Tab(ObjectTab).Tip("Les réglages de l'objet sélectionné");
        pages = new CreatorPage[]
        {
            CreatorPage.Create<MapPage>(tabs.Page(0)),
            CreatorPage.Create<FruitsPage>(tabs.Page(1)),
            CreatorPage.Create<RulesPage>(tabs.Page(2)),
            CreatorPage.Create<ObjectPage>(tabs.Page(3))
        };

        tabs.Select(openTab == ObjectTab ? MapTab : openTab, false);
        tabs.Changed += index =>
        {
            openTab = index;
            mapChanged = true;
        };
    }

    void BuildHint(RectTransform root)
    {
        RectTransform zone = NeonUI.NewRect("Aide", root).DockBottom(44f, LeftWidth + Gap * 3f, Gap, RightWidth + Gap * 3f);
        NeonFrame back = NeonUI.Panel(zone).Stretch(0f, 0f, 56f, 0f);
        back.raycastTarget = false;     // on peut cliquer dans la map à travers
        back.Cut = 10f;
        back.GlowStrength = 0f;
        back.Corner = false;
        back.BorderWidth = 1f;
        back.SetFill(NeonStyle.Fade(NeonStyle.Background, 0.72f), NeonStyle.Fade(NeonStyle.Background, 0.72f));

        hint = NeonUI.Label(back, "", 22f).Stretch(20f, 0f, 20f, 0f);
        hint.alignment = TextAlignmentOptions.Center;
        hint.enableAutoSizing = true;
        hint.fontSizeMin = 18f;
        hint.fontSizeMax = 22f;
        NeonUI.IconButton(zone, UiIcon.Question, CreatorDialogs.Shortcuts, "Tous les raccourcis (F1)", ButtonStyle.Normal, 44f)
            .Place(TextAnchor.MiddleRight, 0f, 0f, 46f, 44f);
    }

    /// <summary>Montre les bulles de la première visite.</summary>
    public FirstVisit ShowFirstVisit()
    {
        if (visit != null)
            Destroy(visit.gameObject);
        visit = FirstVisit.Open(LeftWidth + Gap, RightWidth + Gap, BarHeight + Gap);
        return visit;
    }

    // ---------- Chaque image ----------

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || SceneChanger.Busy || NeonUI.AnythingOpen || NeonUI.EscapeUsed)
            return;

        // Pas de test au milieu d'un geste : l'objet tenu n'est pas encore posé.
        bool test = keyboard.f5Key.wasPressedThisFrame && (Mouse.current == null || !Mouse.current.leftButton.isPressed);

        if (NeonUI.IsTyping)
        {
            // Ctrl+S ou F5 en pleine saisie : on la termine d'abord, pour que la valeur tapée compte.
            bool save = CreatorInput.Ctrl && CreatorInput.Letter("s");
            if (save || test)
            {
                EventSystem.current.SetSelectedGameObject(null);
                if (save)
                    CreatorDialogs.Save();
                else
                    CreatorDialogs.Test();
            }
            return;
        }

        // Échap sert d'abord à arrêter de poser ou à désélectionner (la vue 3D s'en charge).
        if (keyboard.escapeKey.wasPressedThisFrame && calm)
            CreatorDialogs.LeaveFromKeyboard();
        else if (test)
            CreatorDialogs.Test();
        else if (keyboard.f1Key.wasPressedThisFrame)
            CreatorDialogs.Shortcuts();
    }

    void LateUpdate()
    {
        if (selectionChanged)
            FollowSelection();

        if (mapChanged || selectionChanged || toolsChanged)
        {
            bar.Refresh();
            palette.Refresh();
            hint.text = string.IsNullOrEmpty(CreatorSession.Hint)
                ? "Choisis un objet à gauche pour le poser, ou clique sur un objet de la map pour le régler."
                : CreatorSession.Hint;
        }

        if (mapChanged || selectionChanged)
            pages[tabs.Index].Refresh();

        mapChanged = selectionChanged = toolsChanged = false;
        calm = !NeonUI.AnythingOpen && !NeonUI.IsTyping && CreatorSession.Placing == null && CreatorSession.Selection.Count == 0;
    }

    // Sélectionner ouvre l'onglet OBJET ; tout désélectionner ramène à l'onglet d'avant.
    void FollowSelection()
    {
        bool any = CreatorSession.Selection.Count > 0;
        tabs.Tab(ObjectTab).interactable = any;

        if (any && tabs.Index != ObjectTab)
        {
            tabBeforeObject = tabs.Index;
            tabs.Select(ObjectTab);
        }
        else if (!any && tabs.Index == ObjectTab)
        {
            tabs.Select(tabBeforeObject);
        }
    }
}
