using UnityEngine;

/// <summary>Fait tourner une pièce sur elle-même (le vinyle), avec un coup d'accélérateur sur le beat.</summary>
public class Turntable : MonoBehaviour
{
    [SerializeField] private Transform part;
    [SerializeField] private Vector3 axis = Vector3.back;
    [Tooltip("Degrés par seconde.")]
    [SerializeField] private float speed = 55f;

    void Update()
    {
        if (part != null)
            part.Rotate(axis, speed * (1f + 2.5f * BeatWatch.Pulse) * Time.deltaTime, Space.Self);
    }
}
