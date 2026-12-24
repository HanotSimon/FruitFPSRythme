using TMPro;
using UnityEngine;

/// <summary>Un texte qui claque à l'écran, reste un instant, puis s'efface. Toujours recyclé, jamais détruit.</summary>
public class PopText
{
    const float ArriveTime = 0.1f;
    const float FadeTime = 0.2f;

    public readonly TextMeshProUGUI Text;

    readonly RectTransform rect;
    Vector2 position;
    Vector2 drift;
    float duration;
    float startScale;
    float tilt;

    public float Age { get; private set; }
    public bool Alive { get; private set; }

    public PopText(TextMeshProUGUI text)
    {
        Text = text;
        rect = text.rectTransform;
        HudKit.SetAlpha(text, 0f);
    }

    /// <summary>Fait apparaître le texte (à remplir avant).</summary>
    /// <param name="drift">Déplacement total, en px, entre son arrivée et sa disparition.</param>
    /// <param name="startScale">Taille à l'arrivée, avant de se caler à 1.</param>
    public void Show(Vector2 position, Vector2 drift, float duration, float startScale = 1.6f, float tilt = 0f)
    {
        this.position = position;
        this.drift = drift;
        this.duration = duration;
        this.startScale = startScale;
        this.tilt = tilt;
        Age = 0f;
        Alive = true;
        Tick(0f);
    }

    /// <summary>Place voulue : le texte y glisse (pour une liste qui se décale).</summary>
    public void MoveTo(Vector2 target, float dt)
    {
        position = Vector2.Lerp(position, target, 1f - Mathf.Exp(-14f * dt));
    }

    /// <summary>Écourte la fin : un nouveau texte prend la place.</summary>
    public void Hurry()
    {
        if (Alive)
            duration = Mathf.Min(duration, Age + FadeTime * 0.6f);
    }

    public void Hide()
    {
        Alive = false;
        HudKit.SetAlpha(Text, 0f);
    }

    public void Tick(float dt)
    {
        if (!Alive)
            return;

        Age += dt;
        if (Age >= duration)
        {
            Hide();
            return;
        }

        float arrive = HudKit.EaseOut(Age / ArriveTime);
        rect.anchoredPosition = position + drift * HudKit.EaseOut(Age / duration);
        rect.localScale = Vector3.one * Mathf.Lerp(startScale, 1f, arrive);
        rect.localRotation = Quaternion.Euler(0f, 0f, tilt);
        HudKit.SetAlpha(Text, Mathf.Min(arrive * 1.4f, (duration - Age) / FadeTime));
    }
}
