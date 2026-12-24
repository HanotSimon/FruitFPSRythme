using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Pastille de couleur qui ouvre un sélecteur : teintes prêtes, curseurs et code. À créer avec NeonUI.ColorField.
/// <see cref="Changed"/> pendant le réglage, <see cref="Released"/> une fois le choix posé.
/// </summary>
public class NeonColorField : NeonRow, IPointerClickHandler, ISubmitHandler
{
    static readonly Color32[] Swatches =
    {
        new Color32(255, 45, 130, 255), new Color32(255, 59, 78, 255), new Color32(255, 120, 30, 255),
        new Color32(255, 205, 60, 255), new Color32(150, 255, 70, 255), new Color32(40, 230, 150, 255),
        new Color32(45, 205, 255, 255), new Color32(50, 110, 255, 255), new Color32(138, 77, 255, 255),
        new Color32(230, 80, 255, 255), new Color32(255, 255, 255, 255), new Color32(120, 115, 135, 255),
        new Color32(45, 32, 68, 255), new Color32(12, 8, 22, 255)
    };

    public event Action<Color> Changed;
    public event Action<Color> Released;

    Color value;
    float hue, saturation, brightness;      // gardés à part : un gris n'a plus de teinte, et le curseur sauterait
    bool open;

    NeonFrame swatch;
    TextMeshProUGUI code;

    // Le sélecteur, quand il est ouvert.
    NeonSlider hueSlider, saturationSlider, brightnessSlider;
    TMP_InputField codeInput;

    public static NeonColorField Create(Component parent, string label, Color value, Action<Color> onChange, Action<Color> onRelease)
    {
        NeonColorField field = CreateRow<NeonColorField>(parent, label, "Couleur", IsNarrow(parent) ? 108f : 220f);
        field.swatch = NeonGraphic.Create<NeonFrame>("Pastille", field.Field).DockRight(104f, 7f, 7f);
        field.swatch.Cut = 9f;
        field.code = NeonUI.Label(field.Field, "", 20f, NeonStyle.TextDim).Stretch(0f, 0f, 118f, 0f);
        field.code.alignment = TextAlignmentOptions.Right;
        field.code.Show(!IsNarrow(parent));
        field.SetValue(value, false);
        if (onChange != null) field.Changed += onChange;
        if (onRelease != null) field.Released += onRelease;
        return field;
    }

    public Color Value
    {
        get => value;
        set => SetValue(value, true);
    }

    /// <param name="notify">Faux pour seulement mettre l'affichage à jour.</param>
    public void SetValue(Color color, bool notify)
    {
        color.a = 1f;
        value = color;
        Color.RGBToHSV(color, out float h, out float s, out brightness);
        if (s > 0.001f) hue = h;
        if (brightness > 0.001f) saturation = s;

        ShowColor();
        ShowPicker();
        if (notify)
            Changed?.Invoke(value);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && Over(Field, eventData.position))
            Open();
    }

    public void OnSubmit(BaseEventData eventData)
    {
        Open();
    }

    // ---------- Sélecteur ----------

    void Open()
    {
        if (!IsActive() || !IsInteractable())
            return;

        Sfx.Play(SoundId.UiClick);
        open = true;
        MarkDirty();

        UiPopup popup = UiPopup.Open(swatch, 440f, 382f, () =>
        {
            open = false;
            hueSlider = saturationSlider = brightnessSlider = null;
            codeInput = null;
            MarkDirty();
        });

        RectTransform column = NeonUI.Column(popup.Content, 6f, 20f);
        RectTransform grid = NeonUI.Grid(column, 50f, 44f, 8f);
        foreach (Color32 choice in Swatches)
        {
            Color picked = choice;
            ColorChip.Create(grid, picked, () =>
            {
                SetValue(picked, true);
                Released?.Invoke(value);
            });
        }

        hueSlider = NeonUI.Slider(column, "Teinte", 0f, 360f, hue * 360f, _ => FromSliders(), "°", 1f, _ => Released?.Invoke(value))
            .Paint(NeonSprites.Hues, Color.white);
        saturationSlider = NeonUI.Slider(column, "Intensité", 0f, 1f, saturation, _ => FromSliders(), "", 0.01f, _ => Released?.Invoke(value)).Percent();
        brightnessSlider = NeonUI.Slider(column, "Clarté", 0f, 1f, brightness, _ => FromSliders(), "", 0.01f, _ => Released?.Invoke(value)).Percent();

        RectTransform row = NeonUI.Row(column, 12f);
        NeonUI.Label(row, "Code", 24f).FillWidth();
        codeInput = NeonTextField.CreateInput(row, "", 22f, out _).Width(150f).Height(44f);
        codeInput.characterLimit = 7;
        codeInput.onEndEdit.AddListener(FromCode);
        ShowPicker();
    }

    void FromSliders()
    {
        if (hueSlider == null || saturationSlider == null || brightnessSlider == null)
            return;

        hue = hueSlider.Value / 360f;
        saturation = saturationSlider.Value;
        brightness = brightnessSlider.Value;
        value = Color.HSVToRGB(hue, saturation, brightness);
        ShowColor();
        ShowPicker();
        Changed?.Invoke(value);
    }

    void FromCode(string text)
    {
        text = text.Trim();
        if (!text.StartsWith("#"))
            text = "#" + text;

        if (text.Length == 7 && ColorUtility.TryParseHtmlString(text, out Color typed) && typed != value)
        {
            SetValue(typed, true);
            Released?.Invoke(value);
        }
        else
        {
            ShowPicker();
        }
    }

    // ---------- Affichage ----------

    void ShowColor()
    {
        code.text = "#" + ColorUtility.ToHtmlStringRGB(value);
        swatch.FillTop = Color.Lerp(value, Color.white, 0.12f);
        swatch.FillBottom = value;
        MarkDirty();
    }

    void ShowPicker()
    {
        if (hueSlider == null || saturationSlider == null || brightnessSlider == null)
            return;

        hueSlider.SetValue(hue * 360f, false);
        saturationSlider.SetValue(saturation, false);
        brightnessSlider.SetValue(brightness, false);
        saturationSlider.Accent(Color.HSVToRGB(hue, Mathf.Max(0.15f, saturation), 1f));
        brightnessSlider.Accent(Color.HSVToRGB(hue, saturation, Mathf.Max(0.25f, brightness)));
        if (codeInput != null && !codeInput.isFocused)
            codeInput.SetTextWithoutNotify("#" + ColorUtility.ToHtmlStringRGB(value));
    }

    protected override void Refresh()
    {
        base.Refresh();
        float on = open ? 1f : EaseOut(Hover);
        // Le halo prend la couleur choisie ; le liseré clair la détache du fond, même si elle est noire.
        swatch.SetBorder(Color.Lerp(NeonStyle.TextDim, Color.white, on), 0.15f + 0.5f * on);
    }

    /// <summary>Une teinte prête à l'emploi.</summary>
    class ColorChip : NeonWidget, IPointerClickHandler, ISubmitHandler
    {
        NeonFrame frame;
        Color color;
        Action picked;

        public static void Create(Component parent, Color color, Action onPick)
        {
            ColorChip chip = CreateWidget<ColorChip>(parent, "Teinte", 44f);
            chip.color = color;
            chip.picked = onPick;
            chip.frame = NeonGraphic.Create<NeonFrame>("Pastille", chip.Body).Stretch(2f, 2f, 2f, 2f);
            chip.frame.Cut = 8f;
        }

        public void OnPointerClick(PointerEventData eventData) { Pick(); }
        public void OnSubmit(BaseEventData eventData) { Pick(); }

        void Pick()
        {
            Sfx.Play(SoundId.UiClick);
            StartFlash();
            picked();
        }

        protected override void Refresh()
        {
            frame.FillTop = Color.Lerp(color, Color.white, 0.12f + Flash * 0.6f);
            frame.FillBottom = Color.Lerp(color, Color.white, Flash * 0.6f);
            frame.SetBorder(Color.Lerp(NeonStyle.Fade(NeonStyle.TextDim, 0.7f), Color.white, Hover), 0.5f * Hover);
        }
    }
}
