using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>La page « Touches » des options : une ligne par action, un clic, une touche.</summary>
public static class KeysPage
{
    static readonly (GameAction action, string label)[] Actions =
    {
        (GameAction.Shoot, "Tirer"),
        (GameAction.Dash, "Dash"),
        (GameAction.Finisher, "Finisher"),
        (GameAction.Hold, "Flammes et tronçonneuse"),
        (GameAction.Knife, "Couteau"),
        (GameAction.WallDash, "Wall dash et wall boost"),
        (GameAction.Jump, "Sauter"),
        (GameAction.Forward, "Avancer"),
        (GameAction.Back, "Reculer"),
        (GameAction.Left, "Aller à gauche"),
        (GameAction.Right, "Aller à droite")
    };

    public static void Build(RectTransform page)
    {
        page.Clear();
        NeonUI.Paragraph(page, "Clique sur une touche pour la changer. Si elle sert déjà, les deux actions l'échangent. Les flèches marchent toujours pour se déplacer.", 23f);
        NeonUI.Space(page, 4f);

        RectTransform columns = NeonUI.Row(page, 60f, TextAnchor.UpperLeft);
        RectTransform left = NeonUI.Column(columns, 12f).FillWidth();
        RectTransform right = NeonUI.Column(columns, 12f).FillWidth();

        List<(NeonButton button, GameAction action)> buttons = new List<(NeonButton, GameAction)>();
        for (int i = 0; i < Actions.Length; i++)
        {
            (GameAction action, string label) = Actions[i];
            RectTransform row = NeonUI.Row(i < 6 ? left : right, 16f);
            NeonUI.Label(row, label, 25f).FillWidth();
            NeonButton button = null;
            button = NeonUI.Button(row, GameInput.NameOf(action), () => KeyCapture.Open(action, label, () => ShowNames(buttons))).Width(230f).Height(58f);
            buttons.Add((button, action));
        }

        NeonUI.Space(page, 6f);
        NeonUI.Button(NeonUI.Row(page), "Reprendre les touches d'origine", () =>
        {
            GameInput.ResetKeys();
            GameSettings.Apply(false);
            ShowNames(buttons);
        }, ButtonStyle.Quiet, UiIcon.Undo);
    }

    static void ShowNames(List<(NeonButton button, GameAction action)> buttons)
    {
        foreach ((NeonButton button, GameAction action) in buttons)
        {
            if (button != null)
                button.Text = GameInput.NameOf(action);
        }
    }
}

/// <summary>La petite fenêtre « Appuie sur une touche ». Échap annule.</summary>
public class KeyCapture : MonoBehaviour
{
    // Les flèches déplacent toujours le joueur ; les autres sont prises par Windows ou par le jeu.
    static readonly HashSet<string> Refused = new HashSet<string>
    {
        "UpArrow", "DownArrow", "LeftArrow", "RightArrow", "LeftMeta", "RightMeta", "LeftWindows", "RightWindows",
        "ContextMenu", "PrintScreen", "NumLock", "CapsLock", "None"
    };

    GameAction action;
    Action onDone;
    Modal modal;
    TMPro.TextMeshProUGUI message;
    int openedFrame;
    bool done;

    public static void Open(GameAction action, string label, Action onDone)
    {
        Modal modal = Modal.Custom(label, 620f);
        KeyCapture capture = modal.gameObject.AddComponent<KeyCapture>();
        capture.modal = modal;
        capture.action = action;
        capture.onDone = onDone;
        capture.openedFrame = Time.frameCount;
        NeonUI.Title(modal.Content, "Appuie sur une touche", 40f, NeonStyle.Cyan).Height(60f);
        capture.message = NeonUI.Paragraph(modal.Content, "Clavier ou bouton de la souris. Échap pour annuler.", 24f);
        // Sinon Espace ou Entrée cliquerait aussi sur le bouton d'en dessous.
        NeonUI.KeyboardNavigation = false;
    }

    void Update()
    {
        // Pas l'appui qui vient d'ouvrir la fenêtre.
        if (done || Time.frameCount <= openedFrame + 1)
            return;

        string control = GameInput.PressedControl();
        if (control == null)
            return;

        if (Refused.Contains(control))
        {
            message.text = "Cette touche est réservée. Choisis-en une autre.";
            Sfx.Play(SoundId.UiError);
            return;
        }

        done = true;
        Assign(action, control);
        Sfx.Play(SoundId.UiClick);
        modal.Close();
        onDone?.Invoke();
    }

    void OnDestroy()
    {
        NeonUI.KeyboardNavigation = true;
    }

    // Une touche ne sert qu'à une action : celle qui l'avait reçoit l'ancienne.
    static void Assign(GameAction action, string control)
    {
        string old = GameInput.ControlOf(action);
        if (old == control)
            return;

        foreach (GameAction other in Enum.GetValues(typeof(GameAction)))
        {
            if (other != action && GameInput.ControlOf(other) == control)
            {
                GameInput.Rebind(other, old);
                Toast.Info("Touches échangées.");
            }
        }

        GameInput.Rebind(action, control);
        GameSettings.Apply(false);
    }
}
