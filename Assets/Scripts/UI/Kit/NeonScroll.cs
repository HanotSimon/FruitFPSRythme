using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Liste verticale qui défile en douceur à la molette, avec une barre fine. Remplir <see cref="Content"/>.
/// À créer avec NeonUI.ScrollList.
/// </summary>
public class NeonScroll : ScrollRect
{
    const float WheelStep = 110f;
    const float EdgeMargin = 12f;       // place laissée aux halos, que le masque couperait net

    public RectTransform Content => content;

    float target;
    bool gliding;
    RectTransform revealNext;
    int revealFrame;

    public static NeonScroll Create(Component parent, float spacing)
    {
        RectTransform root = NeonUI.NewRect("Liste", parent);
        UiHitArea.Add(root.gameObject);         // la molette marche aussi entre deux éléments

        RectTransform view = NeonUI.NewRect("Fenêtre", root);
        view.gameObject.AddComponent<RectMask2D>();

        RectTransform column = NeonUI.Column(view, spacing);
        VerticalLayoutGroup group = column.GetComponent<VerticalLayoutGroup>();
        group.padding = new RectOffset((int)EdgeMargin, (int)EdgeMargin + 12, (int)EdgeMargin, (int)EdgeMargin);
        column.anchorMin = new Vector2(0f, 1f);
        column.anchorMax = new Vector2(1f, 1f);
        column.pivot = new Vector2(0.5f, 1f);
        column.sizeDelta = Vector2.zero;
        column.anchoredPosition = Vector2.zero;
        column.FitHeight();

        RectTransform bar = NeonUI.NewRect("Barre", root).DockRight(8f, 6f, 6f, 2f);
        UiHitArea.Add(bar.gameObject);
        NeonFrame rail = NeonGraphic.Create<NeonFrame>("Rail", bar).Stretch(2f, 0f, 2f, 0f);
        rail.Cut = 0f;
        rail.BorderWidth = 0f;
        rail.SetFill(NeonStyle.Fade(NeonStyle.Violet, 0.25f), NeonStyle.Fade(NeonStyle.Violet, 0.25f));
        NeonFrame handle = NeonGraphic.Create<NeonFrame>("Poignée", bar).Stretch();
        handle.Cut = 3f;
        handle.BorderWidth = 0f;
        handle.raycastTarget = true;
        handle.SetFill(NeonStyle.Pink, NeonStyle.Violet);

        Scrollbar scrollbar = bar.gameObject.AddComponent<Scrollbar>();
        scrollbar.transition = Selectable.Transition.None;
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        scrollbar.handleRect = handle.rectTransform;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;

        NeonScroll scroll = root.gameObject.AddComponent<NeonScroll>();
        scroll.viewport = view;
        scroll.content = column;
        scroll.horizontal = false;
        scroll.movementType = MovementType.Clamped;
        scroll.inertia = false;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollbarVisibility.AutoHide;
        return scroll;
    }

    float MaxScroll => Mathf.Max(0f, content.rect.height - viewport.rect.height);

    /// <summary>Revient tout en haut.</summary>
    public void ScrollToTop()
    {
        gliding = false;
        SetContentAnchoredPosition(new Vector2(content.anchoredPosition.x, 0f));
    }

    /// <summary>Fait défiler juste ce qu'il faut pour voir cet élément.</summary>
    public void Reveal(RectTransform element)
    {
        if (element == null || !element.IsChildOf(content))
            return;

        Vector3 low = content.InverseTransformPoint(element.TransformPoint(new Vector3(0f, element.rect.yMin)));
        Vector3 high = content.InverseTransformPoint(element.TransformPoint(new Vector3(0f, element.rect.yMax)));
        float from = -high.y - 24f, to = -low.y + 24f;
        float now = gliding ? target : content.anchoredPosition.y;
        if (from < now)
            GlideTo(from);
        else if (to > now + viewport.rect.height)
            GlideTo(to - viewport.rect.height);
    }

    /// <summary>Pareil, une fois que la mise en page est faite (élément créé à l'instant).</summary>
    public void RevealSoon(RectTransform element)
    {
        revealNext = element;
        revealFrame = Time.frameCount + 1;
    }

    void GlideTo(float position)
    {
        target = Mathf.Clamp(position, 0f, MaxScroll);
        gliding = true;
    }

    public override void OnScroll(PointerEventData eventData)
    {
        float wheel = eventData.scrollDelta.y;
        if (!IsActive() || wheel == 0f)
            return;

        // Le nombre de px par cran dépend de la souris et du système : on ne garde que « un cran ».
        float notches = Mathf.Clamp(wheel, -1f, 1f);
        GlideTo((gliding ? target : content.anchoredPosition.y) - notches * WheelStep);
    }

    // Pas de glissement à la souris : un clic qui dérape de quelques px reste un clic.
    public override void OnInitializePotentialDrag(PointerEventData eventData)
    {
        eventData.pointerDrag = null;
    }

    public override void OnBeginDrag(PointerEventData eventData) { }
    public override void OnDrag(PointerEventData eventData) { }
    public override void OnEndDrag(PointerEventData eventData) { }

    protected override void LateUpdate()
    {
        if (revealNext != null && Time.frameCount >= revealFrame)
        {
            Reveal(revealNext);
            revealNext = null;
        }

        if (gliding)
        {
            // Le joueur attrape la barre : c'est elle qui commande.
            if (UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
                gliding = false;

            target = Mathf.Clamp(target, 0f, MaxScroll);
            float now = content.anchoredPosition.y;
            float next = Mathf.Lerp(now, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            if (Mathf.Abs(target - next) < 0.5f)
            {
                next = target;
                gliding = false;
            }
            SetContentAnchoredPosition(new Vector2(content.anchoredPosition.x, next));
        }

        base.LateUpdate();
    }
}
