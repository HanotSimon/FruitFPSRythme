using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Base d'un écran entier (menu, options, pause, fin...). Écrire <see cref="Build"/>, puis l'ouvrir avec
/// <c>UiScreen.Open&lt;MonEcran&gt;()</c>. Les écrans s'empilent : fermer l'un ramène au précédent.
/// </summary>
public abstract class UiScreen : MonoBehaviour
{
    static readonly List<UiScreen> Stack = new List<UiScreen>();

    /// <summary>L'écran vient d'être fermé.</summary>
    public event Action Closed;

    /// <summary>La racine de l'écran, grande comme le canvas.</summary>
    public RectTransform Root { get; private set; }

    public bool IsClosing { get; private set; }

    Canvas canvas;
    CanvasGroup group;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Stack.Clear();
    }

    // ---------- À écrire dans l'écran ----------

    /// <summary>Crée tout le contenu de l'écran.</summary>
    protected abstract void Build(RectTransform root);

    /// <summary>Échap referme l'écran (faux pour un écran d'accueil ou de fin).</summary>
    protected virtual bool ClosesOnEscape => true;

    /// <summary>L'écran d'en dessous disparaît tant que celui-ci est ouvert.</summary>
    protected virtual bool HidesPrevious => true;

    /// <summary>Les éléments arrivent en cascade à l'ouverture.</summary>
    protected virtual bool Cascade => true;

    /// <summary>L'écran s'affiche : à l'ouverture, puis chaque fois qu'on y revient.</summary>
    protected virtual void OnShown() { }

    /// <summary>L'écran se ferme ou passe derrière un autre.</summary>
    protected virtual void OnHidden() { }

    protected virtual void OnEscape()
    {
        if (!ClosesOnEscape)
            return;

        Sfx.Play(SoundId.UiBack);
        Close();
    }

    /// <summary>Entrée, quand rien n'est sélectionné au clavier.</summary>
    protected virtual void OnEnter() { }

    // ---------- Ouvrir et fermer ----------

    /// <summary>L'écran du dessus, ou null.</summary>
    public static UiScreen Top
    {
        get
        {
            Stack.RemoveAll(s => s == null);
            return Stack.Count > 0 ? Stack[Stack.Count - 1] : null;
        }
    }

    /// <summary>Ouvre un écran par-dessus les autres.</summary>
    /// <param name="setup">Reçoit l'écran avant sa construction, pour lui donner ses données.</param>
    public static T Open<T>(Action<T> setup = null) where T : UiScreen
    {
        UiScreen previous = Top;

        RectTransform root = NeonUI.CreateCanvas(typeof(T).Name, NeonUI.ScreenOrder + Stack.Count);
        T screen = root.gameObject.AddComponent<T>();
        screen.Root = root;
        screen.canvas = root.GetComponent<Canvas>();
        screen.group = root.gameObject.AddComponent<CanvasGroup>();
        setup?.Invoke(screen);

        Stack.Add(screen);
        UiRunner.PushKeys(screen, screen.OnEscape, screen.OnEnter);
        if (previous != null)
        {
            if (screen.HidesPrevious)
                previous.SetVisible(false);
            else
                previous.group.interactable = false;
            previous.OnHidden();
        }

        screen.Build(root);
        if (screen.Cascade)
            UiReveal.Cascade(root);
        UiFade.Fade(screen.group, 0f, 1f, 0.12f);
        Sfx.Play(SoundId.UiOpen);
        screen.OnShown();
        return screen;
    }

    /// <summary>Ferme l'écran et revient au précédent.</summary>
    public void Close()
    {
        if (IsClosing)
            return;

        IsClosing = true;
        bool wasTop = Top == this;
        Stack.Remove(this);
        UiRunner.PopKeys(this);
        group.interactable = false;
        group.blocksRaycasts = false;
        UiFade.Fade(group, group.alpha, 0f, 0.1f, () => Destroy(gameObject));
        OnHidden();

        UiScreen previous = Top;
        if (wasTop && previous != null)
        {
            previous.SetVisible(true);
            previous.OnShown();
        }

        Closed?.Invoke();
    }

    /// <summary>Ferme tous les écrans d'un coup.</summary>
    public static void CloseAll()
    {
        while (Top != null)
        {
            UiScreen screen = Top;
            Stack.Remove(screen);
            UiRunner.PopKeys(screen);
            screen.IsClosing = true;
            screen.OnHidden();
            screen.Closed?.Invoke();
            Destroy(screen.gameObject);
        }
    }

    void SetVisible(bool visible)
    {
        group.interactable = visible;
        group.blocksRaycasts = visible;
        if (visible)
        {
            canvas.enabled = true;
            UiFade.Fade(group, group.alpha, 1f, 0.12f);
        }
        else
        {
            UiFade.Fade(group, group.alpha, 0f, 0.08f, () => canvas.enabled = false);
        }
    }

    protected virtual void OnDestroy()
    {
        Stack.Remove(this);
        UiRunner.PopKeys(this);
    }
}
