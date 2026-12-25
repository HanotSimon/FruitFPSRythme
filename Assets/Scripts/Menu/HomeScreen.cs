using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>L'accueil : le logo, quatre boutons, une astuce.</summary>
public class HomeScreen : UiScreen
{
    const float TipTime = 9f;

    NeonLogo logo;
    TextMeshProUGUI tip;
    CanvasGroup tipGroup;
    int tipNumber;
    float tipAge;

    protected override bool ClosesOnEscape => false;

    protected override void Build(RectTransform root)
    {
        // Sombre à gauche, sous les textes ; le concert reste visible à droite.
        Image shade = NeonUI.Picture(root, NeonSprites.GradientRight, NeonStyle.Fade(NeonStyle.Background, 0.94f));
        shade.DockLeft(1250f);
        shade.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        NeonUI.Picture(root, NeonSprites.GradientUp, NeonStyle.Fade(NeonStyle.Background, 0.85f)).DockBottom(230f)
            .rectTransform.localScale = new Vector3(1f, -1f, 1f);

        logo = NeonUI.Logo(root).Place(TextAnchor.UpperLeft, 90f, 56f, 800f, 440f);

        RectTransform menu = NeonUI.Column(root, 16f).Place(TextAnchor.UpperLeft, 130f, 548f, 560f, 400f);
        Big(menu, "JOUER", UiIcon.Play, ButtonStyle.Primary, () => Open<PlayScreen>());
        Big(menu, "CRÉATION DE MAPS", UiIcon.Cube, ButtonStyle.Normal, () => Open<CreationScreen>());
        Big(menu, "OPTIONS", UiIcon.Gear, ButtonStyle.Normal, () => Open<OptionsPanel>());
        // Dans Unity, ce bouton ne ferait rien.
        if (!Application.isEditor)
            Big(menu, "QUITTER", UiIcon.Exit, ButtonStyle.Quiet, AskQuit);

        RectTransform line = NeonUI.Row(root, 14f).DockBottom(44f, 130f, 40f, 130f);
        NeonUI.Icon(line, UiIcon.Bolt, 26f, NeonStyle.Gold);
        tip = NeonUI.Label(line, "", 24f, Color.Lerp(NeonStyle.TextDim, NeonStyle.Text, 0.5f)).FillWidth();
        tipGroup = tip.gameObject.AddComponent<CanvasGroup>();
        tipNumber = Random.Range(0, 100);
        ShowTip();

        // Pour qu'un testeur puisse dire de quelle version il parle.
        TextMeshProUGUI version = NeonUI.Label(root, "Version " + Application.version, 22f, NeonStyle.TextDim)
            .Place(TextAnchor.LowerRight, 44f, 44f, 500f, 40f);
        version.alignment = TextAlignmentOptions.Right;
    }

    static void Big(Component parent, string text, UiIcon icon, ButtonStyle style, System.Action action)
    {
        NeonUI.Button(parent, text, action, style, icon).TextSize(38f).AlignLeft().Height(82f);
    }

    protected override void OnShown()
    {
        if (MenuAudio.Instance != null)
        {
            MenuAudio.Instance.StopPreview();
            MenuAudio.Instance.Beat -= OnBeat;
            MenuAudio.Instance.Beat += OnBeat;
        }
    }

    protected override void OnHidden()
    {
        if (MenuAudio.Instance != null)
            MenuAudio.Instance.Beat -= OnBeat;
    }

    protected override void OnDestroy()
    {
        OnHidden();
        base.OnDestroy();
    }

    protected override void OnEscape()
    {
        if (!Application.isEditor)
            AskQuit();
    }

    static void AskQuit()
    {
        Modal.Confirm("Tu t'en vas déjà ?", "Les fruits vont croire qu'ils ont gagné.", "QUITTER", Application.Quit, no: "Rester");
    }

    void OnBeat()
    {
        logo.Beat(0.6f);
    }

    void Update()
    {
        if (MenuAudio.Instance != null)
            logo.Energy = MenuAudio.Instance.Energy;

        tipAge += Time.unscaledDeltaTime;
        tipGroup.alpha = Mathf.Clamp01(Mathf.Min(tipAge, TipTime - tipAge) / 0.35f);
        if (tipAge > TipTime)
        {
            tipNumber++;
            ShowTip();
        }
    }

    void ShowTip()
    {
        tipAge = 0f;
        tip.text = MenuTexts.Tip(tipNumber);
    }
}
