using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

/// <summary>
/// À gauche : tous les objets du catalogue, rangés par catégorie. Un clic, et on le pose dans la map.
/// Un objet ajouté au catalogue apparaît ici tout seul.
/// </summary>
public class PalettePanel : MonoBehaviour
{
    class Chip
    {
        public CatalogEntry entry;
        public NeonButton button;
    }

    // La catégorie ouverte est gardée au retour d'un test.
    static string category;

    readonly List<Chip> chips = new List<Chip>();
    readonly Dictionary<string, NeonButton> tabs = new Dictionary<string, NeonButton>();

    NeonScroll list;
    NeonTextField search;
    TextMeshProUGUI heading, nothing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        category = null;
    }

    public static PalettePanel Create(NeonFrame panel)
    {
        PalettePanel palette = panel.gameObject.AddComponent<PalettePanel>();
        palette.Build(panel);
        return palette;
    }

    void Build(NeonFrame panel)
    {
        ObjectCatalog catalog = GameAssets.Instance != null ? GameAssets.Instance.catalog : null;
        List<string> categories = catalog != null ? catalog.Categories() : new List<string>();
        if (category == null || !categories.Contains(category))
            category = categories.Count > 0 ? categories[0] : "";

        RectTransform top = NeonUI.Column(panel, 8f).DockTop(0f, 14f, 14f, 14f).FitHeight();
        search = NeonUI.TextField(top, "", "", null, "Rechercher", 30, _ => Filter());

        // Six icônes par ligne : une catégorie de plus passe simplement à la ligne.
        RectTransform bar = NeonUI.Grid(top, 34f, 40f, 4f);
        foreach (string name in categories)
        {
            string chosen = name;
            tabs[name] = NeonUI.IconButton(bar, IconOf(name), () => Open(chosen), name, ButtonStyle.Normal, 34f).TextSize(22f);
        }

        heading = NeonUI.Heading(top, "", NeonStyle.Cyan).Height(34f);

        int rows = Mathf.Max(1, Mathf.CeilToInt(categories.Count / 6f));
        list = NeonUI.ScrollList(panel, 8f).Stretch(6f, 14f + 52f + 8f + rows * 44f - 4f + 8f + 34f + 4f, 6f, 12f);
        nothing = NeonUI.Paragraph(list.Content, "", 21f, NeonStyle.TextDim);
        RectTransform grid = NeonUI.Grid(list.Content, 98f, 116f, 6f);

        if (catalog != null)
        {
            foreach (CatalogEntry entry in catalog.entries)
            {
                if (entry.prefab != null)
                    chips.Add(CreateChip(grid, entry));
            }
        }

        Filter();
        Refresh();
    }

    static Chip CreateChip(RectTransform grid, CatalogEntry entry)
    {
        NeonButton button = NeonUI.Button(grid, "", () => CreatorSession.Placing = CreatorSession.Placing == entry ? null : entry)
            .Accent(NeonStyle.Green)
            .Tip(entry.Label + (string.IsNullOrEmpty(entry.help) ? "" : "\n" + entry.help));
        NeonUI.Picture(button.Body, Thumbnails.Of(entry)).Place(TextAnchor.UpperCenter, 0f, 5f, 70f, 70f);

        // Deux lignes au besoin : « Barrière de concert » doit se lire en entier.
        TextMeshProUGUI label = NeonUI.Paragraph(button.Body, entry.Label, 20f).DockBottom(38f, 3f, 5f, 3f);
        label.alignment = TextAlignmentOptions.Center;
        // La taille du texte suit le mot le plus long : « Champignon » ne doit pas se couper en deux.
        float widest = 1f;
        foreach (string word in entry.Label.Split(' '))
            widest = Mathf.Max(widest, label.GetPreferredValues(word).x);
        label.enableAutoSizing = true;
        label.fontSizeMin = 14f;
        label.fontSizeMax = Mathf.Clamp(20f * 86f / widest, 14f, 20f);
        label.lineSpacing = -18f;
        return new Chip { entry = entry, button = button };
    }

    static UiIcon IconOf(string name)
    {
        string text = name.ToLowerInvariant();
        if (text.Contains("nature")) return UiIcon.Fruit;
        if (text.Contains("plateforme")) return UiIcon.Cube;
        if (text.Contains("départ")) return UiIcon.Target;
        if (text.Contains("mur")) return UiIcon.Grid;
        if (text.Contains("scène")) return UiIcon.Music;
        if (text.Contains("interactif")) return UiIcon.Bolt;
        return UiIcon.Star;
    }

    void Open(string name)
    {
        category = name;
        search.SetValue("", false);
        Filter();
        list.ScrollToTop();
    }

    void Filter()
    {
        string wanted = search.Value.Trim();
        bool searching = wanted.Length > 0;
        CompareInfo compare = CultureInfo.InvariantCulture.CompareInfo;
        int found = 0;

        foreach (Chip chip in chips)
        {
            // Sans tenir compte des accents ni des majuscules, dans toutes les catégories.
            bool visible = searching
                ? compare.IndexOf(chip.entry.Label + " " + chip.entry.category, wanted, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0
                : chip.entry.category == category;
            chip.button.Show(visible);
            found += visible ? 1 : 0;
        }

        foreach (KeyValuePair<string, NeonButton> tab in tabs)
            tab.Value.Lit = !searching && tab.Key == category;

        heading.text = searching ? "Résultats" : category;
        nothing.text = chips.Count == 0 ? "Le catalogue est vide." : "Rien ne s'appelle comme ça.";
        nothing.Show(found == 0);
    }

    /// <summary>Objet en cours de pose allumé, objets au maximum grisés.</summary>
    public void Refresh()
    {
        foreach (Chip chip in chips)
        {
            chip.button.Lit = chip.entry == CreatorSession.Placing;
            // Le départ du joueur reste cliquable : le poser à nouveau le déplace.
            chip.button.interactable = chip.entry.maxCount <= 0 || chip.entry.id == ObjectCatalog.PlayerStart
                || CreatorSession.CountOf(chip.entry.id) < chip.entry.maxCount;
        }
    }
}
