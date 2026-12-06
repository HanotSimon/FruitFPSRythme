using UnityEngine;
using System.Collections;

public class CameraShake : MonoBehaviour
{
    private Vector3 restPosition;

    void Awake()
    {
        // Position de repos mémorisée une fois : plusieurs secousses qui se chevauchent
        // ne peuvent plus décaler la caméra de façon permanente.
        restPosition = transform.localPosition;
    }

    public IEnumerator Shake(float duration, float magnitude)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;

            transform.localPosition = restPosition + new Vector3(x, y, 0);

            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.localPosition = restPosition;
    }
}
