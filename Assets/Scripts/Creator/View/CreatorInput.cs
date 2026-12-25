using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Souris et clavier du créateur. Les déplacements suivent la place des touches (ZQSD ou WASD),
/// les raccourcis suivent la lettre écrite dessus : Ctrl+Z est toujours sur le Z.
/// </summary>
public static class CreatorInput
{
    const float RepeatDelay = 0.35f;
    const float RepeatRate = 0.07f;

    static float nextRepeat;

    static Mouse Mouse => Mouse.current;
    static Keyboard Keys => Keyboard.current;

    public static bool Ready => Mouse.current != null && Keyboard.current != null;

    // ---------- Souris ----------

    public static Vector2 Pointer => Mouse.position.ReadValue();
    public static Vector2 Delta => Mouse.delta.ReadValue();
    public static ButtonControl Left => Mouse.leftButton;
    public static ButtonControl Right => Mouse.rightButton;
    public static ButtonControl Middle => Mouse.middleButton;

    /// <summary>Crans de molette (positif = vers l'avant).</summary>
    public static float Wheel
    {
        get
        {
            // Selon la souris, un cran vaut 1 ou 120.
            float value = Mouse.scroll.ReadValue().y;
            return Mathf.Abs(value) >= 20f ? value / 120f : value;
        }
    }

    // ---------- Clavier ----------

    public static bool Shift => Keys.shiftKey.isPressed;
    public static bool Ctrl => Keys.ctrlKey.isPressed;
    public static bool Alt => Keys.leftAltKey.isPressed;

    /// <summary>La lettre écrite sur la touche vient d'être appuyée, quel que soit le clavier.</summary>
    public static bool Letter(string letter)
    {
        KeyControl key = Keys.FindKeyOnCurrentKeyboardLayout(letter);
        return key != null && key.wasPressedThisFrame;
    }

    public static bool Down(Key key)
    {
        return Keys[key].wasPressedThisFrame;
    }

    public static bool Held(Key key)
    {
        return Keys[key].isPressed;
    }

    /// <summary>Touche qui se répète tant qu'on la garde appuyée.</summary>
    public static bool Repeat(Key key)
    {
        KeyControl control = Keys[key];
        if (control.wasPressedThisFrame)
        {
            nextRepeat = Time.unscaledTime + RepeatDelay;
            return true;
        }

        if (!control.isPressed || Time.unscaledTime < nextRepeat)
            return false;
        nextRepeat = Time.unscaledTime + RepeatRate;
        return true;
    }

    /// <summary>« ZQSD » sur un clavier français, « WASD » sur un clavier américain.</summary>
    public static string MoveKeys =>
        Keys == null ? "ZQSD" : (Keys.wKey.displayName + Keys.aKey.displayName + Keys.sKey.displayName + Keys.dKey.displayName).ToUpperInvariant();
}
