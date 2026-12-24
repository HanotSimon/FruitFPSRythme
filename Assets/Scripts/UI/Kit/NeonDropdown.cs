using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Liste déroulante, pour un choix long. À créer avec NeonUI.Dropdown.</summary>
public class NeonDropdown : NeonRow, IPointerClickHandler, ISubmitHandler
{
    const float ItemHeight = 46f;
    const int VisibleItems = 9;

    public event Action<int> Changed;

    string[] options = Array.Empty<string>();
    int index;
    bool open;

    NeonFrame frame;
    TextMeshProUGUI text;
    Image arrow;

    public static NeonDropdown Create(Component parent, string label, string[] options, int index, Action<int> onChange)
    {
        NeonDropdown dropdown = CreateRow<NeonDropdown>(parent, label, "Liste");
        dropdown.frame = NeonGraphic.Create<NeonFrame>("Cadre", dropdown.Field).Stretch(0f, 3f, 0f, 3f);
        dropdown.frame.Cut = 8f;
        dropdown.text = NeonUI.Label(dropdown.Field, "", 24f).Stretch(16f, 0f, 44f, 0f);
        dropdown.arrow = NeonUI.Icon(dropdown.Field, UiIcon.Down, 18f).Place(TextAnchor.MiddleRight, 16f, 0f, 18f, 18f);
        dropdown.SetOptions(options, index);
        if (onChange != null)
            dropdown.Changed += onChange;
        return dropdown;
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
        if (newIndex < 0 || newIndex >= options.Length || newIndex == index)
            return;

        index = newIndex;
        text.text = Current;
        if (notify)
            Changed?.Invoke(index);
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

    void Open()
    {
        if (!IsActive() || !IsInteractable() || options.Length == 0)
            return;

        Sfx.Play(SoundId.UiClick);
        open = true;
        MarkDirty();

        float height = Mathf.Min(options.Length, VisibleItems) * ItemHeight + 28f;
        UiPopup popup = UiPopup.Open(Field, NeonUI.ScreenRect(Field).width, height, () =>
        {
            open = false;
            MarkDirty();
        });

        NeonScroll list = NeonUI.ScrollList(popup.Content, 0f).Stretch(4f, 4f, 4f, 4f);
        for (int i = 0; i < options.Length; i++)
        {
            int choice = i;
            NeonButton item = NeonUI.Button(list.Content, options[i], () =>
            {
                popup.Close();
                SetIndex(choice, true);
            }, ButtonStyle.Quiet).AlignLeft().Height(ItemHeight);
            item.Lit = i == index;
            if (i == index)
                list.RevealSoon(item.Rect());
        }
    }

    protected override void Refresh()
    {
        base.Refresh();
        float on = open ? 1f : EaseOut(Hover);
        frame.SetBorder(NeonStyle.Fade(Color.Lerp(NeonStyle.Violet, NeonStyle.Cyan, on), 0.6f + 0.4f * on), 0.1f + 0.35f * on);
        arrow.color = Color.Lerp(NeonStyle.TextDim, NeonStyle.Cyan, on);
        arrow.rectTransform.localScale = new Vector3(1f, open ? -1f : 1f, 1f);
    }
}
