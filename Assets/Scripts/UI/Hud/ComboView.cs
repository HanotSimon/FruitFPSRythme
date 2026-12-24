using TMPro;
using UnityEngine;

/// <summary>
/// Le combo, à gauche du viseur : le nombre de beats réussis d'affilée et un mot qui monte en puissance.
/// Fêté tous les 25, brisé au premier raté.
/// </summary>
public class ComboView : NeonGraphic
{
    const int FirstShown = 5;
    const int Milestone = 25;
    const float BreakTime = 0.6f;
    const float PartyTime = 0.7f;

    static readonly int[] Tiers = { 5, 10, 25, 50, 75, 100, 150, 200 };
    static readonly string[] Words =
    {
        "EN RYTHME", "ÇA PRESSE", "GROS JUS", "HEADBANG", "FURIE", "PULPE FICTION", "DIEU DU RIFF", "APOCALYPSE"
    };

    // ---------- État du dessin ----------

    public int combo;
    /// <summary>De 0 à 1 : présence à l'écran.</summary>
    public float presence;
    /// <summary>1 à chaque beat réussi, puis retombe.</summary>
    public float pop;
    public float partyAge = 9f;
    public float breakAge = 9f;
    public Color tint = NeonStyle.Text;

    RectTransform area;
    CanvasGroup group;
    TextMeshProUGUI number;
    TextMeshProUGUI word;
    TextMeshProUGUI party;
    int shownTier = -1;

    public static ComboView Create(Transform parent)
    {
        RectTransform area = HudKit.Area("Combo", parent, new Vector2(0.5f, 0.5f), new Vector2(-500f, 6f));
        ComboView view = Create<ComboView>("Éclats", area);
        view.area = area;
        view.group = area.gameObject.AddComponent<CanvasGroup>();
        view.group.alpha = 0f;

        view.number = HudKit.Title("Nombre", area, 104f, NeonStyle.Text);
        view.number.rectTransform.anchoredPosition = new Vector2(0f, 26f);
        view.word = HudKit.Title("Mot", area, 32f, NeonStyle.Text);
        view.word.rectTransform.anchoredPosition = new Vector2(0f, -44f);
        view.party = HudKit.Title("Palier", area, 104f, Color.white);
        view.party.rectTransform.anchoredPosition = new Vector2(0f, 26f);
        HudKit.SetAlpha(view.party, 0f);
        return view;
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        int now = RhythmManager.Instance != null ? RhythmManager.Instance.Combo : 0;

        if (now > combo)
            Grow(now);
        else if (now < combo)
            Break();
        combo = now;

        breakAge += dt;
        partyAge += dt;
        pop = Mathf.MoveTowards(pop, 0f, dt * 6f);

        bool visible = combo >= FirstShown || breakAge < BreakTime;
        presence = Mathf.MoveTowards(presence, visible ? 1f : 0f, dt * 7f);
        group.alpha = presence;
        if (presence <= 0f)
            return;

        Animate();
        Redraw();
    }

    void Grow(int now)
    {
        breakAge = 9f;
        pop = 1f;
        if (now < FirstShown)
            return;

        HudKit.SetNumber(number, now);

        int tier = TierOf(now);
        if (tier != shownTier)
        {
            shownTier = tier;
            word.text = Words[tier];
        }

        tint = ColorOf(tier);
        number.color = Color.Lerp(tint, Color.white, 0.35f);
        word.color = tint;

        if (now % Milestone != 0)
            return;

        partyAge = 0f;
        HudKit.SetNumber(party, now);
        Sfx.Play(SoundId.ComboUp, 0.9f, 1f + Mathf.Min(0.5f, now / Milestone * 0.06f));
        Fx.ScreenFlash(tint, 0.14f, 0.35f);
    }

    void Break()
    {
        shownTier = -1;
        if (combo < FirstShown)
            return;

        breakAge = 0f;
        partyAge = 9f;
        tint = NeonStyle.Danger;
        number.color = word.color = NeonStyle.Danger;
        word.text = "COMBO BRISÉ";
    }

    static int TierOf(int combo)
    {
        int tier = 0;
        while (tier < Tiers.Length - 1 && combo >= Tiers[tier + 1])
            tier++;
        return tier;
    }

    static Color ColorOf(int tier)
    {
        switch (tier)
        {
            case 0: return NeonStyle.Text;
            case 1: return NeonStyle.Good;
            case 2: return NeonStyle.Cyan;
            case 3: return NeonStyle.Violet;
            case 4: return NeonStyle.Pink;
            case 5: return NeonStyle.Orange;
            default: return NeonStyle.Gold;
        }
    }

    void Animate()
    {
        float broken = Mathf.Clamp01(breakAge / BreakTime);
        float fall = breakAge < BreakTime ? broken * broken : 0f;

        number.rectTransform.localScale = Vector3.one * (1f + 0.22f * pop * pop);
        number.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 3f - 14f * fall);
        number.rectTransform.anchoredPosition = new Vector2(0f, 26f - 90f * fall);
        word.rectTransform.anchoredPosition = new Vector2(-6f, -44f - 40f * fall);
        HudKit.SetAlpha(number, 1f - fall);
        HudKit.SetAlpha(word, 1f - fall);

        // Le nombre du palier grandit et s'évapore.
        float k = Mathf.Clamp01(partyAge / PartyTime);
        HudKit.SetAlpha(party, partyAge < PartyTime ? 0.75f * (1f - k) : 0f);
        party.rectTransform.localScale = Vector3.one * (1f + 1.1f * HudKit.EaseOut(k));
    }

    protected override void Draw(NeonPen pen)
    {
        // Chemin vers le prochain palier : 25 beats, une barre penchée.
        if (breakAge > BreakTime)
        {
            const float width = 190f;
            float done = combo % Milestone / (float)Milestone;
            pen.Slant(-width * 0.5f - 4f, -74f, width, 6f, 3f);
            pen.Fill(NeonStyle.Fade(NeonStyle.Background, 0.65f));
            pen.Shadow(0.6f, 4f);
            pen.Glow(8f, 0.5f);
            if (done > 0f)
                pen.Line(new Vector2(-width * 0.5f - 2f, -71f), new Vector2(width * (done - 0.5f) - 2f, -71f), 4f, tint);
        }

        if (partyAge < PartyTime)
            DrawParty(pen);
        if (breakAge < BreakTime)
            DrawBreak(pen);
    }

    void DrawParty(NeonPen pen)
    {
        float k = partyAge / PartyTime;
        Vector2 center = new Vector2(0f, 20f);

        pen.Shadow(0.4f, 5f);
        pen.Glow(16f, 0.8f);
        pen.Alpha = 1f - k;

        int shape = combo * 7 + Mathf.FloorToInt(partyAge / 0.07f) * 19;
        for (int i = 0; i < 8; i++)
        {
            float angle = (i + 0.5f * NeonPen.Noise(combo + i)) * 45f * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angle) * 1.2f, Mathf.Sin(angle));
            float near = Mathf.Lerp(70f, 110f, k);
            pen.Bolt(center + direction * near, center + direction * (near + Mathf.Lerp(35f, 80f, NeonPen.Noise(shape + i))),
                     12f, shape + i * 11, 5f, Color.Lerp(tint, Color.white, 0.4f));
        }
    }

    void DrawBreak(NeonPen pen)
    {
        float k = breakAge / BreakTime;
        pen.Alpha = 1f - k;
        pen.Shadow(0.6f, 4f);
        pen.Glow(10f, 0.6f);
        // Une fissure traverse le nombre.
        float open = Mathf.Lerp(0.4f, 1f, HudKit.EaseOut(k * 3f));
        pen.Bolt(new Vector2(-96f * open, 62f * open), new Vector2(92f * open, -8f - 20f * open), 13f, 77, 5f, NeonStyle.Danger);
    }
}
