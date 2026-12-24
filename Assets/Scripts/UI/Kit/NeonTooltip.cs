using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>Info-bulle d'un élément : apparaît quand la souris s'y attarde. À poser avec .Tip("...").</summary>
public class NeonTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
{
    const float Delay = 0.45f;
    const float MaxWidth = 420f;

    static RectTransform bubble;
    static TextMeshProUGUI label;
    static CanvasGroup group;
    static NeonTooltip shown;
    static float lastShown = -10f;

    [TextArea] public string Text = "";

    bool inside;
    float timer;
    string shownText;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        bubble = null;
        label = null;
        group = null;
        shown = null;
        lastShown = -10f;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        inside = true;
        // En passant d'un bouton à son voisin, l'info-bulle suivante arrive tout de suite.
        timer = Time.unscaledTime - lastShown < 0.3f ? Delay : 0f;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        inside = false;
        Hide();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        inside = false;
        Hide();
    }

    void OnDisable()
    {
        inside = false;
        Hide();
    }

    void Update()
    {
        if (!inside || string.IsNullOrEmpty(Text))
            return;

        timer += Time.unscaledDeltaTime;
        if (timer < Delay)
            return;

        if (shown != this || shownText != Text)
            Show();
        Follow();
        lastShown = Time.unscaledTime;
    }

    void Show()
    {
        if (bubble == null)
            CreateBubble();

        shown = this;
        shownText = Text;
        label.text = Text;
        Vector2 size = label.GetPreferredValues(Text, MaxWidth, 0f);
        bubble.sizeDelta = new Vector2(Mathf.Min(MaxWidth, Mathf.Ceil(size.x) + 2f) + 32f, Mathf.Ceil(size.y) + 20f);
        UiFade.Fade(group, 0f, 1f, 0.08f);
    }

    void Hide()
    {
        if (shown != this)
            return;

        shown = null;
        if (group != null)
            UiFade.Fade(group, group.alpha, 0f, 0.06f);
    }

    static void Follow()
    {
        if (Mouse.current == null)
            return;

        Vector2 screen = NeonUI.ScreenSize;
        Vector2 mouse = Mouse.current.position.ReadValue() / NeonUI.ScreenScale;
        Vector2 size = bubble.sizeDelta;

        float x = mouse.x + 20f;
        if (x + size.x > screen.x - 8f)
            x = mouse.x - 12f - size.x;
        float y = mouse.y - 26f - size.y;
        if (y < 8f)
            y = mouse.y + 18f;
        bubble.anchoredPosition = new Vector2(Mathf.Max(8f, x), Mathf.Min(y, screen.y - size.y - 8f));
    }

    static void CreateBubble()
    {
        RectTransform root = NeonUI.CreateCanvas("Info-bulle", NeonUI.TooltipOrder, false);
        DontDestroyOnLoad(root.gameObject);
        group = root.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;

        NeonFrame frame = NeonGraphic.Create<NeonFrame>("Bulle", root);
        frame.Cut = 8f;
        frame.BorderWidth = 1.5f;
        frame.SetFill(NeonStyle.PanelLight, NeonStyle.Panel);
        frame.SetBorder(NeonStyle.Cyan, 0.25f);
        bubble = frame.Place(TextAnchor.LowerLeft, 0f, 0f, 100f, 40f).rectTransform;
        label = NeonUI.Paragraph(frame, "", 20f).Stretch(16f, 10f, 16f, 10f);
    }
}
