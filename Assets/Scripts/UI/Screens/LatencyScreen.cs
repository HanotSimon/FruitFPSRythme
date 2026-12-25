using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Mesure le retard du son : un tic régulier, le joueur tape dessus huit fois, on propose une valeur.
/// Ensuite un cercle se referme avec ce réglage, pour vérifier à l'œil et corriger au curseur.
/// </summary>
public class LatencyScreen : UiScreen
{
    const int Taps = 8;
    const float Period = 0.8f;          // assez long pour ne jamais confondre un tic avec le suivant
    const float MostEarly = 0.2f;       // au-delà, l'appui était pour le tic d'avant, entendu en retard
    const int Rate = 44100;

    /// <summary>Appelé quand le réglage a changé.</summary>
    public Action Done;

    AudioSource source;
    AudioClip tick;
    double clock;                       // position dans la boucle de tics, lissée
    int lastSamples = -1;

    readonly List<float> delays = new List<float>();
    float before;                       // réglage à l'arrivée, repris si le joueur annule
    float sinceTap = 10f;
    bool measured, accepted;

    TextMeshProUGUI title, text, count;
    LatencyCircle circle;
    NeonSlider slider;
    RectTransform results;
    NeonFrame tap;

    protected override void Build(RectTransform root)
    {
        NeonUI.Veil(root, 0.9f);
        NeonFrame panel = NeonUI.Panel(root, NeonStyle.Cyan).Place(TextAnchor.MiddleCenter, 0f, 0f, 1060f, 900f);
        panel.Corner = true;

        title = NeonUI.Title(panel, "", 50f, NeonStyle.Cyan).DockTop(70f, 50f, 34f, 50f).Centered();
        text = NeonUI.Paragraph(panel, "", 25f).DockTop(100f, 80f, 116f, 80f).Centered();

        circle = NeonGraphic.Create<LatencyCircle>("Cercle", panel.transform).Place(TextAnchor.UpperCenter, 0f, 226f, 360f, 360f);
        count = NeonUI.Title(circle, "", 84f, NeonStyle.Cyan).Centered();

        // Un simple cadre, pas un bouton : c'est l'instant de l'appui qui compte, pas celui où on relâche.
        tap = NeonUI.Panel(panel, NeonStyle.Pink).DockBottom(100f, 220f, 120f, 220f);
        tap.SetFill(NeonStyle.Pink, Color.Lerp(NeonStyle.Pink, NeonStyle.Background, 0.35f));
        NeonUI.Title(tap, "TAPE ICI, OU ESPACE", 36f).Centered();

        results = NeonUI.Column(panel, 16f).DockBottom(230f, 80f, 40f, 80f);
        slider = OptionsPanel.LatencySlider(results);
        RectTransform buttons = NeonUI.Row(results, 16f, TextAnchor.MiddleCenter);
        NeonUI.Button(buttons, "Recommencer", Restart, ButtonStyle.Quiet, UiIcon.Refresh);
        NeonUI.Button(buttons, "C'EST BON", Accept, ButtonStyle.Primary, UiIcon.Check).TextSize(32f).Width(300f).Height(76f);

        NeonUI.IconButton(panel, UiIcon.Cross, OnEscape, "Annuler (Échap)", ButtonStyle.Quiet).Place(TextAnchor.UpperRight, 20f, 20f, 52f, 52f);

        before = GameSettings.Current.audioLatencyMs;
        Mute(true);
        StartTicking();
        Restart();
        // Espace sert à taper, pas à cliquer sur un bouton.
        NeonUI.KeyboardNavigation = false;
    }

    static void Mute(bool muted)
    {
        if (MenuAudio.Instance == null)
            return;

        MenuAudio.Instance.Muted = muted;
        if (muted)
            MenuAudio.Instance.StopPreview();
    }

    protected override void OnHidden()
    {
        Mute(false);
        NeonUI.KeyboardNavigation = true;
        if (!accepted)
        {
            GameSettings.Current.audioLatencyMs = before;
            GameSettings.Apply(false);
        }
        Done?.Invoke();
    }

    protected override void OnDestroy()
    {
        if (tick != null)
            Destroy(tick);
        base.OnDestroy();
    }

    protected override void OnEnter()
    {
        if (measured)
            Accept();
    }

    void Accept()
    {
        accepted = true;
        Close();
    }

    // ---------- Le tic ----------

    // Une boucle d'un seul tic : sa position de lecture sert d'horloge, même quand le jeu est en pause.
    void StartTicking()
    {
        float[] data = new float[Mathf.RoundToInt(Rate * Period)];
        for (int i = 0; i < Rate / 12; i++)
        {
            float t = i / (float)Rate;
            data[i] = (Mathf.Sin(t * 1760f * Mathf.PI * 2f) + 0.5f * Mathf.Sin(t * 3520f * Mathf.PI * 2f)) * Mathf.Exp(-t * 70f) * 0.55f;
        }

        tick = AudioClip.Create("Tic", data.Length, 1, Rate, false);
        tick.SetData(data, 0);

        source = gameObject.AddComponent<AudioSource>();
        source.clip = tick;
        source.loop = true;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;
        source.ignoreListenerVolume = false;
        source.volume = Mathf.Max(0.35f, GameSettings.Current.sfxVolume);
        source.Play();
    }

    // Comme l'horloge du jeu : le son avance par paliers, on suit le temps réel entre deux.
    void UpdateClock()
    {
        clock = Mod(clock + Time.unscaledDeltaTime);
        int samples = source.timeSamples;
        double position = samples / (double)Rate;
        double error = Mod(position - clock + Period * 0.5) - Period * 0.5;

        if (Math.Abs(error) > 0.08)
            clock = position;
        else if (samples != lastSamples)
            clock = Mod(clock + error * 0.12);
        lastSamples = samples;
    }

    static double Mod(double value)
    {
        value %= Period;
        return value < 0.0 ? value + Period : value;
    }

    // ---------- Mesurer ----------

    void Restart()
    {
        delays.Clear();
        measured = false;
        results.Show(false);
        tap.Show(true);
        title.text = "TAPE SUR LE TIC";
        text.text = "Écoute, sans te fier à l'image, et appuie en même temps que chaque tic. Huit fois suffisent.";
        count.text = Taps.ToString();
        circle.Mode(false);
    }

    void Tap()
    {
        // De -0,2 s (un peu en avance) à +0,6 s (très en retard).
        float delay = (float)clock;
        if (delay > Period - MostEarly)
            delay -= Period;

        delays.Add(delay);
        sinceTap = 0f;
        circle.Hit();
        Sfx.Play(SoundId.UiHover);
        count.text = Mathf.Max(0, Taps - delays.Count).ToString();

        if (delays.Count >= Taps)
            Propose();
    }

    void Propose()
    {
        // Les deux premiers servent à prendre le rythme ; la médiane ignore un appui raté.
        List<float> kept = delays.GetRange(2, delays.Count - 2);
        kept.Sort();
        float median = (kept[kept.Count / 2] + kept[(kept.Count - 1) / 2]) * 0.5f;
        float spread = kept[kept.Count - 2] - kept[1];

        float value = Mathf.Clamp(Mathf.Round(median * 1000f / 5f) * 5f, -100f, 500f);
        // Un écart minuscule, c'est la main du joueur, pas son casque.
        if (Mathf.Abs(value) <= 15f)
            value = 0f;

        measured = true;
        GameSettings.Current.audioLatencyMs = value;
        GameSettings.Apply(false);
        slider.SetValue(value, false);

        tap.Show(false);
        results.Show(true);
        count.text = "";
        title.text = value == 0f ? "PILE À L'HEURE" : "DÉCALAGE : " + value + " MS";
        text.text = spread > 0.12f
            ? "Tes appuis étaient assez irréguliers : recommence, ou règle à l'œil. Le cercle doit toucher l'anneau pile sur le tic."
            : "Vérifie : le cercle doit toucher l'anneau pile quand tu entends le tic. Sinon, corrige au curseur.";
        circle.Mode(true);
        PauseSound.Play(SoundId.ComboUp);
    }

    void Update()
    {
        if (IsClosing || source == null)
            return;

        UpdateClock();
        sinceTap += Time.unscaledDeltaTime;

        if (!measured && sinceTap > 0.25f && Pressed())
            Tap();

        // Ce que le joueur entend maintenant est parti il y a « décalage » secondes.
        float heard = (float)Mod(clock - GameSettings.Current.audioLatencyMs * 0.001);
        circle.Show(heard / Period);
    }

    bool Pressed()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            return true;

        // Sur l'appui et non sur le clic relâché : c'est l'instant qui compte.
        Mouse mouse = Mouse.current;
        return mouse != null && mouse.leftButton.wasPressedThisFrame
               && RectTransformUtility.RectangleContainsScreenPoint(tap.Rect(), mouse.position.ReadValue());
    }
}

/// <summary>Le cercle de l'outil de mesure : il s'allume à chaque appui, puis se referme sur l'anneau.</summary>
public class LatencyCircle : NeonGraphic
{
    const float Target = 78f;
    const float Far = 172f;

    bool closing;
    float phase;
    float flash;

    /// <param name="showClosing">Vrai pour vérifier : le cercle se referme sur chaque tic.</param>
    public void Mode(bool showClosing)
    {
        closing = showClosing;
        Redraw();
    }

    public void Hit()
    {
        flash = 1f;
    }

    /// <param name="newPhase">Position entre deux tics, de 0 à 1.</param>
    public void Show(float newPhase)
    {
        phase = newPhase;
        flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 4f);
        Redraw();
    }

    protected override void Draw(NeonPen pen)
    {
        float light = closing ? Mathf.Clamp01(1f - phase * 4f) : flash;
        pen.Shadow(0.6f, 6f);
        pen.Glow(10f + 26f * light, 0.3f + 0.6f * light);
        pen.Ring(rectTransform.rect.center, Target, 4f + 5f * light, Color.Lerp(NeonStyle.Text, NeonStyle.Cyan, light));

        if (!closing)
            return;

        pen.Alpha = Mathf.SmoothStep(0f, 1f, phase * 4f);
        pen.Glow(12f, 0.5f);
        pen.Ring(rectTransform.rect.center, Mathf.Lerp(Far, Target, phase), 6f, NeonStyle.Pink);
    }
}
