using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum ButtonStyle
{
    Normal,
    /// <summary>L'action principale de l'écran : rose, pleine, une seule par écran si possible.</summary>
    Primary,
    /// <summary>Supprimer, quitter sans enregistrer... : rouge.</summary>
    Danger,
    /// <summary>Discret : sans cadre tant qu'on ne le survole pas.</summary>
    Quiet
}

/// <summary>Bouton avec texte, icône ou les deux. À créer avec NeonUI.Button ou NeonUI.IconButton.</summary>
public class NeonButton : NeonWidget, IPointerClickHandler, ISubmitHandler
{
    /// <summary>Le bouton vient d'être cliqué.</summary>
    public event Action Clicked;

    /// <summary>Le son joué au clic (UiClick par défaut).</summary>
    public SoundId ClickSound = SoundId.UiClick;

    /// <summary>La largeur suit le texte (coupé dès qu'on donne une largeur).</summary>
    public bool AutoWidth = true;

    ButtonStyle style;
    Color? accent;
    bool lit;
    float shine = 1f;
    float wasHover;

    NeonFrame frame;
    Image icon;
    TextMeshProUGUI label;
    HorizontalLayoutGroup content;

    public static NeonButton Create(Component parent, string text, UiIcon iconKind, ButtonStyle style, Action onClick)
    {
        NeonButton button = CreateWidget<NeonButton>(parent, "Bouton " + (string.IsNullOrEmpty(text) ? iconKind.ToString() : text), NeonUI.RowHeight);
        button.style = style;

        button.frame = NeonGraphic.Create<NeonFrame>("Cadre", button.Body).Stretch();
        button.frame.Cut = 12f;

        RectTransform box = NeonUI.NewRect("Contenu", button.Body);
        button.content = box.gameObject.AddComponent<HorizontalLayoutGroup>();
        button.content.childAlignment = TextAnchor.MiddleCenter;
        button.content.childForceExpandWidth = button.content.childForceExpandHeight = false;
        button.content.childControlWidth = button.content.childControlHeight = true;

        button.icon = NeonUI.Icon(box, iconKind == UiIcon.None ? UiIcon.Play : iconKind, 26f);
        button.icon.Show(iconKind != UiIcon.None);

        button.label = NeonUI.Label(box, "", 26f);
        button.label.font = style == ButtonStyle.Quiet ? NeonStyle.TextFont : NeonStyle.TitleFont;
        button.label.fontStyle = style == ButtonStyle.Quiet ? FontStyles.Normal : FontStyles.Italic;
        button.label.alignment = TextAlignmentOptions.Center;
        button.Text = text;

        if (onClick != null)
            button.Clicked += onClick;
        return button;
    }

    // ---------- Contenu ----------

    public string Text
    {
        get => label.text;
        set
        {
            label.text = value ?? "";
            label.Show(label.text.Length > 0);
            UpdateWidth();
        }
    }

    public UiIcon IconKind
    {
        set
        {
            icon.Show(value != UiIcon.None);
            if (value != UiIcon.None)
                icon.sprite = NeonSprites.Icon(value);
            UpdateWidth();
        }
    }

    public ButtonStyle Style
    {
        get => style;
        set
        {
            style = value;
            MarkDirty();
        }
    }

    /// <summary>Allumé en permanence : onglet choisi, outil actif, vignette sélectionnée.</summary>
    public bool Lit
    {
        get => lit;
        set
        {
            if (lit == value) return;
            lit = value;
            MarkDirty();
        }
    }

    /// <summary>Taille du texte ; l'icône suit.</summary>
    public NeonButton TextSize(float size)
    {
        label.fontSize = size;
        icon.Width(size * 1.05f).Height(size * 1.05f);
        UpdateWidth();
        return this;
    }

    /// <summary>Couleur néon à la place de celle du style.</summary>
    public NeonButton Accent(Color color)
    {
        accent = color;
        MarkDirty();
        return this;
    }

    /// <summary>Texte calé à gauche (listes, menus).</summary>
    public NeonButton AlignLeft()
    {
        content.childAlignment = TextAnchor.MiddleLeft;
        label.alignment = TextAlignmentOptions.Left;
        UpdateWidth();
        return this;
    }

    void UpdateWidth()
    {
        bool hasText = label.gameObject.activeSelf;
        bool hasIcon = icon.gameObject.activeSelf;
        int side = Mathf.RoundToInt(hasText ? Mathf.Max(14f, label.fontSize * 0.8f) : 6f);
        content.padding = new RectOffset(side, side, 2, 2);
        content.spacing = label.fontSize * 0.45f;

        if (!AutoWidth)
            return;

        float width = side * 2f;
        if (hasText) width += Mathf.Ceil(label.GetPreferredValues(label.text).x) + 4f;
        if (hasIcon) width += icon.rectTransform.rect.width;
        if (hasText && hasIcon) width += content.spacing;

        LayoutElement layout = GetComponent<LayoutElement>();
        layout.minWidth = 0f;
        layout.preferredWidth = hasText ? width : Mathf.Max(width, NeonUI.RowHeight);
    }

    // ---------- Clic ----------

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            Click();
    }

    public void OnSubmit(BaseEventData eventData)
    {
        Click();
    }

    /// <summary>Clique sur le bouton, comme le ferait le joueur.</summary>
    public void Click()
    {
        if (!IsActive() || !IsInteractable())
            return;

        StartFlash();
        Sfx.Play(ClickSound);
        Clicked?.Invoke();
    }

    // ---------- Dessin ----------

    protected override float HoverSlide => content.childAlignment == TextAnchor.MiddleLeft ? 14f : 0f;

    protected override void Update()
    {
        base.Update();

        // Un reflet passe sur le bouton quand la souris arrive.
        if (Hover > 0f && wasHover <= 0f)
            shine = 0f;
        wasHover = Hover;
        if (shine < 1f)
        {
            shine = Mathf.Min(1f, shine + Time.unscaledDeltaTime / 0.35f);
            frame.Shine = shine;
            frame.Redraw();
        }
    }

    protected override void Refresh()
    {
        float on = Mathf.Max(EaseOut(Hover), lit ? 0.85f : 0f);
        Color neon = accent ?? (style == ButtonStyle.Danger ? NeonStyle.Danger : style == ButtonStyle.Primary ? NeonStyle.Pink : NeonStyle.Cyan);
        Color top, bottom, border, text;
        float glow;

        if (style == ButtonStyle.Primary)
        {
            top = Color.Lerp(neon, Color.white, 0.08f + 0.18f * on);
            bottom = Color.Lerp(Color.Lerp(neon, NeonStyle.Background, 0.35f), neon, on);
            border = Color.Lerp(neon, Color.white, 0.35f + 0.4f * on);
            text = Color.white;
            glow = 0.35f + 0.35f * on;
        }
        else
        {
            float strength = style == ButtonStyle.Quiet ? on : 1f;
            Color rest = style == ButtonStyle.Danger || accent.HasValue ? neon : NeonStyle.Violet;
            border = NeonStyle.Fade(Color.Lerp(rest, neon, on), style == ButtonStyle.Quiet ? on : Mathf.Lerp(0.75f, 1f, on));
            top = NeonStyle.Fade(Color.Lerp(NeonStyle.PanelLight, neon, 0.30f * on), 0.97f * strength);
            bottom = NeonStyle.Fade(Color.Lerp(NeonStyle.Panel, neon, 0.12f * on), 0.97f * strength);
            text = Color.Lerp(style == ButtonStyle.Quiet ? NeonStyle.TextDim : NeonStyle.Text, Color.white, on);
            glow = Mathf.Lerp(0.12f, 0.6f, on) * strength;
        }

        if (Flash > 0f)
        {
            top = Color.Lerp(top, Color.white, Flash * 0.7f);
            bottom = Color.Lerp(bottom, Color.white, Flash * 0.45f);
            glow = Mathf.Max(glow, Flash);
        }

        frame.FillTop = top;
        frame.FillBottom = bottom;
        frame.Border = border;
        frame.GlowStrength = glow;
        frame.Redraw();

        label.color = text;
        icon.color = style == ButtonStyle.Primary ? text : Color.Lerp(text, neon, 0.35f + 0.4f * on);
    }
}
