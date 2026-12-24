using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// La boîte à outils de l'interface : tout est créé par code, dans le style « néon metal ».
/// Une fonction = un élément, ajouté à la suite dans son parent. On lit donc un écran de haut en bas.
///
/// Exemple complet :
/// <code>
/// public class PetitEcran : UiScreen
/// {
///     protected override void Build(RectTransform root)
///     {
///         NeonUI.Veil(root, 0.9f);
///         NeonFrame panel = NeonUI.Panel(root).Place(TextAnchor.MiddleCenter, 0, 0, 900, 640);
///         RectTransform column = NeonUI.Column(panel, 14, 40);
///
///         NeonUI.Title(column, "RÉGLAGES");
///         NeonUI.Separator(column);
///         NeonUI.Slider(column, "Volume", 0, 1, GameSettings.Current.musicVolume,
///             v => { GameSettings.Current.musicVolume = v; GameSettings.Apply(false); }, onRelease: _ => GameSettings.Apply()).Percent();
///         NeonUI.Toggle(column, "Plein écran", Screen.fullScreen, on => Screen.fullScreen = on).Tip("Ou Alt + Entrée");
///         NeonUI.Choice(column, "Difficulté", new[] { "Facile", "Normal", "Difficile" }, 1, i => Debug.Log(i));
///         NeonUI.Space(column);                         // pousse la suite vers le bas
///
///         RectTransform row = NeonUI.Row(column, 14, TextAnchor.MiddleRight);
///         NeonUI.Button(row, "Retour", Close, ButtonStyle.Quiet, UiIcon.Left);
///         NeonUI.Button(row, "JOUER", () => Toast.Info("C'est parti !"), ButtonStyle.Primary, UiIcon.Play).Height(64);
///     }
/// }
/// // Ailleurs : UiScreen.Open&lt;PetitEcran&gt;();
/// </code>
///
/// Dans une colonne ou une ligne (Column, Row, Card, ScrollList), la place se règle avec Width, Height, FillWidth...
/// Ailleurs, un élément se pose avec Place, Stretch ou Dock... (voir <see cref="UiLayout"/>).
/// </summary>
public static class NeonUI
{
    // Ordre d'affichage des canvas, du fond vers le dessus.
    public const int HudOrder = 0;
    public const int ScreenOrder = 100;
    public const int ModalOrder = 500;
    public const int PopupOrder = 700;
    public const int ToastOrder = 800;
    public const int TooltipOrder = 900;
    public const int TransitionOrder = 1000;

    /// <summary>Hauteur normale d'un bouton ou d'un réglage.</summary>
    public const float RowHeight = 52f;

    static readonly Vector2 Reference = new Vector2(1920f, 1080f);

    // ---------- Canvas ----------

    /// <summary>
    /// Crée un canvas plein écran bien réglé (et l'EventSystem s'il manque), et renvoie sa racine.
    /// </summary>
    /// <param name="clickable">Faux pour un affichage que la souris traverse.</param>
    public static RectTransform CreateCanvas(string name, int order = ScreenOrder, bool clickable = true)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        // Les textes lumineux ont besoin de ces données dans leur maillage.
        canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2 |
                                          AdditionalCanvasShaderChannels.TexCoord3 | AdditionalCanvasShaderChannels.Normal |
                                          AdditionalCanvasShaderChannels.Tangent;

        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = Reference;
        // Toujours au moins 1920 × 1080 : sur un écran très large ou très carré, rien ne se chevauche.
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        if (clickable)
        {
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
        }

        _ = UiRunner.Instance;
        return (RectTransform)go.transform;
    }

    /// <summary>Un seul EventSystem par scène, branché sur le nouveau système d'entrées.</summary>
    public static void EnsureEventSystem()
    {
        EventSystem system = EventSystem.current != null ? EventSystem.current : UnityEngine.Object.FindAnyObjectByType<EventSystem>();
        if (system == null)
        {
            GameObject go = new GameObject("EventSystem");
            system = go.AddComponent<EventSystem>();
        }

        if (!system.TryGetComponent(out InputSystemUIInputModule _))
        {
            foreach (BaseInputModule old in system.GetComponents<BaseInputModule>())
                UnityEngine.Object.Destroy(old);
            system.gameObject.AddComponent<InputSystemUIInputModule>();
        }

        system.sendNavigationEvents = UiRunner.Navigation;
    }

    /// <summary>Px réels pour un px de référence (1920×1080).</summary>
    public static float ScreenScale =>
        Mathf.Max(0.01f, Mathf.Sqrt(Screen.width / Reference.x * (Screen.height / Reference.y)));

    /// <summary>Taille de l'écran en px de référence : 1920×1080 en 16:9, plus large en 21:9.</summary>
    public static Vector2 ScreenSize => new Vector2(Screen.width, Screen.height) / ScreenScale;

    static readonly Vector3[] Corners = new Vector3[4];

    /// <summary>Place d'un élément à l'écran, en px de référence depuis le coin en bas à gauche.</summary>
    public static Rect ScreenRect(Component element)
    {
        element.Rect().GetWorldCorners(Corners);
        float scale = ScreenScale;
        return Rect.MinMaxRect(Corners[0].x / scale, Corners[0].y / scale, Corners[2].x / scale, Corners[2].y / scale);
    }

    // ---------- État de la souris et du clavier ----------

    /// <summary>La souris est sur l'interface (ou glisse un curseur) : le clic n'est pas pour la scène 3D.</summary>
    public static bool PointerOverUI =>
        UiRunner.Dragging || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject());

    /// <summary>Un champ de texte est en cours de saisie : pas de raccourcis clavier.</summary>
    public static bool IsTyping => UiRunner.IsTyping;

    /// <summary>Un écran, une fenêtre ou une liste déroulante est ouvert et reçoit Échap.</summary>
    public static bool AnythingOpen => UiRunner.AnythingOpen;

    /// <summary>Échap vient déjà de fermer quelque chose pendant cette image.</summary>
    public static bool EscapeUsed => UiRunner.EscapeUsed;

    /// <summary>
    /// Parcours de l'interface aux flèches et à Entrée. À couper dans le créateur, où les flèches poussent les objets.
    /// Se rallume tout seul au changement de scène.
    /// </summary>
    public static bool KeyboardNavigation
    {
        get => UiRunner.Navigation;
        set => UiRunner.Navigation = value;
    }

    // ---------- Mise en page ----------

    /// <summary>Un objet vide. Hors d'un groupe de mise en page, il remplit son parent.</summary>
    public static RectTransform NewRect(string name, Component parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent.transform, false);
        Settle(rect);
        return rect;
    }

    // Dans une colonne, un élément prend toute la largeur ; hors d'un groupe, toute la place.
    static void Settle(RectTransform rect)
    {
        if (rect.parent.TryGetComponent(out LayoutGroup group))
        {
            if (group is VerticalLayoutGroup)
            {
                if (!rect.TryGetComponent(out LayoutElement layout))
                    layout = rect.gameObject.AddComponent<LayoutElement>();
                layout.flexibleWidth = 1f;
            }
        }
        else
        {
            rect.Stretch();
        }
    }

    /// <summary>Colonne : les éléments s'empilent de haut en bas et prennent toute la largeur.</summary>
    public static RectTransform Column(Component parent, float spacing = 12f, float padding = 0f, TextAnchor align = TextAnchor.UpperLeft)
    {
        RectTransform rect = NewRect("Colonne", parent);
        AddColumn(rect, spacing, padding, align);
        return rect;
    }

    static void AddColumn(RectTransform rect, float spacing, float padding, TextAnchor align)
    {
        VerticalLayoutGroup group = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        int side = Mathf.RoundToInt(padding);
        group.padding = new RectOffset(side, side, side, side);
        group.spacing = spacing;
        group.childAlignment = align;
        group.childControlWidth = group.childControlHeight = true;
        group.childForceExpandWidth = group.childForceExpandHeight = false;
    }

    /// <summary>Ligne : les éléments se suivent de gauche à droite, à leur largeur naturelle (voir FillWidth).</summary>
    public static RectTransform Row(Component parent, float spacing = 12f, TextAnchor align = TextAnchor.MiddleLeft)
    {
        RectTransform rect = NewRect("Ligne", parent);
        HorizontalLayoutGroup group = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
        group.spacing = spacing;
        group.childAlignment = align;
        group.childControlWidth = group.childControlHeight = true;
        group.childForceExpandWidth = group.childForceExpandHeight = false;
        return rect;
    }

    /// <summary>Grille de cases de même taille, qui passe à la ligne toute seule.</summary>
    public static RectTransform Grid(Component parent, float cellWidth, float cellHeight, float spacing = 12f)
    {
        RectTransform rect = NewRect("Grille", parent);
        GridLayoutGroup group = rect.gameObject.AddComponent<GridLayoutGroup>();
        group.cellSize = new Vector2(cellWidth, cellHeight);
        group.spacing = new Vector2(spacing, spacing);
        return rect;
    }

    /// <summary>Liste verticale qui défile. Ajouter les éléments dans son Content.</summary>
    public static NeonScroll ScrollList(Component parent, float spacing = 8f)
    {
        return NeonScroll.Create(parent, spacing);
    }

    /// <summary>Vide. Sans taille, il prend toute la place qui reste et pousse la suite au bout.</summary>
    public static RectTransform Space(Component parent, float size = 0f)
    {
        RectTransform rect = NewRect("Vide", parent);
        bool row = parent.TryGetComponent(out HorizontalLayoutGroup _);
        if (row)
            return size > 0f ? rect.Width(size) : rect.FillWidth();
        return size > 0f ? rect.Height(size) : rect.FillHeight();
    }

    // ---------- Fonds et décors ----------

    /// <summary>Panneau à coins coupés. Son contenu se place dedans librement, ou avec Column(panel, espace, marge).</summary>
    public static NeonFrame Panel(Component parent, Color? neon = null)
    {
        RectTransform rect = NewRect("Panneau", parent);
        rect.gameObject.AddComponent<CanvasRenderer>();
        NeonFrame frame = rect.gameObject.AddComponent<NeonFrame>();
        frame.raycastTarget = true;         // un panneau arrête la souris : pas de clic à travers
        frame.Cut = 22f;
        frame.GlowSize = 28f;
        frame.Corner = true;
        frame.SetFill(NeonStyle.Fade(NeonStyle.PanelLight, 0.97f), NeonStyle.Fade(NeonStyle.Panel, 0.97f));
        frame.SetBorder(neon ?? NeonStyle.Violet, 0.35f);
        return frame;
    }

    /// <summary>Panneau dont la hauteur suit son contenu : c'est déjà une colonne, on y ajoute directement les éléments.</summary>
    public static NeonFrame Card(Component parent, float spacing = 12f, float padding = 20f, Color? neon = null)
    {
        NeonFrame frame = Panel(parent, neon);
        AddColumn(frame.rectTransform, spacing, padding, TextAnchor.UpperLeft);
        return frame;
    }

    /// <summary>Voile sombre plein écran, qui arrête aussi les clics.</summary>
    public static Image Veil(Component parent, float alpha = 0.8f)
    {
        Image veil = Picture(parent, null, NeonStyle.Fade(NeonStyle.Background, alpha));
        veil.name = "Voile";
        veil.raycastTarget = true;
        return veil;
    }

    /// <summary>Image colorée (sprite à null : un aplat).</summary>
    public static Image Picture(Component parent, Sprite sprite, Color color)
    {
        RectTransform rect = NewRect("Image", parent);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        if (sprite != null && sprite.border.sqrMagnitude > 0f)
            image.type = Image.Type.Sliced;
        return image;
    }

    /// <summary>Texture (vignette d'un objet...).</summary>
    public static RawImage Picture(Component parent, Texture texture)
    {
        RectTransform rect = NewRect("Vignette", parent);
        RawImage image = rect.gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        return image;
    }

    public static Image Icon(Component parent, UiIcon icon, float size = 28f, Color? color = null)
    {
        Image image = Picture(parent, NeonSprites.Icon(icon), color ?? NeonStyle.Text);
        image.name = "Icône " + icon;
        image.preserveAspect = true;
        return image.Width(size).Height(size);
    }

    /// <summary>Fin éclair horizontal qui sépare deux parties.</summary>
    public static NeonBolt Separator(Component parent, Color? neon = null)
    {
        NeonBolt bolt = Bolt(parent, neon ?? NeonStyle.Pink);
        bolt.name = "Séparateur";
        bolt.Jag = 3f;
        bolt.Thickness = 1.6f;
        bolt.Changes = 5f;
        return bolt.Height(14f);
    }

    /// <summary>Éclair animé, de gauche à droite de son rectangle.</summary>
    public static NeonBolt Bolt(Component parent, Color neon)
    {
        RectTransform rect = NewRect("Éclair", parent);
        rect.gameObject.AddComponent<CanvasRenderer>();
        NeonBolt bolt = rect.gameObject.AddComponent<NeonBolt>();
        bolt.raycastTarget = false;
        bolt.Neon = neon;
        return bolt;
    }

    /// <summary>Le logo du jeu, ajusté à la taille de son rectangle.</summary>
    public static NeonLogo Logo(Component parent, bool twoLines = true)
    {
        RectTransform rect = NewRect("Logo", parent);
        rect.gameObject.AddComponent<CanvasRenderer>();
        NeonLogo logo = rect.gameObject.AddComponent<NeonLogo>();
        logo.raycastTarget = false;
        logo.TwoLines = twoLines;
        return logo;
    }

    // ---------- Textes ----------

    /// <summary>Titre en Impact italique, entouré d'une lueur.</summary>
    public static TextMeshProUGUI Title(Component parent, string text, float size = 64f, Color? neon = null)
    {
        TextMeshProUGUI title = Label(parent, text, size);
        title.name = "Titre";
        title.font = NeonStyle.TitleFont;
        title.fontStyle = FontStyles.Italic;
        title.overflowMode = TextOverflowModes.Overflow;
        return title.Glow(neon ?? NeonStyle.Pink, 0.7f);
    }

    /// <summary>Texte sur une ligne, coupé par « … » s'il ne tient pas.</summary>
    public static TextMeshProUGUI Label(Component parent, string text, float size = 24f, Color? color = null)
    {
        RectTransform rect = NewRect("Texte", parent);
        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = NeonStyle.TextFont;
        label.fontSize = size;
        label.color = color ?? NeonStyle.Text;
        label.alignment = TextAlignmentOptions.Left;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.raycastTarget = false;
        label.text = text ?? "";
        return label;
    }

    /// <summary>Texte sur plusieurs lignes.</summary>
    public static TextMeshProUGUI Paragraph(Component parent, string text, float size = 24f, Color? color = null)
    {
        TextMeshProUGUI label = Label(parent, text, size, color ?? Color.Lerp(NeonStyle.TextDim, NeonStyle.Text, 0.6f));
        label.alignment = TextAlignmentOptions.TopLeft;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Overflow;
        return label;
    }

    /// <summary>Titre d'une partie dans un panneau (petites capitales colorées).</summary>
    public static TextMeshProUGUI Heading(Component parent, string text, Color? color = null)
    {
        TextMeshProUGUI label = Label(parent, (text ?? "").ToUpper(French), 26f, color ?? NeonStyle.Cyan);
        label.font = NeonStyle.TitleFont;
        label.fontStyle = FontStyles.Italic;
        label.characterSpacing = 3f;
        return label;
    }

    // ---------- Boutons ----------

    public static NeonButton Button(Component parent, string text, Action onClick, ButtonStyle style = ButtonStyle.Normal, UiIcon icon = UiIcon.None)
    {
        return NeonButton.Create(parent, text, icon, style, onClick);
    }

    /// <summary>Bouton carré avec une icône. Toujours lui donner une info-bulle : une icône seule se devine mal.</summary>
    public static NeonButton IconButton(Component parent, UiIcon icon, Action onClick, string tip, ButtonStyle style = ButtonStyle.Normal, float size = RowHeight)
    {
        return NeonButton.Create(parent, "", icon, style, onClick).TextSize(size * 0.5f).Width(size).Height(size).Tip(tip);
    }

    // ---------- Réglages ----------

    public static NeonToggle Toggle(Component parent, string label, bool value, Action<bool> onChange)
    {
        return NeonToggle.Create(parent, label, value, onChange);
    }

    /// <summary>Curseur. La valeur s'affiche avec son unité et peut être tapée au clavier.</summary>
    /// <param name="onChange">À chaque mouvement.</param>
    /// <param name="step">Pas entre deux valeurs (0 = continu).</param>
    /// <param name="onRelease">Une seule fois, quand le réglage est fini : enregistrer, ajouter une étape d'historique...</param>
    public static NeonSlider Slider(Component parent, string label, float min, float max, float value, Action<float> onChange,
        string unit = "", float step = 0f, Action<float> onRelease = null)
    {
        return NeonSlider.Create(parent, label, min, max, value, onChange, unit, step, onRelease);
    }

    /// <summary>◄ valeur ►, pour quelques possibilités.</summary>
    public static NeonChoice Choice(Component parent, string label, string[] options, int index, Action<int> onChange)
    {
        return NeonChoice.Create(parent, label, options, index, onChange);
    }

    /// <summary>Liste déroulante, pour un choix plus long.</summary>
    public static NeonDropdown Dropdown(Component parent, string label, string[] options, int index, Action<int> onChange)
    {
        return NeonDropdown.Create(parent, label, options, index, onChange);
    }

    /// <summary>Champ de texte.</summary>
    /// <param name="onSubmit">Quand le texte est validé (Entrée, ou clic ailleurs).</param>
    /// <param name="onChange">À chaque lettre.</param>
    public static NeonTextField TextField(Component parent, string label, string value, Action<string> onSubmit,
        string placeholder = "", int maxLength = 60, Action<string> onChange = null)
    {
        return NeonTextField.Create(parent, label, value, placeholder, onSubmit, onChange, maxLength);
    }

    /// <summary>Couleur : une pastille qui ouvre un sélecteur.</summary>
    public static NeonColorField ColorField(Component parent, string label, Color value, Action<Color> onChange, Action<Color> onRelease = null)
    {
        return NeonColorField.Create(parent, label, value, onChange, onRelease);
    }

    // ---------- Onglets et jauges ----------

    /// <summary>Onglets avec leurs pages : remplir tabs.Page(0), tabs.Page(1)...</summary>
    public static NeonTabs Tabs(Component parent, string[] names, UiIcon[] icons = null, float barHeight = RowHeight, Action<int> onChange = null)
    {
        return NeonTabs.Create(parent, names, icons, true, barHeight, onChange);
    }

    /// <summary>La barre d'onglets seule, quand un même contenu se filtre (catégories...). names à null : icônes seules.</summary>
    public static NeonTabs TabBar(Component parent, string[] names, UiIcon[] icons, Action<int> onChange, float barHeight = RowHeight)
    {
        return NeonTabs.Create(parent, names, icons, false, barHeight, onChange);
    }

    /// <summary>Jauge de 0 à 1.</summary>
    public static NeonProgress ProgressBar(Component parent, float value, Color? neon = null, float height = 22f)
    {
        RectTransform rect = NewRect("Jauge", parent);
        rect.gameObject.AddComponent<CanvasRenderer>();
        NeonProgress bar = rect.gameObject.AddComponent<NeonProgress>();
        bar.raycastTarget = false;
        bar.Neon = neon ?? NeonStyle.Pink;
        bar.Jump(value);
        return bar.Height(height);
    }

    // ---------- Écriture des nombres ----------

    static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>12300 → « 12 300 » (espace insécable, présent dans toutes les polices du jeu).</summary>
    public static string Number(long value)
    {
        return value.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '\u00A0');
    }

    /// <summary>1.5 → « 1,5 ».</summary>
    public static string Number(float value, int decimals)
    {
        return value.ToString("F" + decimals, CultureInfo.InvariantCulture).Replace('.', ',');
    }

    /// <summary>125 s → « 2:05 ».</summary>
    public static string Duration(float seconds)
    {
        int total = Mathf.Max(0, Mathf.RoundToInt(seconds));
        return total / 60 + ":" + (total % 60).ToString("00");
    }

    /// <summary>Texte écrit par le joueur (nom de map, de fichier) : ses « &lt; » ne sont pas pris pour des balises.</summary>
    public static string Plain(string text)
    {
        return string.IsNullOrEmpty(text) ? "" : text.Replace("<", "<\u200B");
    }
}
