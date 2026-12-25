using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Base des onglets de réglages du créateur. Chaque réglage est « lié » à la map : il la modifie avec
/// CreatorSession.Change, et se remet à jour tout seul quand elle change (annuler, poignée 3D, autre réglage).
/// </summary>
public abstract class CreatorPage : MonoBehaviour
{
    readonly List<Action> followers = new List<Action>();

    // Les parties repliées que le joueur a ouvertes : elles le restent au retour d'un test.
    static readonly HashSet<string> openParts = new HashSet<string>();

    protected static MapData Map => CreatorSession.Map;

    protected NeonScroll Scroll { get; private set; }

    /// <summary>La colonne à remplir.</summary>
    protected RectTransform Content => Scroll.Content;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        openParts.Clear();
    }

    public static T Create<T>(RectTransform parent) where T : CreatorPage
    {
        T page = parent.gameObject.AddComponent<T>();
        page.Scroll = NeonUI.ScrollList(parent, 8f).Stretch();
        page.Content.StackedRows();
        page.Build();
        return page;
    }

    protected abstract void Build();

    /// <summary>Remet tout l'affichage d'accord avec la map.</summary>
    public virtual void Refresh()
    {
        foreach (Action follower in followers)
            follower();
    }

    /// <summary>Appelé maintenant, puis à chaque changement de la map.</summary>
    protected void Follow(Action update)
    {
        followers.Add(update);
        update();
    }

    protected void ForgetFollowers()
    {
        followers.Clear();
    }

    // ---------- Réglages liés à la map ----------

    /// <summary>Un curseur : tout un glissement ne fait qu'une étape d'historique.</summary>
    /// <param name="change">Nom de l'action dans « Annuler ».</param>
    /// <param name="key">Ce qui distingue deux curseurs dont l'action porte le même nom (deux objets, par exemple).</param>
    protected NeonSlider Slider(Component parent, string label, string change, float min, float max, float step, string unit,
        Func<float> get, Action<float> set, string key = "")
    {
        NeonSlider slider = NeonUI.Slider(parent, label, min, max, get(),
            v => CreatorSession.Change(change, () => set(v), "curseur " + change + key), unit, step, _ => CreatorSession.EndChange());
        Follow(() => slider.SetValue(get(), false));
        return slider;
    }

    protected NeonToggle Toggle(Component parent, string label, string change, Func<bool> get, Action<bool> set)
    {
        NeonToggle toggle = NeonUI.Toggle(parent, label, get(), v => CreatorSession.Change(change, () => set(v)));
        Follow(() => toggle.SetValue(get(), false));
        return toggle;
    }

    protected NeonColorField ColorPick(Component parent, string label, string change, Func<Color> get, Action<Color> set, string key = "")
    {
        NeonColorField field = NeonUI.ColorField(parent, label, get(),
            c => CreatorSession.Change(change, () => set(c), "couleur " + change + key), _ => CreatorSession.EndChange());
        Follow(() => field.SetValue(get(), false));
        return field;
    }

    // ---------- Mise en page ----------

    protected static void Section(Component parent, string text)
    {
        NeonUI.Heading(parent, text, NeonStyle.Cyan).Height(38f);
    }

    protected static TextMeshProUGUI Note(Component parent, string text, Color? color = null)
    {
        return NeonUI.Paragraph(parent, text, 20f, color ?? NeonStyle.TextDim);
    }

    /// <summary>Une partie repliée : les réglages fins restent rangés tant qu'on ne les demande pas.</summary>
    protected void Foldout(Component parent, string title, string key, Action<RectTransform> fill)
    {
        NeonButton header = null;
        RectTransform body = null;

        header = NeonUI.Button(parent, title, () =>
        {
            bool open = !body.gameObject.activeSelf;
            if (open) openParts.Add(key);
            else openParts.Remove(key);

            body.Show(open);
            header.IconKind = open ? UiIcon.Down : UiIcon.Right;
            if (open)
                Scroll.RevealSoon(header.Rect().rect.height + body.rect.height < Scroll.viewport.rect.height ? body : header.Rect());
        }, ButtonStyle.Quiet, UiIcon.Right).AlignLeft().TextSize(23f).Height(46f);

        // Rempli allumé puis replié : un texte éteint ne sait pas mesurer sa largeur.
        body = NeonUI.Column(parent, 8f);
        fill(body);
        body.Show(openParts.Contains(key));
        header.IconKind = openParts.Contains(key) ? UiIcon.Down : UiIcon.Right;
    }

    /// <summary>Une vignette cliquable : une image et un nom dessous.</summary>
    protected static NeonButton Chip(Component parent, string text, Action onClick)
    {
        NeonButton chip = NeonUI.Button(parent, "", onClick);
        TextMeshProUGUI label = NeonUI.Label(chip.Body, text, 20f).DockBottom(28f, 4f, 3f, 4f);
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 17f;
        label.fontSizeMax = 20f;
        return chip;
    }
}
