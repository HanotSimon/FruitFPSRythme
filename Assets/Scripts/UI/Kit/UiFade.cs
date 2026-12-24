using System;
using UnityEngine;

/// <summary>Fondu d'un groupe, en temps réel (marche aussi quand le jeu est en pause).</summary>
public class UiFade : MonoBehaviour
{
    CanvasGroup group;
    float from, to, duration, time;
    Action onDone;

    public static void Fade(CanvasGroup group, float from, float to, float seconds, Action onDone = null)
    {
        if (!group.TryGetComponent(out UiFade fade))
            fade = group.gameObject.AddComponent<UiFade>();

        fade.group = group;
        fade.from = from;
        fade.to = to;
        fade.duration = Mathf.Max(0.01f, seconds);
        fade.time = 0f;
        fade.onDone = onDone;
        fade.enabled = true;
        group.alpha = from;
    }

    void Update()
    {
        // Une image très longue (chargement) ne doit pas avaler l'animation.
        time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float t = Mathf.Clamp01(time / duration);
        group.alpha = Mathf.Lerp(from, to, t * t * (3f - 2f * t));
        if (t < 1f)
            return;

        enabled = false;
        Action done = onDone;
        onDone = null;
        done?.Invoke();
    }
}
