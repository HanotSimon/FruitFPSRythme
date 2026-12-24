using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>Toutes les commandes du joueur pendant une partie.</summary>
public enum GameAction
{
    Forward,
    Back,
    Left,
    Right,
    Jump,
    Shoot,
    Dash,
    Finisher,
    Hold,
    Knife,
    WallDash
}

/// <summary>
/// Lecture des touches, avec les réglages du joueur (Options). Une touche est repérée par sa position
/// sur le clavier : « W » est donc la touche Z d'un clavier AZERTY, sans rien configurer.
/// </summary>
public static class GameInput
{
    static readonly Dictionary<GameAction, string> Defaults = new Dictionary<GameAction, string>
    {
        { GameAction.Forward, "W" },
        { GameAction.Back, "S" },
        { GameAction.Left, "A" },
        { GameAction.Right, "D" },
        { GameAction.Jump, "Space" },
        { GameAction.Shoot, "MouseLeft" },
        { GameAction.Dash, "LeftShift" },
        { GameAction.Finisher, "E" },
        { GameAction.Hold, "R" },
        { GameAction.Knife, "MouseRight" },
        { GameAction.WallDash, "F" }
    };

    // Noms gardés en mémoire : ces fonctions sont appelées à chaque image.
    static readonly string[] Names = Enum.GetNames(typeof(GameAction));
    static readonly Dictionary<string, Key> ParsedKeys = new Dictionary<string, Key>();

    /// <summary>Vrai pendant une pause ou un écran de fin : le joueur ne contrôle plus rien.</summary>
    public static bool Blocked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Blocked = false;
    }

    // ---------- Lecture ----------

    public static bool Down(GameAction action)
    {
        if (Blocked) return false;
        ButtonControl button = Find(ControlOf(action));
        return (button != null && button.wasPressedThisFrame) || ArrowDown(action);
    }

    public static bool Held(GameAction action)
    {
        if (Blocked) return false;
        ButtonControl button = Find(ControlOf(action));
        return (button != null && button.isPressed) || ArrowHeld(action);
    }

    // Les flèches marchent toujours pour se déplacer, en plus des touches choisies.
    static KeyControl Arrow(GameAction action)
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return null;

        switch (action)
        {
            case GameAction.Forward: return kb.upArrowKey;
            case GameAction.Back: return kb.downArrowKey;
            case GameAction.Left: return kb.leftArrowKey;
            case GameAction.Right: return kb.rightArrowKey;
            default: return null;
        }
    }

    static bool ArrowHeld(GameAction action)
    {
        KeyControl key = Arrow(action);
        return key != null && key.isPressed;
    }

    static bool ArrowDown(GameAction action)
    {
        KeyControl key = Arrow(action);
        return key != null && key.wasPressedThisFrame;
    }

    // ---------- Réglage des touches ----------

    public static string ControlOf(GameAction action)
    {
        return GameSettings.Current.keys.TryGetValue(Names[(int)action], out string control) ? control : Defaults[action];
    }

    public static void Rebind(GameAction action, string control)
    {
        GameSettings.Current.keys[Names[(int)action]] = control;
    }

    public static void ResetKeys()
    {
        GameSettings.Current.keys.Clear();
    }

    /// <summary>Touche ou bouton pressé à cette image, ou null. Sert à l'écran de réglage des touches.</summary>
    public static string PressedControl()
    {
        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame) return "MouseLeft";
            if (mouse.rightButton.wasPressedThisFrame) return "MouseRight";
            if (mouse.middleButton.wasPressedThisFrame) return "MouseMiddle";
            if (mouse.backButton.wasPressedThisFrame) return "MouseBack";
            if (mouse.forwardButton.wasPressedThisFrame) return "MouseForward";
        }

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            foreach (KeyControl key in kb.allKeys)
            {
                if (key != null && key.wasPressedThisFrame && key.keyCode != Key.Escape)
                    return key.keyCode.ToString();
            }
        }

        return null;
    }

    /// <summary>Nom affiché à l'écran, selon le clavier du joueur (« Clic gauche », « Maj », « E »...).</summary>
    public static string NameOf(GameAction action)
    {
        string control = ControlOf(action);

        switch (control)
        {
            case "MouseLeft": return "Clic gauche";
            case "MouseRight": return "Clic droit";
            case "MouseMiddle": return "Clic molette";
            case "MouseBack": return "Souris 4";
            case "MouseForward": return "Souris 5";
            case "Space": return "Espace";
            case "LeftShift": return "Maj";
            case "RightShift": return "Maj droite";
            case "LeftCtrl": return "Ctrl";
            case "RightCtrl": return "Ctrl droite";
            case "LeftAlt": return "Alt";
            case "Tab": return "Tab";
            case "Enter": return "Entrée";
        }

        KeyControl key = Find(control) as KeyControl;
        return key != null && !string.IsNullOrEmpty(key.displayName) ? key.displayName.ToUpperInvariant() : control;
    }

    static ButtonControl Find(string control)
    {
        Mouse mouse = Mouse.current;
        switch (control)
        {
            case "MouseLeft": return mouse?.leftButton;
            case "MouseRight": return mouse?.rightButton;
            case "MouseMiddle": return mouse?.middleButton;
            case "MouseBack": return mouse?.backButton;
            case "MouseForward": return mouse?.forwardButton;
        }

        Keyboard kb = Keyboard.current;
        if (kb == null || string.IsNullOrEmpty(control))
            return null;

        if (!ParsedKeys.TryGetValue(control, out Key key))
        {
            if (!Enum.TryParse(control, out key))
                key = Key.None;
            ParsedKeys[control] = key;
        }

        return key != Key.None ? kb[key] : null;
    }
}
