using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Interrupteur oui / non. À créer avec NeonUI.Toggle.</summary>
public class NeonToggle : NeonRow, IPointerClickHandler, ISubmitHandler
{
    public event Action<bool> Changed;

    SwitchGraphic graphic;
    bool on;

    public static NeonToggle Create(Component parent, string label, bool value, Action<bool> onChange)
    {
        NeonToggle toggle = CreateRow<NeonToggle>(parent, label, "Interrupteur", 84f);
        toggle.graphic = NeonGraphic.Create<SwitchGraphic>("Interrupteur", toggle.Field);
        toggle.graphic.Place(string.IsNullOrEmpty(label) ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, 4f, 0f, 76f, 32f);
        toggle.on = value;
        toggle.graphic.Position = value ? 1f : 0f;
        if (onChange != null)
            toggle.Changed += onChange;
        return toggle;
    }

    public bool Value
    {
        get => on;
        set => SetValue(value, true);
    }

    /// <param name="notify">Faux pour seulement mettre l'affichage à jour (après un « annuler », par exemple).</param>
    public void SetValue(bool value, bool notify)
    {
        if (on == value)
            return;

        on = value;
        MarkDirty();
        if (notify)
            Changed?.Invoke(on);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            Switch();
    }

    public void OnSubmit(BaseEventData eventData)
    {
        Switch();
    }

    void Switch()
    {
        if (!IsActive() || !IsInteractable())
            return;

        Sfx.Play(SoundId.UiClick, 1f, on ? 0.9f : 1.1f);
        StartFlash(0.7f);
        SetValue(!on, true);
    }

    protected override void Update()
    {
        base.Update();
        float target = on ? 1f : 0f;
        if (graphic.Position != target)
        {
            graphic.Position = Mathf.MoveTowards(graphic.Position, target, Time.unscaledDeltaTime * 8f);
            graphic.Redraw();
        }
    }

    protected override void Refresh()
    {
        base.Refresh();
        graphic.Hover = Hover;
        graphic.Flash = Flash;
        graphic.Redraw();
    }

    class SwitchGraphic : NeonGraphic
    {
        public float Position, Hover, Flash;

        protected override void Draw(NeonPen pen)
        {
            Rect r = rectTransform.rect;
            const float lean = 10f;
            Color off = Color.Lerp(NeonStyle.TextDim, Color.white, Hover * 0.4f);
            Color neon = Color.Lerp(off, NeonStyle.Pink, Position);
            neon = Color.Lerp(neon, Color.white, Flash * 0.6f);

            pen.Alpha = color.a;
            pen.Slant(r.xMin, r.yMin, r.width - lean, r.height, lean);
            pen.Fill(Color.Lerp(NeonStyle.Background, NeonStyle.Pink, Position * 0.35f));
            pen.Glow(14f, Mathf.Max(0.35f * Position + 0.2f * Hover, Flash));
            pen.Slant(r.xMin + 1f, r.yMin + 1f, r.width - lean - 2f, r.height - 2f, lean);
            pen.Stroke(2f, neon, true);

            float knob = (r.width - lean) * 0.42f;
            float x = Mathf.Lerp(r.xMin + 5f, r.xMax - lean - knob - 5f, Position * Position * (3f - 2f * Position));
            pen.Slant(x + 1.5f, r.yMin + 5f, knob, r.height - 10f, lean * 0.7f);
            pen.Fill(neon, Color.Lerp(neon, Color.white, 0.35f + 0.3f * Position));
        }
    }
}
