using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Le cœur discret de l'interface : touche Échap et Entrée (toujours pour la fenêtre du dessus), saisie en cours,
/// clavier ou souris. Créé tout seul, il survit aux changements de scène.
/// </summary>
[DefaultExecutionOrder(-500)]   // avant l'EventSystem : l'appui sur Échap est lu avant que le champ de texte ne se ferme
public class UiRunner : MonoBehaviour
{
    class KeyOwner
    {
        public UnityEngine.Object owner;
        public Action escape;
        public Action enter;
    }

    static UiRunner instance;
    static readonly List<KeyOwner> Owners = new List<KeyOwner>();
    static bool typingBefore;
    static int escapeFrame = -1;
    static bool navigation = true;
    static bool selectFirst;

    /// <summary>Le joueur se sert du clavier : on montre l'élément sélectionné.</summary>
    public static bool KeyboardMode { get; private set; }

    /// <summary>Un curseur ou une poignée de l'interface est en train d'être glissé.</summary>
    public static bool Dragging;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        Owners.Clear();
        typingBefore = false;
        escapeFrame = -1;
        navigation = true;
        selectFirst = false;
        KeyboardMode = false;
        Dragging = false;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }

    public static UiRunner Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("Interface (touches)");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<UiRunner>();
                SceneManager.sceneUnloaded -= OnSceneUnloaded;
                SceneManager.sceneUnloaded += OnSceneUnloaded;
            }

            return instance;
        }
    }

    static void OnSceneUnloaded(Scene scene)
    {
        navigation = true;
        Dragging = false;
    }

    // ---------- Échap et Entrée ----------

    /// <summary>Tant que ce propriétaire existe et reste au-dessus, c'est lui qui reçoit Échap (et Entrée).</summary>
    public static void PushKeys(UnityEngine.Object owner, Action escape, Action enter = null)
    {
        _ = Instance;
        Owners.Add(new KeyOwner { owner = owner, escape = escape, enter = enter });
    }

    public static void PopKeys(UnityEngine.Object owner)
    {
        Owners.RemoveAll(o => o.owner == null || o.owner == owner);
    }

    /// <summary>Échap a déjà servi à fermer quelque chose pendant cette image.</summary>
    public static bool EscapeUsed => escapeFrame == Time.frameCount;

    /// <summary>Un écran, une fenêtre ou une liste déroulante est ouvert.</summary>
    public static bool AnythingOpen
    {
        get
        {
            foreach (KeyOwner o in Owners)
            {
                if (o.owner != null)
                    return true;
            }
            return false;
        }
    }

    static KeyOwner TopOwner()
    {
        while (Owners.Count > 0)
        {
            KeyOwner top = Owners[Owners.Count - 1];
            if (top.owner != null)
                return top;
            Owners.RemoveAt(Owners.Count - 1);      // détruit avec sa scène
        }

        return null;
    }

    // ---------- Saisie ----------

    /// <summary>Un champ de texte est en cours de saisie (encore vrai à l'image où la saisie se termine).</summary>
    public static bool IsTyping => typingBefore || FieldFocused();

    static bool FieldFocused()
    {
        EventSystem system = EventSystem.current;
        if (system == null || system.currentSelectedGameObject == null)
            return false;
        return system.currentSelectedGameObject.TryGetComponent(out TMP_InputField field) && field.isFocused;
    }

    /// <summary>Flèches et Entrée pour parcourir l'interface. À couper là où les flèches servent à autre chose.</summary>
    public static bool Navigation
    {
        get => navigation;
        set
        {
            navigation = value;
            if (EventSystem.current != null)
                EventSystem.current.sendNavigationEvents = value;
        }
    }

    void Update()
    {
        bool typing = IsTyping;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && !SceneChanger.Busy)
        {
            if (keyboard.escapeKey.wasPressedThisFrame && !typing)
            {
                KeyOwner top = TopOwner();
                if (top != null && top.escape != null)
                {
                    escapeFrame = Time.frameCount;
                    top.escape();
                }
            }
            else if ((keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) && !typing)
            {
                // Si un bouton est sélectionné au clavier, c'est lui qui reçoit Entrée.
                KeyOwner top = TopOwner();
                if (top != null && top.enter != null && Selected() == null)
                    top.enter();
            }

            WatchKeyboard(keyboard, typing);
        }

        Mouse mouse = Mouse.current;
        if (mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 4f || mouse.leftButton.wasPressedThisFrame))
            LeaveKeyboard();
    }

    // Le contour de sélection disparaît : la sélection aussi, sinon Entrée agirait sur un bouton que rien ne montre.
    static void LeaveKeyboard()
    {
        if (!KeyboardMode)
            return;

        KeyboardMode = false;
        if (EventSystem.current != null && !FieldFocused())
            EventSystem.current.SetSelectedGameObject(null);
    }

    void LateUpdate()
    {
        // Après l'EventSystem : sinon la flèche qui sélectionne le premier élément passerait aussitôt au deuxième.
        if (selectFirst)
        {
            selectFirst = false;
            SelectFirst();
        }

        typingBefore = FieldFocused();
    }

    static GameObject Selected()
    {
        return navigation && EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
    }

    static void WatchKeyboard(Keyboard keyboard, bool typing)
    {
        if (!navigation || EventSystem.current == null)
            return;

        bool tab = keyboard.tabKey.wasPressedThisFrame;
        bool arrow = !typing && (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame ||
                                 keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame);
        if (!tab && !arrow)
            return;

        KeyboardMode = true;
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected == null || !selected.activeInHierarchy)
        {
            selectFirst = true;
        }
        else if (tab && selected.TryGetComponent(out Selectable current))
        {
            Selectable next = keyboard.shiftKey.isPressed
                ? current.FindSelectableOnUp() ?? current.FindSelectableOnLeft()
                : current.FindSelectableOnDown() ?? current.FindSelectableOnRight();
            if (next != null)
                next.Select();
        }
    }

    // Le premier élément utilisable de la fenêtre du dessus.
    static void SelectFirst()
    {
        KeyOwner top = TopOwner();
        if (!(top?.owner is Component root))
            return;

        foreach (Selectable selectable in root.GetComponentsInChildren<Selectable>())
        {
            if (selectable.IsInteractable() && selectable.navigation.mode != UnityEngine.UI.Navigation.Mode.None)
            {
                selectable.Select();
                return;
            }
        }
    }
}
