using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Base de tout ce qui se clique : survol, appui et flash animés en temps réel (même quand le jeu est en pause),
/// sons, clavier, état grisé. Une classe fille n'a qu'à dessiner son état dans <see cref="Refresh"/>.
/// </summary>
public abstract class NeonWidget : Selectable
{
    const float HoverSpeed = 9f;    // un aller en 0,11 s
    const float PressSpeed = 16f;
    const float FlashSpeed = 4.5f;

    /// <summary>Tout ce qui se voit : c'est lui qui bouge, pas la zone cliquable.</summary>
    public RectTransform Body { get; private set; }

    protected float Hover { get; private set; }
    protected float Press { get; private set; }
    protected float Flash { get; private set; }

    static float lastHoverSound;

    CanvasGroup bodyGroup;
    bool pointerInside, pointerDown, selected;
    bool dirty = true;
    float reveal = 1f;

    /// <summary>Apparition en cascade (voir UiReveal) : 0 = pas encore là, 1 = en place.</summary>
    public float Reveal
    {
        get => reveal;
        set
        {
            reveal = value;
            dirty = true;
            ShowAlpha();        // tout de suite : pas d'image où l'élément clignote avant d'arriver
        }
    }

    /// <summary>Glissement vers la droite au survol, en px.</summary>
    protected virtual float HoverSlide => 0f;

    /// <summary>Crée l'élément, sa zone sensible et son corps.</summary>
    protected static T CreateWidget<T>(Component parent, string name, float height) where T : NeonWidget
    {
        RectTransform root = NeonUI.NewRect(name, parent);
        root.Height(height);
        UiHitArea.Add(root.gameObject);

        T widget = root.gameObject.AddComponent<T>();
        widget.transition = Transition.None;
        widget.Body = NeonUI.NewRect("Corps", root);
        widget.bodyGroup = widget.Body.gameObject.AddComponent<CanvasGroup>();
        return widget;
    }

    /// <summary>Met le dessin à jour selon Hover, Press et Flash.</summary>
    protected abstract void Refresh();

    /// <summary>À appeler quand quelque chose d'affiché a changé.</summary>
    protected void MarkDirty()
    {
        dirty = true;
    }

    protected void StartFlash(float strength = 1f)
    {
        Flash = strength;
        dirty = true;
    }

    protected virtual void Update()
    {
        bool usable = IsInteractable();
        bool hot = usable && (pointerInside || pointerDown || (selected && UiRunner.KeyboardMode));
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        float hover = Mathf.MoveTowards(Hover, hot ? 1f : 0f, dt * HoverSpeed);
        float press = Mathf.MoveTowards(Press, usable && pointerDown ? 1f : 0f, dt * PressSpeed);
        float flash = Mathf.MoveTowards(Flash, 0f, dt * FlashSpeed);
        if (!dirty && hover == Hover && press == Press && flash == Flash)
            return;

        dirty = false;
        Hover = hover;
        Press = press;
        Flash = flash;

        if (Body == null)
            return;

        ShowAlpha();
        Body.anchoredPosition = new Vector2(EaseOut(Hover) * HoverSlide - (1f - reveal) * 60f, 0f);
        float scale = 1f - Press * 0.03f;
        Body.localScale = new Vector3(scale, scale, 1f);
        Refresh();
    }

    void ShowAlpha()
    {
        bodyGroup.alpha = (IsInteractable() ? 1f : 0.35f) * Mathf.Clamp01(reveal);
    }

    protected static float EaseOut(float t)
    {
        return 1f - (1f - t) * (1f - t);
    }

    // ---------- Souris et clavier ----------

    // Appelé par Selectable quand l'état change (grisé, activé...).
    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        dirty = true;
    }

    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);
        pointerInside = true;
        dirty = true;

        // Une liste qui défile sous la souris ne doit pas crépiter.
        if (IsInteractable() && Time.unscaledTime - lastHoverSound > 0.06f)
        {
            lastHoverSound = Time.unscaledTime;
            Sfx.Play(SoundId.UiHover);
        }
    }

    public override void OnPointerExit(PointerEventData eventData)
    {
        base.OnPointerExit(eventData);
        pointerInside = false;
        dirty = true;
    }

    public override void OnPointerDown(PointerEventData eventData)
    {
        base.OnPointerDown(eventData);
        if (eventData.button == PointerEventData.InputButton.Left)
            pointerDown = true;
        dirty = true;
    }

    public override void OnPointerUp(PointerEventData eventData)
    {
        base.OnPointerUp(eventData);
        pointerDown = false;
        dirty = true;

        // Après un clic, rien ne reste sélectionné : sinon Entrée ou les flèches agiraient dessus sans prévenir.
        EventSystem system = EventSystem.current;
        if (system != null && system.currentSelectedGameObject == gameObject)
            system.SetSelectedGameObject(null);
    }

    public override void OnSelect(BaseEventData eventData)
    {
        base.OnSelect(eventData);
        selected = true;
        dirty = true;

        if (UiRunner.KeyboardMode)
        {
            Sfx.Play(SoundId.UiHover);
            NeonScroll scroll = GetComponentInParent<NeonScroll>();
            if (scroll != null)
                scroll.Reveal((RectTransform)transform);
        }
    }

    public override void OnDeselect(BaseEventData eventData)
    {
        base.OnDeselect(eventData);
        selected = false;
        dirty = true;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        pointerInside = pointerDown = selected = false;
        Hover = Press = Flash = 0f;
        dirty = true;
    }
}
