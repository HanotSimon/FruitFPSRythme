using UnityEngine;

/// <summary>Une pièce qui oscille quand le beat la frappe (la cymbale), puis se calme toute seule.</summary>
public class BeatSwing : MonoBehaviour
{
    [SerializeField] private Transform part;
    [Tooltip("Force du coup, en degrés.")]
    [Range(0f, 25f)] [SerializeField] private float strength = 7f;

    const float Stiffness = 130f;
    const float Friction = 2.6f;

    BeatWatch beats;
    Quaternion rest;
    Vector2 angle;
    Vector2 speed;
    float side;

    void Awake()
    {
        if (part == null)
        {
            enabled = false;
            return;
        }

        rest = part.localRotation;
        side = Random.value * 360f;
    }

    void Update()
    {
        if (beats.Tick())
        {
            // Chaque coup vient d'un autre côté.
            side += 137f;
            Vector2 hit = new Vector2(Mathf.Cos(side * Mathf.Deg2Rad), Mathf.Sin(side * Mathf.Deg2Rad));
            speed = Vector2.ClampMagnitude(speed + hit * (strength * 11f), strength * 18f);
        }

        if (speed.sqrMagnitude + angle.sqrMagnitude < 0.0001f)
            return;

        // Pas trop longs : le ressort resterait stable même si l'image rame.
        float dt = Mathf.Min(Time.deltaTime, 0.033f);
        speed += (-angle * Stiffness - speed * Friction) * dt;
        angle += speed * dt;
        part.localRotation = Quaternion.Euler(angle.x, 0f, angle.y) * rest;
    }
}
