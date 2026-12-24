using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Le viseur vivant. Au milieu, celui de la scène (c'est WeaponSystem qui change sa couleur) ; autour, quatre
/// crochets qui se referment en tournant dès qu'un fruit est dans la ligne de mire.
/// Que des traits droits : impossible de le confondre avec les cercles des beats.
/// </summary>
public class CrosshairView : NeonGraphic
{
    const float SceneScale = 1.9f;      // le viseur d'origine, un peu plus petit pour laisser voir les crochets
    const float OpenSize = 21f;
    const float LockedSize = 15f;
    const float HitTime = 0.26f;

    // ---------- État du dessin ----------

    public Color tint = Color.white;
    /// <summary>De 0 (rien en vue) à 1 (verrouillé sur un fruit).</summary>
    public float grip;
    public float size = OpenSize;
    public float turn;

    public float hitAge = 9f;
    public float hitPower = 1f;
    public Color hitColor = Color.white;

    /// <summary>De 0 à 1 : le finisher a une cible.</summary>
    public float finisher;
    /// <summary>De 0 à 1 : son beat arrive.</summary>
    public float finisherHeat;
    /// <summary>Le fruit visé par le finisher : place et taille à l'écran (0 = pas à l'écran).</summary>
    public Vector2 targetPoint;
    public float targetSize;

    // ---------- Vie ----------

    Image sceneCrosshair;
    WeaponSystem weapon;
    Camera view;
    Spring lockTurn;
    Spring lockSize;
    float kick;

    protected override void Start()
    {
        base.Start();
        lockSize.value = OpenSize;
        FruitEnemy.Killed += OnFruitKilled;
        AdoptSceneCrosshair();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        FruitEnemy.Killed -= OnFruitKilled;
        if (weapon != null)
            weapon.Fired -= OnFired;
    }

    // Le viseur d'origine passe par-dessus les cercles. WeaponSystem garde sa référence : rien ne change pour lui.
    void AdoptSceneCrosshair()
    {
        foreach (Image image in FindObjectsByType<Image>())
        {
            if (image.name != "Crosshair")
                continue;

            sceneCrosshair = image;
            sceneCrosshair.raycastTarget = false;
            RectTransform rect = sceneCrosshair.rectTransform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            break;
        }
    }

    void OnFired(BeatResult result, bool touched)
    {
        kick = result == BeatResult.Perfect ? 1.35f : result == BeatResult.Good ? 1f : 0.55f;
        lockTurn.Kick(result == BeatResult.Miss ? 0f : 420f);
    }

    void OnFruitKilled(FruitEnemy fruit, KillCause cause)
    {
        // Plusieurs fruits presque en même temps : la marque grossit au lieu de recommencer.
        hitPower = hitAge < 0.35f ? Mathf.Min(hitPower + 0.35f, 2.2f) : 1f;
        hitAge = 0f;
        hitColor = ColorOf(cause);
    }

    static Color ColorOf(KillCause cause)
    {
        switch (cause)
        {
            case KillCause.Shot: return GameSettings.ColorOf(BeatAction.Shoot);
            case KillCause.Dash: return GameSettings.ColorOf(BeatAction.Dash);
            case KillCause.Finisher: return GameSettings.ColorOf(BeatAction.Finisher);
            case KillCause.Flames: return GameSettings.ColorOf(BeatAction.Scream);
            case KillCause.Chainsaw: return GameSettings.ColorOf(BeatAction.Chainsaw);
            default: return NeonStyle.Orange;
        }
    }

    void LateUpdate()
    {
        if (weapon == null && WeaponSystem.Instance != null)
        {
            weapon = WeaponSystem.Instance;
            weapon.Fired += OnFired;
        }

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
        float beat = RhythmManager.Instance != null ? RhythmManager.Instance.BeatPulse : 0f;

        FollowFinisherTarget(dt);
        Animate(weapon != null && weapon.OnTarget, beat * beat, dt);
        Redraw();
    }

    void Animate(bool locked, float beat, float dt)
    {
        kick = Mathf.MoveTowards(kick, 0f, dt * 6f);
        grip = Mathf.MoveTowards(grip, locked ? 1f : 0f, dt * 9f);
        lockTurn.Tick(locked ? 90f : 0f, 420f, 24f, dt);
        lockSize.Tick(locked ? LockedSize : OpenSize, 520f, 26f, dt);
        hitAge += dt;

        turn = lockTurn.value;
        size = lockSize.value + 1.8f * beat + 8f * kick * kick;

        if (sceneCrosshair != null)
        {
            tint = sceneCrosshair.color;
            sceneCrosshair.rectTransform.localScale = Vector3.one * (SceneScale * (1f + 0.1f * beat + 0.22f * kick + 0.12f * grip));
        }
        else
        {
            tint = locked ? NeonStyle.Pink : NeonStyle.Text;
        }
    }

    void FollowFinisherTarget(float dt)
    {
        PlayerController player = PlayerController.Instance;
        FruitEnemy target = player != null ? player.FinisherTarget : null;

        float untilBeat = BeatmapRenderer.Instance != null ? BeatmapRenderer.Instance.TimeUntil(BeatAction.Finisher) : float.MaxValue;
        bool soon = untilBeat < 1.5f;

        finisher = Mathf.MoveTowards(finisher, target != null ? 1f : 0f, dt * 7f);
        finisherHeat = Mathf.MoveTowards(finisherHeat, soon ? 1f : 0f, dt * 5f);

        targetSize = 0f;
        if (target == null || finisherHeat <= 0f)
            return;

        if (view == null)
            view = Camera.main;
        if (view == null)
            return;

        Vector3 screen = view.WorldToScreenPoint(target.Center);
        if (screen.z < 0.5f)
            return;

        float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
        targetPoint = new Vector2(screen.x - view.pixelRect.center.x, screen.y - view.pixelRect.center.y) / scale;

        // Un fruit fait environ 2,5 m de large : le repère l'encadre, de près comme de loin.
        float pixelsPerMeter = view.pixelHeight / (2f * screen.z * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad)) / scale;
        targetSize = Mathf.Clamp(pixelsPerMeter * 1.7f, 34f, 190f);
    }

    // ---------- Dessin ----------

    protected override void Draw(NeonPen pen)
    {
        DrawFinisher(pen);
        DrawBrackets(pen);

        if (hitAge < HitTime * Mathf.Max(1f, hitPower * 0.8f))
            DrawHit(pen);

        pen.Alpha = 1f;
        pen.Place(Vector2.zero);
    }

    void DrawBrackets(NeonPen pen)
    {
        pen.Place(Vector2.zero, turn);
        pen.Alpha = Mathf.Lerp(0.7f, 1f, grip);
        pen.Shadow(1f, 4f);
        pen.Glow(9f, 0.65f * grip);

        float arm = Mathf.Lerp(6f, 8f, grip);
        float width = Mathf.Lerp(2f, 3.4f, grip);
        for (int x = -1; x <= 1; x += 2)
        {
            for (int y = -1; y <= 1; y += 2)
            {
                pen.From(x * size, y * (size - arm));
                pen.To(x * size, y * size);
                pen.To(x * (size - arm), y * size);
                pen.Stroke(width, tint);
            }
        }
    }

    // La marque de coup : une croix qui claque quand un fruit meurt.
    void DrawHit(NeonPen pen)
    {
        float k = Mathf.Clamp01(hitAge / (HitTime * Mathf.Max(1f, hitPower * 0.8f)));
        float inner = Mathf.Lerp(7f, 15f, HudKit.EaseOut(k)) * hitPower;
        float length = Mathf.Lerp(15f, 5f, k) * Mathf.Sqrt(hitPower);

        pen.Alpha = 1f - k * k;
        pen.Shadow(1f, 4f);
        pen.Glow(10f, 0.9f);

        for (int i = 0; i < 4; i++)
        {
            pen.Place(Vector2.zero, 45f + i * 90f);
            Vector2 from = new Vector2(inner, 0f), to = new Vector2(inner + length, 0f);
            pen.Line(from, to, 4.5f, hitColor, 2.5f);
        }

        pen.Shadow(0f);
        pen.Glow(0f, 0f);
        for (int i = 0; i < 4; i++)
        {
            pen.Place(Vector2.zero, 45f + i * 90f);
            pen.Line(new Vector2(inner + 0.5f, 0f), new Vector2(inner + length - 0.5f, 0f), 2f, Color.white, 1f);
        }
    }

    // Quatre pointes dorées près du viseur : le finisher a une cible. Et quand son beat arrive, la cible elle-même
    // est encadrée : on sait sur quel fruit on va fondre.
    void DrawFinisher(NeonPen pen)
    {
        if (finisher <= 0f)
            return;

        Color gold = GameSettings.ColorOf(BeatAction.Finisher);
        float throb = finisherHeat * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 14f));

        pen.Alpha = finisher * Mathf.Lerp(0.55f, 1f, finisherHeat);
        pen.Shadow(1f, 4f);
        pen.Glow(8f, 0.7f * finisherHeat);
        float near = 27f - 2f * throb + (1f - finisher) * 14f;
        float tall = Mathf.Lerp(5f, 7.5f, finisherHeat);
        for (int i = 0; i < 4; i++)
        {
            pen.Place(Vector2.zero, i * 90f);
            pen.From(near, 0f);
            pen.To(near + tall, tall * 0.75f);
            pen.To(near + tall, -tall * 0.75f);
            pen.Stroke(1.2f, gold, true);
            pen.Fill(gold);
        }

        if (targetSize <= 0f)
            return;

        // Losange : ni un cercle, ni les crochets carrés du viseur.
        float half = targetSize * (1f + 0.05f * throb + 0.5f * (1f - finisherHeat));
        float arm = Mathf.Clamp(half * 0.32f, 12f, 40f);
        pen.Alpha = finisher * finisherHeat;
        for (int i = 0; i < 4; i++)
        {
            pen.Place(targetPoint, 45f + i * 90f);
            float corner = half * 0.7071f;
            pen.From(corner, corner - arm);
            pen.To(corner, corner);
            pen.To(corner - arm, corner);
            pen.Stroke(3f, gold);
        }

        pen.Place(targetPoint);
        pen.Lightning(new Vector2(0f, half + 22f), 26f, gold);
    }
}
