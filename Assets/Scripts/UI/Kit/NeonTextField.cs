using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Champ de texte. À créer avec NeonUI.TextField. <see cref="Changed"/> à chaque lettre, <see cref="Submitted"/>
/// quand le texte est validé (Entrée ou clic ailleurs). Échap annule la saisie.
/// </summary>
public class NeonTextField : NeonRow
{
    public event Action<string> Changed;
    public event Action<string> Submitted;

    public TMP_InputField Input { get; private set; }

    NeonFrame frame;
    string submitted;
    float focus;

    public static NeonTextField Create(Component parent, string label, string value, string placeholder,
        Action<string> onSubmit, Action<string> onChange, int maxLength)
    {
        NeonTextField field = CreateRow<NeonTextField>(parent, label, "Champ");
        // C'est la case qui prend le clavier, pas la ligne entière.
        field.navigation = new Navigation { mode = UnityEngine.UI.Navigation.Mode.None };

        field.Input = CreateInput(field.Field, placeholder, 24f, out field.frame);
        field.Input.Stretch(0f, 3f, 0f, 3f);
        field.Input.characterLimit = maxLength;
        field.submitted = value ?? "";
        field.Input.SetTextWithoutNotify(field.submitted);

        field.Input.onValueChanged.AddListener(text => field.Changed?.Invoke(text));
        field.Input.onEndEdit.AddListener(field.Submit);
        if (onSubmit != null) field.Submitted += onSubmit;
        if (onChange != null) field.Changed += onChange;
        return field;
    }

    public string Value
    {
        get => Input.text;
        set => SetValue(value, true);
    }

    /// <param name="notify">Faux pour seulement mettre l'affichage à jour.</param>
    public void SetValue(string value, bool notify)
    {
        value = value ?? "";
        submitted = value;
        if (Input.text == value || (Input.isFocused && !notify))
            return;

        Input.SetTextWithoutNotify(value);
        if (notify)
        {
            Changed?.Invoke(value);
            Submitted?.Invoke(value);
        }
    }

    /// <summary>Place le curseur dans le champ, texte sélectionné.</summary>
    public void Focus()
    {
        Input.Select();
        Input.ActivateInputField();
    }

    void Submit(string text)
    {
        if (text == submitted)
            return;

        submitted = text;
        Submitted?.Invoke(text);
    }

    protected override void Update()
    {
        base.Update();
        float target = Input.isFocused ? 1f : 0f;
        if (focus != target)
        {
            focus = Mathf.MoveTowards(focus, target, Time.unscaledDeltaTime * 8f);
            MarkDirty();
        }

        if (Input.interactable != IsInteractable())
            Input.interactable = IsInteractable();
    }

    protected override void Refresh()
    {
        base.Refresh();
        float on = Mathf.Max(focus, Hover * 0.6f);
        frame.SetBorder(NeonStyle.Fade(Color.Lerp(NeonStyle.Violet, NeonStyle.Cyan, on), 0.6f + 0.4f * on), 0.1f + 0.45f * focus);
    }

    /// <summary>La case de saisie seule, avec son cadre (partagée avec les curseurs et le choix de couleur).</summary>
    public static TMP_InputField CreateInput(Component parent, string placeholder, float textSize, out NeonFrame frame)
    {
        RectTransform root = NeonUI.NewRect("Saisie", parent);
        // Éteint le temps du montage : TMP_InputField prépare son curseur dès qu'il s'allume.
        root.gameObject.SetActive(false);
        UiHitArea.Add(root.gameObject);

        frame = NeonGraphic.Create<NeonFrame>("Cadre", root).Stretch();
        frame.Cut = 8f;
        frame.BorderWidth = 1.5f;
        frame.GlowStrength = 0.1f;
        frame.SetFill(NeonStyle.Background, NeonStyle.Background);
        frame.SetBorder(NeonStyle.Fade(NeonStyle.Violet, 0.5f), 0.1f);

        RectTransform viewport = NeonUI.NewRect("Zone", root).Stretch(12f, 2f, 12f, 2f);
        viewport.gameObject.AddComponent<RectMask2D>();

        TextMeshProUGUI hint = NeonUI.Label(viewport, placeholder, textSize, NeonStyle.Fade(NeonStyle.TextDim, 0.7f)).Stretch();
        TextMeshProUGUI text = NeonUI.Label(viewport, "", textSize).Stretch();
        text.richText = false;
        text.overflowMode = TextOverflowModes.Overflow;

        TMP_InputField input = root.gameObject.AddComponent<TMP_InputField>();
        input.transition = Selectable.Transition.None;
        input.textViewport = viewport;
        input.textComponent = text;
        input.placeholder = hint;
        input.fontAsset = NeonStyle.TextFont;
        input.pointSize = textSize;
        input.richText = false;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.onFocusSelectAll = true;
        input.customCaretColor = true;
        input.caretColor = NeonStyle.Cyan;
        input.caretWidth = 2;
        input.selectionColor = NeonStyle.Fade(NeonStyle.Pink, 0.5f);
        input.onSelect.AddListener(_ => Sfx.Play(SoundId.UiClick, 0.6f));

        root.gameObject.SetActive(true);
        return input;
    }
}
