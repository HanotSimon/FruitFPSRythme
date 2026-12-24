using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Petit panneau qui s'ouvre contre un élément (liste déroulante, choix de couleur, menu). Un clic ailleurs ou
/// Échap le ferme. Un seul à la fois.
/// </summary>
public class UiPopup : MonoBehaviour, IPointerDownHandler
{
    static UiPopup current;

    /// <summary>Où mettre le contenu.</summary>
    public RectTransform Content { get; private set; }

    Action onClose;
    CanvasGroup group;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        current = null;
    }

    /// <summary>Ouvre un panneau de cette taille sous l'élément (ou au-dessus, s'il n'y a pas la place).</summary>
    public static UiPopup Open(Component anchor, float width, float height, Action onClose = null)
    {
        CloseCurrent();

        RectTransform root = NeonUI.CreateCanvas("Panneau volant", NeonUI.PopupOrder);
        UiPopup popup = root.gameObject.AddComponent<UiPopup>();
        popup.onClose = onClose;
        popup.group = root.gameObject.AddComponent<CanvasGroup>();
        UiHitArea.Add(NeonUI.NewRect("Fond", root).gameObject);

        Rect around = NeonUI.ScreenRect(anchor);
        Vector2 screen = NeonUI.ScreenSize;
        float x = Mathf.Clamp(around.xMin, 12f, Mathf.Max(12f, screen.x - width - 12f));
        bool below = around.yMin - 8f - height > 12f || around.yMin > screen.y - around.yMax;
        float y = below ? around.yMin - 8f - height : around.yMax + 8f;
        y = Mathf.Clamp(y, 12f, Mathf.Max(12f, screen.y - height - 12f));

        NeonFrame frame = NeonUI.Panel(root, NeonStyle.Cyan).Place(TextAnchor.LowerLeft, x, y, width, height);
        frame.Corner = false;
        popup.Content = NeonUI.NewRect("Contenu", frame);

        current = popup;
        UiRunner.PushKeys(popup, popup.Close);
        UiFade.Fade(popup.group, 0f, 1f, 0.1f);
        return popup;
    }

    public static void CloseCurrent()
    {
        if (current != null)
            current.Close();
    }

    public void Close()
    {
        if (current != this)
            return;

        current = null;
        UiRunner.PopKeys(this);
        group.blocksRaycasts = false;
        UiFade.Fade(group, group.alpha, 0f, 0.08f, () => Destroy(gameObject));
        onClose?.Invoke();
    }

    // Clic à côté du panneau.
    public void OnPointerDown(PointerEventData eventData)
    {
        if (!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)Content.parent, eventData.position))
            Close();
    }

    void OnDestroy()
    {
        UiRunner.PopKeys(this);
    }
}
