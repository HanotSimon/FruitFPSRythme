using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fenêtres posées par-dessus tout : message, confirmation, saisie, choix, ou contenu libre.
/// Échap annule, Entrée valide.
/// <code>Modal.Confirm("Supprimer la map ?", "Elle part à la corbeille.", "SUPPRIMER", Delete, danger: true);</code>
/// </summary>
public class Modal : MonoBehaviour
{
    static readonly List<Modal> OpenModals = new List<Modal>();

    /// <summary>La colonne où ajouter du contenu (fenêtre créée avec <see cref="Custom"/>).</summary>
    public RectTransform Content { get; private set; }

    /// <summary>La ligne de boutons, en bas.</summary>
    public RectTransform Buttons { get; private set; }

    CanvasGroup group;
    NeonFrame frame;
    Action cancel;
    NeonButton main;
    bool closing;
    float age;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        OpenModals.Clear();
    }

    public static bool IsOpen
    {
        get
        {
            OpenModals.RemoveAll(m => m == null);
            return OpenModals.Count > 0;
        }
    }

    public static void CloseAll()
    {
        OpenModals.RemoveAll(m => m == null);
        for (int i = OpenModals.Count - 1; i >= 0; i--)
            OpenModals[i].Close();
    }

    // ---------- Les fenêtres toutes faites ----------

    /// <summary>Un message et un bouton.</summary>
    public static Modal Message(string title, string text, Action onClose = null, string button = "OK")
    {
        Modal modal = Create(title, text, 620f, NeonStyle.Cyan);
        modal.cancel = onClose;
        modal.AddButton(button, onClose, ButtonStyle.Primary);
        return modal;
    }

    /// <summary>Une question, deux réponses. danger : le bouton de validation est rouge.</summary>
    public static Modal Confirm(string title, string text, string yes, Action onYes,
        bool danger = false, string no = "Annuler", Action onNo = null)
    {
        Modal modal = Create(title, text, 660f, danger ? NeonStyle.Danger : NeonStyle.Cyan);
        modal.cancel = onNo;
        modal.AddButton(no, onNo, ButtonStyle.Quiet);
        modal.AddButton(yes, onYes, danger ? ButtonStyle.Danger : ButtonStyle.Primary);
        return modal;
    }

    /// <summary>Demande un texte.</summary>
    /// <param name="check">Renvoie un message d'erreur si le texte ne va pas, sinon null.</param>
    public static Modal Ask(string title, string text, string value, Action<string> onOk,
        string ok = "VALIDER", string placeholder = "", int maxLength = 40, Func<string, string> check = null, Action onCancel = null)
    {
        Modal modal = Create(title, text, 660f, NeonStyle.Cyan);
        modal.cancel = onCancel;

        NeonTextField field = NeonUI.TextField(modal.Content, "", value, null, placeholder, maxLength).Height(60f);
        TextMeshProUGUI error = NeonUI.Paragraph(modal.Content, "", 22f, NeonStyle.Danger);
        error.Show(false);
        field.Changed += _ => error.Show(false);

        modal.AddButton("Annuler", onCancel, ButtonStyle.Quiet);
        NeonButton validate = NeonUI.Button(modal.Buttons, ok, () =>
        {
            string answer = field.Value.Trim();
            string problem = check?.Invoke(answer);
            if (!string.IsNullOrEmpty(problem))
            {
                error.text = problem;
                error.Show(true);
                Sfx.Play(SoundId.UiError);
                return;
            }

            modal.Close();
            onOk?.Invoke(answer);
        }, ButtonStyle.Primary);
        modal.main = validate;
        field.Input.onSubmit.AddListener(_ => validate.Click());
        field.Focus();
        return modal;
    }

    /// <summary>Plusieurs réponses au choix, de haut en bas. Échap ferme sans rien faire.</summary>
    public static Modal Choose(string title, string text, params (string label, Action action, ButtonStyle style)[] choices)
    {
        Modal modal = Create(title, text, 620f, NeonStyle.Cyan);
        foreach ((string label, Action action, ButtonStyle style) in choices)
        {
            Action chosen = action;
            NeonUI.Button(modal.Content, label, () =>
            {
                modal.Close();
                chosen?.Invoke();
            }, style).Height(60f);
        }

        modal.Buttons.Show(false);
        return modal;
    }

    /// <summary>
    /// Fenêtre à remplir soi-même : <see cref="Content"/> et <see cref="Buttons"/>.
    /// height à 0 : la hauteur suit le contenu.
    /// </summary>
    public static Modal Custom(string title, float width, float height = 0f, Action onClosed = null)
    {
        Modal modal = Create(title, null, width, NeonStyle.Cyan);
        modal.cancel = onClosed;
        if (height > 0f)
        {
            modal.frame.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            modal.frame.rectTransform.sizeDelta = new Vector2(width, height);
            modal.Content.FillHeight();
        }

        return modal;
    }

    /// <summary>Ajoute un bouton en bas. Il ferme la fenêtre, puis agit (action à null : ferme seulement).</summary>
    public NeonButton AddButton(string label, Action action, ButtonStyle style = ButtonStyle.Normal, bool closes = true)
    {
        Buttons.Show(true);
        NeonButton button = NeonUI.Button(Buttons, label, () =>
        {
            if (closes)
                Close();
            action?.Invoke();
        }, style);
        if (style == ButtonStyle.Quiet)
            button.ClickSound = SoundId.UiBack;
        else
            main = button;      // Entrée = le dernier bouton qui n'est pas discret
        return button;
    }

    /// <summary>Ferme la fenêtre, sans rien déclencher d'autre.</summary>
    public void Close()
    {
        if (closing)
            return;

        closing = true;
        OpenModals.Remove(this);
        UiRunner.PopKeys(this);
        group.interactable = false;
        group.blocksRaycasts = false;
        UiFade.Fade(group, group.alpha, 0f, 0.1f, () => Destroy(gameObject));
    }

    // ---------- Fabrication ----------

    static Modal Create(string title, string text, float width, Color neon)
    {
        UiPopup.CloseCurrent();
        OpenModals.RemoveAll(m => m == null);

        RectTransform root = NeonUI.CreateCanvas("Fenêtre " + title, NeonUI.ModalOrder + OpenModals.Count);
        Modal modal = root.gameObject.AddComponent<Modal>();
        modal.group = root.gameObject.AddComponent<CanvasGroup>();
        NeonUI.Veil(root, 0.72f);

        modal.frame = NeonUI.Card(root, 18f, 36f, neon);
        modal.frame.Place(TextAnchor.MiddleCenter, 0f, 0f, width, 0f).FitHeight();
        modal.frame.Slashes = 4;

        if (!string.IsNullOrEmpty(title))
            NeonUI.Title(modal.frame, title, 42f, neon).textWrappingMode = TextWrappingModes.Normal;
        if (!string.IsNullOrEmpty(text))
            NeonUI.Paragraph(modal.frame, text, 25f);

        modal.Content = NeonUI.Column(modal.frame, 12f);
        modal.Buttons = NeonUI.Row(modal.frame, 14f, TextAnchor.MiddleRight);
        modal.Buttons.Show(false);

        OpenModals.Add(modal);
        UiRunner.PushKeys(modal, modal.Cancel, modal.Validate);
        UiFade.Fade(modal.group, 0f, 1f, 0.12f);
        Sfx.Play(SoundId.UiOpen);
        return modal;
    }

    void Cancel()
    {
        Sfx.Play(SoundId.UiBack);
        Close();
        cancel?.Invoke();
    }

    void Validate()
    {
        if (main != null)
            main.Click();
    }

    // La fenêtre arrive en grossissant légèrement.
    void Update()
    {
        if (age >= 1f)
            return;

        age = Mathf.Min(1f, age + Mathf.Min(Time.unscaledDeltaTime, 0.05f) / 0.16f);
        float left = 1f - age;
        float scale = 1f - 0.07f * left * left * left;
        frame.rectTransform.localScale = new Vector3(scale, scale, 1f);
    }

    void OnDestroy()
    {
        OpenModals.Remove(this);
        UiRunner.PopKeys(this);
    }
}
