using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Une petite case de nombre avec sa lettre (X, Y, Z...). On tape la valeur, ou on tire la lettre sur le côté.</summary>
public class NumberBox : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler
{
    static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");
    const float PixelsPerStep = 5f;
    const float LetterWidth = 24f;

    Action<float> onChange;
    Action onRelease;
    TMP_InputField input;
    float value, min, max, step;
    float dragFrom, dragged;
    bool dragging;
    string typedFrom;       // texte affiché au début de la saisie, null hors saisie

    /// <summary>Trois cases sur une ligne.</summary>
    public static NumberBox[] Three(Component parent, string[] letters, string[] tips, Color[] colors, float min, float max, float step,
        Action<int, float> onChange, Action onRelease)
    {
        RectTransform row = NeonUI.Row(parent, 6f);
        NumberBox[] boxes = new NumberBox[letters.Length];
        for (int i = 0; i < letters.Length; i++)
        {
            int axis = i;
            boxes[i] = Create(row, letters[i], tips != null ? tips[i] : "", colors[i], v => onChange(axis, v), onRelease);
            boxes[i].min = min;
            boxes[i].max = max;
            boxes[i].step = step;
        }

        return boxes;
    }

    static NumberBox Create(Component parent, string letter, string tip, Color color, Action<float> onChange, Action onRelease)
    {
        RectTransform root = NeonUI.NewRect("Nombre " + letter, parent).FillWidth().Height(44f);
        NumberBox box = root.gameObject.AddComponent<NumberBox>();
        box.onChange = onChange;
        box.onRelease = onRelease;

        RectTransform grip = NeonUI.NewRect("Lettre", root).DockLeft(LetterWidth);
        UiHitArea.Add(grip.gameObject);
        NeonUI.Label(grip, letter, 22f, color).Stretch().alignment = TextAlignmentOptions.Center;
        grip.Tip((string.IsNullOrEmpty(tip) ? "" : tip + "\n") + "Tire la lettre sur le côté pour changer la valeur.");

        box.input = NeonTextField.CreateInput(root, "", 21f, out _);
        box.input.Stretch(LetterWidth, 2f, 0f, 2f);
        box.input.textViewport.Stretch(7f, 2f, 5f, 2f);
        box.input.onSelect.AddListener(_ => box.typedFrom = box.input.text);
        box.input.onEndEdit.AddListener(box.EndTyping);
        return box;
    }

    /// <summary>Met l'affichage à jour, sans événement et sans gêner une saisie en cours.</summary>
    public void Show(float newValue)
    {
        value = newValue;
        if (input.isFocused)
            return;

        string text = Written(newValue);
        if (input.text != text)
            input.SetTextWithoutNotify(text);
    }

    static string Written(float number)
    {
        double rounded = Math.Round(number, 2);
        return (rounded == 0d ? 0d : rounded).ToString("0.##", French);     // jamais « -0 »
    }

    void EndTyping(string text)
    {
        bool changed = typedFrom != null && !input.wasCanceled && text != typedFrom;
        typedFrom = null;

        if (changed && float.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float typed)
            && !float.IsNaN(typed) && !float.IsInfinity(typed))
        {
            value = Mathf.Clamp(typed, min, max);
            onChange(value);
            onRelease?.Invoke();
        }

        input.SetTextWithoutNotify(Written(value));
    }

    // ---------- Tirer la lettre ----------

    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        eventData.useDragThreshold = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        dragging = true;
        dragFrom = value;
        dragged = 0f;
        UiRunner.Dragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging)
            return;

        dragged += eventData.delta.x / NeonUI.ScreenScale;
        float wanted = Mathf.Clamp(dragFrom + Mathf.Round(dragged / PixelsPerStep) * step, min, max);
        if (Mathf.Approximately(wanted, value))
            return;

        value = wanted;
        input.SetTextWithoutNotify(Written(value));
        onChange(value);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        StopDragging();
    }

    void OnDisable()
    {
        StopDragging();
    }

    void StopDragging()
    {
        if (!dragging)
            return;

        dragging = false;
        UiRunner.Dragging = false;
        onRelease?.Invoke();
    }
}
