using System;
using UnityEngine;

/// <summary>
/// Onglets : une barre de boutons et une page par onglet. À créer avec NeonUI.Tabs (avec pages) ou NeonUI.TabBar
/// (barre seule).
/// </summary>
public class NeonTabs : MonoBehaviour
{
    public event Action<int> Changed;

    NeonButton[] buttons;
    RectTransform[] pages;

    bool started;

    public int Index { get; private set; } = -1;

    public static NeonTabs Create(Component parent, string[] names, UiIcon[] icons, bool withPages, float barHeight, Action<int> onChange)
    {
        int count = names != null ? names.Length : icons.Length;
        RectTransform root = NeonUI.NewRect("Onglets", parent);
        NeonTabs tabs = root.gameObject.AddComponent<NeonTabs>();

        RectTransform bar = NeonUI.Row(root, 6f);
        if (withPages)
            bar.DockTop(barHeight);
        else
            root.Height(barHeight);

        tabs.buttons = new NeonButton[count];
        tabs.pages = withPages ? new RectTransform[count] : null;
        for (int i = 0; i < count; i++)
        {
            int index = i;
            string text = names != null ? names[i] : "";
            UiIcon icon = icons != null && i < icons.Length ? icons[i] : UiIcon.None;
            tabs.buttons[i] = NeonUI.Button(bar, text, () => tabs.Select(index), ButtonStyle.Normal, icon)
                .Accent(NeonStyle.Pink).TextSize(Mathf.Clamp(barHeight * 0.44f, 20f, 30f)).Height(barHeight).FillWidth();

            if (withPages)
            {
                tabs.pages[i] = NeonUI.NewRect("Page " + (i + 1), root).Stretch(0f, barHeight + 12f, 0f, 0f);
            }
        }

        tabs.Select(0, false);
        if (onChange != null)
            tabs.Changed += onChange;
        return tabs;
    }

    // Les pages restent allumées le temps d'être remplies : un texte éteint ne sait pas encore mesurer sa largeur.
    void Start()
    {
        started = true;
        ShowPage();
    }

    void ShowPage()
    {
        if (pages == null || !started)
            return;

        for (int i = 0; i < pages.Length; i++)
            pages[i].Show(i == Index);
    }

    /// <summary>Le contenu d'un onglet, à remplir.</summary>
    public RectTransform Page(int index)
    {
        return pages[index];
    }

    /// <summary>Le bouton d'un onglet (pour une info-bulle, le cacher...).</summary>
    public NeonButton Tab(int index)
    {
        return buttons[index];
    }

    public void Select(int index)
    {
        Select(index, true);
    }

    /// <param name="notify">Faux pour seulement mettre l'affichage à jour.</param>
    public void Select(int index, bool notify)
    {
        if (index == Index || index < 0 || index >= buttons.Length)
            return;

        Index = index;
        for (int i = 0; i < buttons.Length; i++)
            buttons[i].Lit = i == index;
        ShowPage();

        if (notify)
        {
            if (pages != null)
                UiReveal.Cascade(pages[index], 0f, 0.012f);
            Changed?.Invoke(index);
        }
    }
}
