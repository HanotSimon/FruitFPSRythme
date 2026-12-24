using UnityEngine;

/// <summary>
/// Arrêt sur image : le temps se fige un instant pour donner du poids à un coup.
/// Les arrêts ne s'additionnent pas, sont plafonnés, et laissent toujours la priorité à une pause ou à un autre ralenti.
/// </summary>
public class HitStop
{
    const float Longest = 0.15f;        // durée maximum d'un arrêt, même si plusieurs coups s'enchaînent
    const float Rest = 0.05f;           // temps normal garanti entre deux arrêts, sinon le jeu devient pâteux

    bool active;
    float slowScale;
    float normalScale;
    float elapsed;
    float length;
    float rest;

    public void Begin(float seconds, float timeScale)
    {
        // Pause ou écran de fin : ce n'est pas à nous de faire repartir le temps.
        if (Time.timeScale <= 0f || seconds <= 0f)
            return;

        if (active)
        {
            length = Mathf.Min(Longest, Mathf.Max(length, elapsed + seconds));
            return;
        }

        if (rest > 0f)
            return;

        normalScale = Time.timeScale;
        slowScale = Mathf.Min(normalScale, Mathf.Clamp(timeScale, 0.01f, 1f));
        elapsed = 0f;
        length = Mathf.Min(Longest, seconds);
        active = true;
        Time.timeScale = slowScale;
    }

    /// <param name="realDelta">Temps réel écoulé (non dilaté).</param>
    public void Tick(float realDelta)
    {
        if (!active)
        {
            rest -= realDelta;
            return;
        }

        // Une pause est arrivée : on attend qu'elle finisse, sans rien toucher.
        if (Time.timeScale <= 0f)
            return;

        // Quelqu'un d'autre a changé la vitesse du temps (reprise après une pause, ralenti de fin) : il a le dernier mot.
        if (!Mathf.Approximately(Time.timeScale, slowScale))
        {
            active = false;
            return;
        }

        elapsed += realDelta;
        if (elapsed >= length)
            End();
    }

    /// <summary>Rend au temps sa vitesse normale tout de suite (changement de scène).</summary>
    public void End()
    {
        if (active && Mathf.Approximately(Time.timeScale, slowScale))
            Time.timeScale = normalScale;

        active = false;
        rest = Rest;
    }
}
