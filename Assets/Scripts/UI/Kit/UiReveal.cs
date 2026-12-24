using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Apparition en cascade : les éléments d'un écran arrivent l'un après l'autre, du haut vers le bas.
/// Se retire tout seul une fois en place.
/// </summary>
public class UiReveal : MonoBehaviour
{
    const float Duration = 0.2f;
    const int MaxElements = 40;     // au-delà, le reste apparaît d'un coup avec le dernier

    CanvasGroup group;
    NeonWidget widget;
    float wait, time;

    /// <summary>Fait apparaître un élément après ce délai.</summary>
    public static void Play(Component element, float delay)
    {
        if (!element.TryGetComponent(out UiReveal reveal))
            reveal = element.gameObject.AddComponent<UiReveal>();

        reveal.widget = element.GetComponent<NeonWidget>();
        if (reveal.widget == null && !element.TryGetComponent(out reveal.group))
            reveal.group = element.gameObject.AddComponent<CanvasGroup>();

        reveal.wait = delay;
        reveal.time = 0f;
        reveal.Apply(0f);
    }

    /// <summary>Fait apparaître tout le contenu d'un groupe, élément par élément.</summary>
    public static void Cascade(Component root, float firstDelay = 0f, float step = 0.025f)
    {
        List<Transform> found = new List<Transform>();
        Collect(root.transform, found);
        for (int i = 0; i < found.Count; i++)
            Play(found[i], firstDelay + Mathf.Min(i, MaxElements) * step);
    }

    // On entre dans les groupes de mise en page ; tout le reste arrive en un morceau.
    static void Collect(Transform parent, List<Transform> found)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (!child.gameObject.activeSelf)
                continue;

            bool isWidget = child.TryGetComponent(out NeonWidget _);
            bool drawn = child.TryGetComponent(out Graphic graphic) && !(graphic is UiHitArea);
            if (isWidget || (drawn && !(graphic is NeonFrame)))
                found.Add(child);
            else if (child.childCount > 0)
                Collect(child, found);
        }
    }

    void Apply(float t)
    {
        float eased = 1f - Mathf.Pow(1f - t, 3f);
        if (widget != null)
            widget.Reveal = eased;
        else if (group != null)
            group.alpha = eased;
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (wait > 0f)
        {
            wait -= dt;
            return;
        }

        time += dt;
        float t = Mathf.Clamp01(time / Duration);
        Apply(t);
        if (t >= 1f)
            Destroy(this);
    }

    // Écran fermé ou caché en pleine apparition : l'élément doit être entier s'il revient.
    void OnDisable()
    {
        Apply(1f);
        Destroy(this);
    }
}
