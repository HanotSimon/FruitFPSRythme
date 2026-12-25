using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>La barre du haut : la map, l'historique, les outils, et le gros bouton TESTER.</summary>
public class CreatorTopBar : MonoBehaviour
{
    static readonly float[] Steps = { 0.5f, 1f, 2f, 5f };
    static readonly string[] StepNames = { "0,5 m", "1 m", "2 m", "5 m" };

    NeonTextField nameField;
    Image stateIcon;
    TextMeshProUGUI state;
    NeonButton undo, redo, magnet, save;
    NeonDropdown step;
    readonly NeonButton[] tools = new NeonButton[3];

    public static CreatorTopBar Create(NeonFrame panel)
    {
        CreatorTopBar bar = panel.gameObject.AddComponent<CreatorTopBar>();
        bar.Build(panel);
        return bar;
    }

    void Build(NeonFrame panel)
    {
        RectTransform row = NeonUI.Row(panel, 8f).Stretch(16f, 0f, 14f, 0f);

        NeonUI.Button(row, "Menu", CreatorDialogs.Leave, ButtonStyle.Quiet, UiIcon.Left).TextSize(24f).Tip("Retour au menu").ClickSound = SoundId.UiBack;
        nameField = NeonUI.TextField(row, "", CreatorSession.Map.name, Rename, "Nom de la map", 40).Width(300f).Tip("Nom de la map : clique pour le changer");

        RectTransform saved = NeonUI.Row(row, 8f).Width(164f);
        stateIcon = NeonUI.Icon(saved, UiIcon.Check, 22f);
        state = NeonUI.Label(saved, "", 21f).FillWidth();

        Gap(row);
        undo = Tool(row, UiIcon.Undo, CreatorSession.Undo);
        redo = Tool(row, UiIcon.Redo, CreatorSession.Redo);
        undo.ClickSound = redo.ClickSound = SoundId.CreatorUndo;

        Gap(row);
        tools[0] = Tool(row, UiIcon.Move, () => CreatorSession.Tool = CreatorTool.Move).Tip("Déplacer (1)");
        tools[1] = Tool(row, UiIcon.Rotate, () => CreatorSession.Tool = CreatorTool.Rotate).Tip("Tourner (2)");
        tools[2] = Tool(row, UiIcon.Scale, () => CreatorSession.Tool = CreatorTool.Scale).Tip("Agrandir (3)");

        Gap(row);
        magnet = Tool(row, UiIcon.Magnet, () => CreatorSession.Snap = !CreatorSession.Snap).Accent(NeonStyle.Cyan);
        step = NeonUI.Dropdown(row, "", StepNames, StepIndex(), i =>
        {
            CreatorSession.SnapStep = Steps[i];
            CreatorSession.Snap = true;
        }).Width(116f).Tip("Pas de la grille aimantée");

        NeonUI.Space(row);
        NeonUI.Button(row, "SURPRENDS-MOI", CreatorDialogs.Surprise, ButtonStyle.Normal, UiIcon.Dice).Accent(NeonStyle.Gold).TextSize(23f)
            .Tip("Invente une nouvelle map au hasard, avec ta musique. Annulable.").ClickSound = SoundId.CreatorSurprise;
        save = NeonUI.Button(row, "ENREGISTRER", () => CreatorDialogs.Save(), ButtonStyle.Normal, UiIcon.Save).TextSize(23f).Tip("Ctrl + S");
        NeonUI.Button(row, "TESTER", CreatorDialogs.Test, ButtonStyle.Primary, UiIcon.Play).TextSize(32f).Height(58f)
            .Tip("Joue la map tout de suite, puis reviens ici (F5)");

        Refresh();
    }

    static void Gap(Component row)
    {
        NeonUI.Space(row, 6f);
    }

    static NeonButton Tool(Component row, UiIcon icon, System.Action onClick)
    {
        return NeonUI.IconButton(row, icon, onClick, "", ButtonStyle.Normal, 48f);
    }

    void Rename(string text)
    {
        text = text.Trim();
        if (text.Length > 0 && text != CreatorSession.Map.name)
            CreatorSession.Change("Renommer la map", () => CreatorSession.Map.name = text);
        nameField.SetValue(CreatorSession.Map.name, false);
    }

    static int StepIndex()
    {
        int best = 0;
        for (int i = 1; i < Steps.Length; i++)
        {
            if (Mathf.Abs(Steps[i] - CreatorSession.SnapStep) < Mathf.Abs(Steps[best] - CreatorSession.SnapStep))
                best = i;
        }

        return best;
    }

    public void Refresh()
    {
        nameField.SetValue(CreatorSession.Map.name, false);

        bool dirty = CreatorSession.Dirty;
        stateIcon.sprite = NeonSprites.Icon(dirty ? UiIcon.Pencil : UiIcon.Check);
        stateIcon.color = state.color = dirty ? NeonStyle.Gold : NeonStyle.Success;
        state.text = dirty ? "Modifiée" : "Enregistrée";
        save.interactable = dirty;

        undo.interactable = CreatorSession.CanUndo;
        redo.interactable = CreatorSession.CanRedo;
        undo.Tip(CreatorSession.CanUndo ? "Annuler : " + CreatorSession.UndoLabel + " (Ctrl + Z)" : "Rien à annuler");
        redo.Tip(CreatorSession.CanRedo ? "Rétablir : " + CreatorSession.RedoLabel + " (Ctrl + Y)" : "Rien à rétablir");

        for (int i = 0; i < tools.Length; i++)
            tools[i].Lit = (int)CreatorSession.Tool == i;
        magnet.Lit = CreatorSession.Snap;
        magnet.Tip(CreatorSession.Snap ? "Grille aimantée : active" : "Grille aimantée : coupée");
        step.SetIndex(StepIndex(), false);
    }
}
