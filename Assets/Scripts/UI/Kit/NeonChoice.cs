using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Choix parmi quelques valeurs : ◄ Normal ►. À créer avec NeonUI.Choice.</summary>
public class NeonChoice : NeonRow, IPointerClickHandler, ISubmitHandler
{
    public event Action<int> Changed;

    string[] options = Array.Empty<string>();
    int index;
    float slide;                // décalage du texte juste après un changement, de -1 à 1

    NeonFrame frame;
    TextMeshProUGUI text;
    ArrowsGraphic arrows;

    public static NeonChoice Create(Component parent, string label, string[] options, int index, Action<int> onChange)
    {
        NeonChoice choice = CreateRow<NeonChoice>(parent, label, "Choix");
        choice.frame = NeonGraphic.Create<NeonFrame>("Cadre", choice.Field).Stretch(0f, 3f, 0f, 3f);
        choice.frame.Cut = 8f;
        choice.text = NeonUI.Label(choice.Field, "", 24f).Stretch(44f, 0f, 44f, 0f);
        choice.text.alignment = TextAlignmentOptions.Center;
        choice.arrows = NeonGraphic.Create<ArrowsGraphic>("Flèches", choice.Field).Stretch();
        choice.SetOptions(options, index);
        if (onChange != null)
            choice.Changed += onChange;
        return choice;
    }

    public int Index
    {
        get => index;
        set => SetIndex(value, true);
    }

    public string Current => index >= 0 && index < options.Length ? options[index] : "";

    public void SetOptions(string[] newOptions, int newIndex)
    {
        options = newOptions ?? Array.Empty<string>();
        index = Mathf.Clamp(newIndex, 0, Mathf.Max(0, options.Length - 1));
        text.text = Current;
    }

    /// <param name="notify">Faux pour seulement mettre l'affichage à jour.</param>
    public void SetIndex(int newIndex, bool notify)
    {
        if (options.Length == 0)
            return;

        newIndex = Mathf.Clamp(newIndex, 0, options.Length - 1);
        if (newIndex == index)
            return;

        index = newIndex;
        text.text = Current;
        if (notify)
            Changed?.Invoke(index);
    }

    // On fait le tour : après la dernière valeur, la première.
    void Step(int direction)
    {
        if (!IsActive() || !IsInteractable() || options.Length < 2)
            return;

        slide = direction;
        arrows.Side = direction;
        StartFlash(0.8f);
        Sfx.Play(SoundId.UiClick, 1f, direction > 0 ? 1.06f : 0.94f);
        SetIndex((index + direction + options.Length) % options.Length, true);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || !Over(Field, eventData.position))
            return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(Field, eventData.position, null, out Vector2 local);
        Step(local.x < Field.rect.center.x ? -1 : 1);
    }

    public void OnSubmit(BaseEventData eventData)
    {
        Step(1);
    }

    public override void OnMove(AxisEventData eventData)
    {
        if (eventData.moveDir == MoveDirection.Left) Step(-1);
        else if (eventData.moveDir == MoveDirection.Right) Step(1);
        else base.OnMove(eventData);
    }

    protected override void Update()
    {
        base.Update();
        if (slide != 0f)
        {
            slide = Mathf.MoveTowards(slide, 0f, Time.unscaledDeltaTime * 7f);
            text.rectTransform.anchoredPosition = new Vector2(slide * Mathf.Abs(slide) * 26f, 0f);
            text.alpha = 1f - Mathf.Abs(slide) * 0.7f;
        }
    }

    protected override void Refresh()
    {
        base.Refresh();
        float on = EaseOut(Hover);
        frame.SetBorder(NeonStyle.Fade(Color.Lerp(NeonStyle.Violet, NeonStyle.Cyan, on), 0.6f + 0.4f * on), 0.1f + 0.35f * on);
        arrows.Hover = on;
        arrows.Flash = Flash;
        arrows.Redraw();
    }

    class ArrowsGraphic : NeonGraphic
    {
        public float Hover, Flash;
        public int Side;

        protected override void Draw(NeonPen pen)
        {
            Rect r = rectTransform.rect;
            pen.Alpha = color.a;
            Arrow(pen, r.xMin + 24f, r.center.y, -1);
            Arrow(pen, r.xMax - 24f, r.center.y, 1);
        }

        void Arrow(NeonPen pen, float x, float y, int side)
        {
            float flash = side == Side ? Flash : 0f;
            x += side * (2f * Hover + 5f * flash);
            Color neon = Color.Lerp(Color.Lerp(NeonStyle.TextDim, NeonStyle.Cyan, Hover), Color.white, flash);
            pen.From(x + side * 7f, y);
            pen.To(x - side * 5f, y + 9f);
            pen.To(x - side * 5f, y - 9f);
            pen.Fill(neon);
            pen.Glow(12f, 0.3f * Hover + 0.5f * flash);
            pen.Stroke(1f, neon, true);
        }
    }
}
