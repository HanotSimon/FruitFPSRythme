using UnityEngine;

/// <summary>Fait battre les membranes d'un ampli sur le beat.</summary>
public class BeatSpeaker : MonoBehaviour
{
    [Tooltip("Les membranes : elles avancent vers l'avant de l'ampli (-Z).")]
    [SerializeField] private Transform membranes;
    [Tooltip("Avancée sur le beat, en mètres.")]
    [Range(0f, 0.5f)] [SerializeField] private float travel = 0.16f;

    Vector3 rest;
    bool moved;

    void Awake()
    {
        if (membranes == null)
            enabled = false;
        else
            rest = membranes.localPosition;
    }

    void Update()
    {
        float pulse = BeatWatch.Pulse;
        if (pulse <= 0f && !moved)
            return;

        // Avance d'un coup, puis dépasse un peu en revenant : la membrane claque au lieu de glisser.
        float push = pulse * pulse - 0.35f * Mathf.Sin(pulse * Mathf.PI);
        membranes.localPosition = rest + Vector3.back * (push * travel);
        moved = pulse > 0f;
    }
}
