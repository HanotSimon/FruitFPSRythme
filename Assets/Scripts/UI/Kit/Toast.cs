using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Petits messages qui passent en bas de l'écran sans rien bloquer.
/// <code>Toast.Success("Map enregistrée");</code>
/// </summary>
public class Toast : MonoBehaviour
{
    const float Slide = 0.18f;
    const float Spacing = 10f;
    const int MaxVisible = 4;

    static readonly List<Toast> Visible = new List<Toast>();
    static RectTransform root;

    RectTransform rect;
    CanvasGroup group;
    string message;
    float age, life, height, y;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Visible.Clear();
        root = null;
    }

    public static void Info(string text)
    {
        Show(text, UiIcon.Info, NeonStyle.Cyan, 3f);
    }

    public static void Success(string text)
    {
        Show(text, UiIcon.Check, NeonStyle.Success, 2.6f);
    }

    public static void Error(string text)
    {
        Sfx.Play(SoundId.UiError);
        Show(text, UiIcon.Warning, NeonStyle.Danger, 6f);
    }

    /// <summary>Message avec l'icône et la couleur de son choix.</summary>
    public static void Show(string text, UiIcon icon, Color neon, float seconds)
    {
        Visible.RemoveAll(t => t == null);

        // Le même message deux fois de suite : on le prolonge au lieu de l'empiler.
        foreach (Toast other in Visible)
        {
            if (other.message == text)
            {
                other.life = other.age + seconds;
                return;
            }
        }

        if (root == null)
        {
            root = NeonUI.CreateCanvas("Messages", NeonUI.ToastOrder, false);
            DontDestroyOnLoad(root.gameObject);
        }

        const float maxText = 760f;
        NeonFrame frame = NeonGraphic.Create<NeonFrame>("Message", root);
        frame.SetFill(NeonStyle.PanelLight, NeonStyle.Panel);
        frame.SetBorder(neon, 0.45f);

        NeonUI.Icon(frame, icon, 28f, neon).Place(TextAnchor.MiddleLeft, 20f, 0f, 28f, 28f);
        TextMeshProUGUI label = NeonUI.Paragraph(frame, text, 24f);
        label.alignment = TextAlignmentOptions.Left;
        Vector2 size = label.GetPreferredValues(text, maxText, 0f);
        float width = Mathf.Min(maxText, Mathf.Ceil(size.x) + 2f);
        float tall = Mathf.Ceil(size.y);
        label.Stretch(62f, 14f, 24f, 14f);

        Toast toast = frame.gameObject.AddComponent<Toast>();
        toast.message = text;
        toast.life = seconds;
        toast.height = Mathf.Max(56f, tall + 28f);
        toast.rect = frame.rectTransform;
        toast.group = frame.gameObject.AddComponent<CanvasGroup>();
        toast.group.blocksRaycasts = false;
        toast.group.alpha = 0f;
        frame.Place(TextAnchor.LowerCenter, 0f, 60f, width + 86f, toast.height);

        Visible.Insert(0, toast);       // le plus récent en bas
        if (Visible.Count > MaxVisible)
        {
            Toast oldest = Visible[Visible.Count - 1];
            oldest.life = Mathf.Min(oldest.life, oldest.age + Slide);
        }
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        age += dt;
        if (age >= life)
        {
            Visible.Remove(this);
            Destroy(gameObject);
            return;
        }

        float target = 90f;
        foreach (Toast other in Visible)
        {
            if (other == this) break;
            if (other != null) target += other.height + Spacing;
        }

        float enter = Mathf.Clamp01(age / Slide), leave = Mathf.Clamp01((life - age) / Slide);
        y = age <= dt ? target : Mathf.Lerp(y, target, 1f - Mathf.Exp(-16f * dt));
        rect.anchoredPosition = new Vector2(0f, y - 40f * (1f - enter) * (1f - enter));
        group.alpha = Mathf.Min(enter, leave);
    }
}
