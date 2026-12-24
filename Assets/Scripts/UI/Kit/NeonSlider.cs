using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Curseur avec son nom et sa valeur, que l'on peut aussi taper au clavier. À créer avec NeonUI.Slider.
/// <see cref="Changed"/> pendant le glissement, <see cref="Released"/> une seule fois à la fin (une étape d'historique).
/// </summary>
public class NeonSlider : NeonRow, IInitializePotentialDragHandler, IDragHandler, IBeginDragHandler, IEndDragHandler
{
    static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    public event Action<float> Changed;
    /// <summary>Glissement terminé, nombre validé au clavier ou cran donné aux flèches.</summary>
    public event Action<float> Released;

    /// <summary>Écrit la valeur à sa façon (« ∞ », « 12 300 »...). Null : nombre et unité.</summary>
    public Func<float, string> Format;

    float value, min, max, step, factor = 1f;
    string unit = "";
    bool dragging, movedSincePress;
    string typedFrom;           // le nombre affiché au début de la saisie, null hors saisie

    TrackGraphic track;
    RawImage paint;
    TMP_InputField box;
    NeonFrame boxFrame;

    public static NeonSlider Create(Component parent, string label, float min, float max, float value,
        Action<float> onChange, string unit, float step, Action<float> onRelease)
    {
        NeonSlider slider = CreateRow<NeonSlider>(parent, label, "Curseur");
        slider.min = min;
        slider.max = Mathf.Max(max, min + 0.0001f);
        slider.step = step;
        slider.unit = unit ?? "";

        RectTransform area = NeonUI.NewRect("Piste", slider.Field).Stretch(4f, 0f, ValueWidth + 18f, 0f);
        slider.track = NeonGraphic.Create<TrackGraphic>("Dessin", area).Stretch();

        slider.box = NeonTextField.CreateInput(slider.Field, "", 22f, out slider.boxFrame);
        slider.box.Rect().DockRight(ValueWidth, 6f, 6f);
        slider.box.navigation = new Navigation { mode = Navigation.Mode.None };
        slider.box.textComponent.alignment = TextAlignmentOptions.Center;
        slider.box.onSelect.AddListener(_ => slider.StartTyping());
        slider.box.onEndEdit.AddListener(slider.EndTyping);

        slider.value = slider.Snap(value);
        slider.Show();
        if (onChange != null) slider.Changed += onChange;
        if (onRelease != null) slider.Released += onRelease;
        return slider;
    }

    const float ValueWidth = 104f;

    // ---------- Valeur ----------

    public float Value
    {
        get => value;
        set => SetValue(value, true);
    }

    /// <param name="notify">Faux pour seulement mettre l'affichage à jour (après un « annuler », par exemple).</param>
    public void SetValue(float newValue, bool notify)
    {
        newValue = Snap(newValue);
        if (Mathf.Approximately(newValue, value))
        {
            Show();
            return;
        }

        value = newValue;
        Show();
        if (notify)
            Changed?.Invoke(value);
    }

    public void SetRange(float newMin, float newMax)
    {
        min = newMin;
        max = Mathf.Max(newMax, newMin + 0.0001f);
        SetValue(value, false);
    }

    /// <summary>La valeur va de 0 à 1 mais s'affiche et se tape en pour cent.</summary>
    public NeonSlider Percent()
    {
        factor = 100f;
        unit = "%";
        if (step <= 0f)
            step = 0.01f;
        Show();
        return this;
    }

    /// <summary>Affichage sur mesure (« ∞ » pour 0...).</summary>
    public NeonSlider ShowAs(Func<float, string> format)
    {
        Format = format;
        Show();
        return this;
    }

    /// <summary>Couleur du curseur.</summary>
    public NeonSlider Accent(Color color)
    {
        track.Neon = color;
        track.Redraw();
        return this;
    }

    /// <summary>Peint une texture le long de la piste (teintes...).</summary>
    public NeonSlider Paint(Texture texture, Color tint)
    {
        if (paint == null)
        {
            RectTransform rect = NeonUI.NewRect("Couleurs", track.transform.parent);
            rect.SetAsFirstSibling();
            rect.Stretch(0f, 0f, 0f, 0f);
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(0f, 12f);
            paint = rect.gameObject.AddComponent<RawImage>();
            paint.raycastTarget = false;
            track.Painted = true;
        }

        paint.texture = texture;
        paint.color = tint;
        track.Redraw();
        return this;
    }

    float Snap(float v)
    {
        if (step > 0f)
            v = min + Mathf.Round((v - min) / step) * step;
        return Mathf.Clamp(v, min, max);
    }

    int Decimals()
    {
        float grain = step > 0f ? step * factor : (max - min) * factor / 200f;
        return grain >= 0.99f ? 0 : grain >= 0.099f ? 1 : grain >= 0.0099f ? 2 : 3;
    }

    string Number()
    {
        return Math.Round(value * factor, Decimals()).ToString("F" + Decimals(), French);
    }

    string Shown()
    {
        if (Format != null)
            return Format(value);
        return unit.Length > 0 ? Number() + "\u00A0" + unit : Number();
    }

    void Show()
    {
        track.Fraction = Mathf.InverseLerp(min, max, value);
        track.Redraw();

        // Pas pendant que le joueur tape : on lui effacerait son nombre.
        if (box.isFocused)
            return;

        string text = Shown();
        if (box.text != text)
            box.SetTextWithoutNotify(text);
    }

    // ---------- Saisie du nombre ----------

    void StartTyping()
    {
        typedFrom = Number();
        box.SetTextWithoutNotify(typedFrom);
        box.selectionStringAnchorPosition = 0;
        box.selectionStringFocusPosition = box.text.Length;
    }

    void EndTyping(string text)
    {
        // Champ quitté sans rien changer (ou deuxième appel de TextMeshPro) : la valeur exacte ne bouge pas.
        if (typedFrom == null || box.wasCanceled || text == typedFrom)
        {
            typedFrom = null;
            box.SetTextWithoutNotify(Shown());
            return;
        }

        typedFrom = null;
        // L'unité, les espaces et le point décimal sont acceptés.
        string clean = "";
        foreach (char c in text)
        {
            if (char.IsDigit(c) || c == '-') clean += c;
            else if (c == ',' || c == '.') clean += '.';
        }

        float before = value;
        if (float.TryParse(clean, NumberStyles.Float, CultureInfo.InvariantCulture, out float typed))
            value = Snap(typed / factor);

        track.Fraction = Mathf.InverseLerp(min, max, value);
        track.Redraw();
        box.SetTextWithoutNotify(Shown());

        if (!Mathf.Approximately(before, value))
        {
            Changed?.Invoke(value);
            Released?.Invoke(value);
        }
    }

    // ---------- Souris et clavier ----------

    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        eventData.useDragThreshold = false;
    }

    public override void OnPointerDown(PointerEventData eventData)
    {
        base.OnPointerDown(eventData);
        if (eventData.button != PointerEventData.InputButton.Left || !IsInteractable() || !Over(track.rectTransform, eventData.position, 8f))
            return;

        dragging = true;
        movedSincePress = false;
        UiRunner.Dragging = true;
        StartFlash(0.6f);
        Follow(eventData.position);
    }

    public void OnBeginDrag(PointerEventData eventData) { }

    public void OnDrag(PointerEventData eventData)
    {
        if (dragging)
            Follow(eventData.position);
    }

    public void OnEndDrag(PointerEventData eventData) { }

    public override void OnPointerUp(PointerEventData eventData)
    {
        base.OnPointerUp(eventData);
        StopDragging();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        StopDragging();
    }

    void StopDragging()
    {
        if (!dragging)
            return;

        dragging = false;
        UiRunner.Dragging = false;
        if (movedSincePress)
            Released?.Invoke(value);
    }

    void Follow(Vector2 screenPoint)
    {
        RectTransform area = track.rectTransform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screenPoint, null, out Vector2 local))
            return;

        float before = value;
        SetValue(Mathf.Lerp(min, max, Mathf.InverseLerp(area.rect.xMin, area.rect.xMax, local.x)), true);
        if (before != value)
            movedSincePress = true;
    }

    public override void OnMove(AxisEventData eventData)
    {
        bool sideways = eventData.moveDir == MoveDirection.Left || eventData.moveDir == MoveDirection.Right;
        if (!sideways || !IsInteractable())
        {
            base.OnMove(eventData);
            return;
        }

        float before = value;
        float notch = step > 0f ? step : (max - min) / 20f;
        SetValue(value + (eventData.moveDir == MoveDirection.Left ? -notch : notch), true);
        if (before != value)
            Released?.Invoke(value);
    }

    protected override void Refresh()
    {
        base.Refresh();
        track.Hover = Hover;
        box.interactable = IsInteractable();
        track.Flash = Mathf.Max(Flash, Press);
        track.Redraw();
        boxFrame.SetBorder(NeonStyle.Fade(Color.Lerp(NeonStyle.Violet, track.Neon, Hover), 0.35f + 0.45f * Hover), 0.1f + 0.2f * Hover);
    }

    class TrackGraphic : NeonGraphic
    {
        public float Fraction, Hover, Flash;
        public bool Painted;
        public Color Neon = NeonStyle.Cyan;

        protected override void Draw(NeonPen pen)
        {
            Rect r = rectTransform.rect;
            float y = r.center.y;
            float x = Mathf.Lerp(r.xMin, r.xMax, Fraction);
            Vector2 start = new Vector2(r.xMin, y), here = new Vector2(x, y), end = new Vector2(r.xMax, y);

            pen.Alpha = color.a;
            if (!Painted)
            {
                pen.Line(start, end, 6f, NeonStyle.Fade(NeonStyle.Violet, 0.38f));
                pen.Glow(12f, 0.35f + 0.3f * Hover);
                if (x > r.xMin + 1f)
                    pen.Line(start, here, 6f, Neon);
            }

            // La poignée : une lame penchée.
            float tall = 13f + 2f * Hover + 2f * Flash, wide = 11f + 2f * Hover;
            Color blade = Color.Lerp(Painted ? Color.white : Neon, Color.white, 0.55f + 0.45f * Mathf.Max(Hover, Flash));
            pen.Glow(0f, 0f);
            pen.Slant(x - wide * 0.5f - 7f, y - tall - 3f, wide + 6f, tall * 2f + 6f, 8f);
            pen.Fill(NeonStyle.Background);
            pen.Slant(x - wide * 0.5f - 4f, y - tall, wide, tall * 2f, 8f);
            pen.Fill(blade);
            pen.Glow(16f, 0.4f + 0.4f * Mathf.Max(Hover, Flash));
            pen.Slant(x - wide * 0.5f - 4f, y - tall, wide, tall * 2f, 8f);
            pen.Stroke(1.5f, Painted ? Color.white : Neon, true);
        }
    }
}
