using TMPro;
using UnityEngine;

/// <summary>
/// La barre des actions, en bas : une case par action avec son pictogramme et sa vraie touche.
/// Une case s'allume quand c'est l'action du prochain beat, ou quand elle est possible (mur à portée, saut en l'air).
/// Un voile y descend pendant la recharge. Se cache dans les Options (« aide des touches »).
/// </summary>
public class ActionBar : NeonGraphic
{
    public enum Slot { Jump, Shoot, Dash, Finisher, Hold, Knife, Wall }

    public const int Count = 7;
    const float SlotWidth = 98f;
    const float SlotHeight = 86f;
    const float Gap = 8f;
    const float Cut = 13f;
    const float NamesTime = 14f;    // les noms des actions s'effacent après quelques secondes de jeu

    static readonly string[] Names = { "SAUT", "TIR", "DASH", "FINISHER", "MAINTIENS", "COUTEAU", "MUR" };
    static readonly GameAction[] Inputs =
    {
        GameAction.Jump, GameAction.Shoot, GameAction.Dash, GameAction.Finisher, GameAction.Hold, GameAction.Knife, GameAction.WallDash
    };

    // ---------- État du dessin, une valeur par case ----------

    /// <summary>De 0 (au repos) à 1 (à faire maintenant).</summary>
    public readonly float[] lit = new float[Count];
    /// <summary>De 1 (vient de servir) à 0 (prête).</summary>
    public readonly float[] cooldown = new float[Count];
    /// <summary>Petit éclat quand la recharge se termine.</summary>
    public readonly float[] ready = new float[Count];
    /// <summary>L'action longue de la map : flammes ou tronçonneuse.</summary>
    public BeatAction holdAction = BeatAction.Scream;
    /// <summary>Faux si la map n'a aucun long son : la case reste éteinte.</summary>
    public bool hasHold = true;

    readonly TextMeshProUGUI[] keys = new TextMeshProUGUI[Count];
    readonly TextMeshProUGUI[] names = new TextMeshProUGUI[Count];
    CanvasGroup group;
    BeatmapData readMap;
    float namesAlpha = 1f;
    int drawnState;

    // ---------- Construction ----------

    public static ActionBar Create(Transform parent)
    {
        ActionBar bar = Create<ActionBar>("Actions", HudKit.Area("Barre des actions", parent, new Vector2(0.5f, 0f), new Vector2(0f, 22f)));
        bar.group = bar.gameObject.AddComponent<CanvasGroup>();

        for (int i = 0; i < Count; i++)
        {
            Vector2 center = CenterOf(i);

            // Une touche au nom long (« Clic gauche ») rétrécit pour tenir dans sa case.
            TextMeshProUGUI key = HudKit.Label("Touche", bar.transform, 17f, NeonStyle.Text);
            key.rectTransform.anchoredPosition = new Vector2(center.x, 14f);
            key.rectTransform.sizeDelta = new Vector2(SlotWidth - 14f, 22f);
            key.enableAutoSizing = true;
            key.fontSizeMin = 10f;
            key.fontSizeMax = 17f;
            bar.keys[i] = key;

            TextMeshProUGUI name = HudKit.Label("Nom", bar.transform, 14f, NeonStyle.TextDim);
            name.rectTransform.anchoredPosition = new Vector2(center.x, SlotHeight + 13f);
            name.text = Names[i];
            bar.names[i] = name;
        }

        return bar;
    }

    public static Vector2 CenterOf(int slot)
    {
        return new Vector2((slot - (Count - 1) * 0.5f) * (SlotWidth + Gap), SlotHeight * 0.5f);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        GameSettings.Changed += ReadSettings;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        GameSettings.Changed -= ReadSettings;
    }

    protected override void Start()
    {
        base.Start();
        ReadSettings();
    }

    void ReadSettings()
    {
        if (group == null)
            return;

        group.alpha = GameSettings.Current.showKeys ? 1f : 0f;
        for (int i = 0; i < Count; i++)
            keys[i].text = GameInput.NameOf(Inputs[i]);
        drawnState = 0;
    }

    // ---------- Chaque image ----------

    void LateUpdate()
    {
        if (!GameSettings.Current.showKeys)
            return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        ReadState(dt);
        FadeNames(dt);

        // On ne redessine que si une case a changé à l'œil.
        int state = holdAction == BeatAction.Scream ? 17 : 31;
        for (int i = 0; i < Count; i++)
            state = state * 31 + Mathf.RoundToInt(lit[i] * 60f) * 7919 + Mathf.RoundToInt(cooldown[i] * 80f) * 331 + Mathf.RoundToInt(ready[i] * 20f);
        if (state == drawnState)
            return;

        drawnState = state;
        Redraw();
    }

    void ReadState(float dt)
    {
        PlayerController player = PlayerController.Instance;
        BeatmapRenderer beats = BeatmapRenderer.Instance;
        BeatEvent next = beats != null ? beats.NextBeat : null;

        ReadHoldAction(next);
        bool holding = HoldAction.Instance != null && HoldAction.Instance.IsActive;

        for (int i = 0; i < Count; i++)
        {
            Slot slot = (Slot)i;
            float target = 0f;

            if (next != null && slot == SlotOf(next.action))
                target = 0.35f + 0.65f * Mathf.Clamp01(1f - beats.NextBeatIn / 0.7f);
            if (slot == Slot.Hold && holding)
                target = 1f;
            if (slot == Slot.Wall && player != null && player.WallInReach)
                target = 0.8f;
            if (slot == Slot.Jump && player != null && player.AirJumpReady)
                target = 0.8f;

            // S'allume d'un coup, s'éteint en douceur.
            lit[i] = target > lit[i] ? target : Mathf.MoveTowards(lit[i], target, dt * 5f);
        }

        SetCooldown(Slot.Dash, player != null ? player.DashCooldownLeft : 0f, dt);
        SetCooldown(Slot.Knife, KnifeThrower.Instance != null ? KnifeThrower.Instance.CooldownLeft : 0f, dt);
    }

    void SetCooldown(Slot slot, float left, float dt)
    {
        int i = (int)slot;
        ready[i] = cooldown[i] > 0f && left <= 0f ? 1f : Mathf.MoveTowards(ready[i], 0f, dt * 4f);
        cooldown[i] = left;
    }

    static Slot SlotOf(BeatAction action)
    {
        switch (action)
        {
            case BeatAction.Dash: return Slot.Dash;
            case BeatAction.Finisher: return Slot.Finisher;
            case BeatAction.Scream:
            case BeatAction.Chainsaw: return Slot.Hold;
            default: return Slot.Shoot;
        }
    }

    // La case « maintiens » montre l'action longue qui arrive, et s'efface si la map n'en a pas.
    void ReadHoldAction(BeatEvent next)
    {
        if (next != null && next.IsHold)
            holdAction = next.action;

        RhythmManager rhythm = RhythmManager.Instance;
        if (rhythm == null || rhythm.beatmap == readMap)
            return;

        readMap = rhythm.beatmap;
        hasHold = false;
        foreach (BeatEvent beat in rhythm.Beats)
        {
            if (!beat.IsHold)
                continue;
            hasHold = true;
            holdAction = beat.action;
            break;
        }

        HudKit.SetAlpha(keys[(int)Slot.Hold], hasHold ? 1f : 0.3f);
        drawnState = 0;
    }

    void FadeNames(float dt)
    {
        if (namesAlpha <= 0f || RhythmManager.Instance == null || RhythmManager.Instance.GetSongTime() < NamesTime)
            return;

        namesAlpha = Mathf.MoveTowards(namesAlpha, 0f, dt);
        foreach (TextMeshProUGUI name in names)
            HudKit.SetAlpha(name, namesAlpha);
    }

    // ---------- Dessin ----------

    protected override void Draw(NeonPen pen)
    {
        for (int i = 0; i < Count; i++)
            DrawSlot(pen, i);
    }

    void DrawSlot(NeonPen pen, int i)
    {
        Slot slot = (Slot)i;
        Color color = ColorOf(slot);
        float glow = lit[i];
        bool off = slot == Slot.Hold && !hasHold;
        Vector2 center = CenterOf(i);

        pen.Place(new Vector2(center.x, 0f));
        pen.Alpha = off ? 0.45f : 1f;

        // Fond
        pen.Shadow(0f);
        pen.Glow(0f, 0f);
        pen.CutRect(-SlotWidth * 0.5f, 0f, SlotWidth, SlotHeight, Cut);
        Color low = Color.Lerp(NeonStyle.Fade(NeonStyle.Background, 0.9f), NeonStyle.Fade(color, 0.75f), glow * 0.55f);
        Color high = Color.Lerp(NeonStyle.Fade(NeonStyle.Panel, 0.84f), NeonStyle.Fade(color, 0.6f), glow * 0.35f);
        pen.Fill(low, high);

        // Recharge : un voile qui descend, avec son bord lumineux
        if (cooldown[i] > 0.01f)
        {
            float top = SlotHeight * cooldown[i];
            float cutHere = Mathf.Max(0f, top - (SlotHeight - Cut));
            pen.From(-SlotWidth * 0.5f, 0f);
            pen.To(SlotWidth * 0.5f - Cut, 0f);
            pen.To(SlotWidth * 0.5f, Mathf.Min(Cut, top));
            pen.To(SlotWidth * 0.5f, top);
            pen.To(-SlotWidth * 0.5f + cutHere, top);
            pen.To(-SlotWidth * 0.5f, Mathf.Min(top, SlotHeight - Cut));
            pen.Fill(NeonStyle.Fade(color, 0.22f));
            pen.Line(new Vector2(-SlotWidth * 0.5f + cutHere, top), new Vector2(SlotWidth * 0.5f, top), 2f, color);
        }

        // Cadre
        float bright = Mathf.Max(glow, ready[i]);
        pen.Shadow(0.7f, 5f);
        pen.Glow(8f + 8f * bright, 0.15f + 0.75f * bright);
        pen.CutRect(-SlotWidth * 0.5f, 0f, SlotWidth, SlotHeight, Cut);
        pen.Stroke(Mathf.Lerp(1.6f, 3f, bright), Color.Lerp(NeonStyle.Fade(color, 0.55f), Color.Lerp(color, Color.white, 0.35f * bright), bright), true);

        // Pictogramme
        pen.Place(new Vector2(center.x, 53f), 0f, 1f + 0.12f * bright);
        pen.Alpha = off ? 0.35f : cooldown[i] > 0.01f ? 0.45f : Mathf.Lerp(0.85f, 1f, bright);
        pen.Shadow(0.6f, 4f);
        pen.Glow(8f, 0.3f + 0.5f * bright);
        DrawIcon(pen, slot, Color.Lerp(color, Color.white, 0.55f * bright));
    }

    Color ColorOf(Slot slot)
    {
        switch (slot)
        {
            case Slot.Shoot: return GameSettings.ColorOf(BeatAction.Shoot);
            case Slot.Dash: return GameSettings.ColorOf(BeatAction.Dash);
            case Slot.Finisher: return GameSettings.ColorOf(BeatAction.Finisher);
            case Slot.Hold: return GameSettings.ColorOf(holdAction);
            default: return NeonStyle.TextDim;
        }
    }

    void DrawIcon(NeonPen pen, Slot slot, Color color)
    {
        switch (slot)
        {
            case Slot.Shoot: ActionIcons.Shoot(pen, color); break;
            case Slot.Dash: ActionIcons.Dash(pen, color); break;
            case Slot.Finisher: ActionIcons.Finisher(pen, color); break;
            case Slot.Hold:
                if (holdAction == BeatAction.Chainsaw) ActionIcons.Saw(pen, color);
                else ActionIcons.Flame(pen, color);
                break;
            case Slot.Knife: ActionIcons.Knife(pen, color); break;
            case Slot.Wall: ActionIcons.Wall(pen, color); break;
            default: ActionIcons.Jump(pen, color); break;
        }
    }
}
