using UnityEngine;
using System.Collections;

/// <summary>
/// Secousse de caméra, à lancer en coroutine. Elle passe par <see cref="CameraRig"/>, comme toutes les autres :
/// plusieurs secousses en même temps se mélangent au lieu de se battre pour la position de la caméra.
/// </summary>
public class CameraShake : MonoBehaviour
{
    const float FullMagnitude = 0.2f;       // amplitude (m) qui correspond à une secousse maximale

    void Awake()
    {
        // Le composant peut aussi être posé à la main sur la caméra, pour régler ses valeurs dans l'inspecteur.
        if (GetComponent<CameraRig>() == null)
            gameObject.AddComponent<CameraRig>();
    }

    /// <param name="duration">Secondes.</param>
    /// <param name="magnitude">Amplitude, en mètres (0,06 = léger, 0,2 = énorme).</param>
    public IEnumerator Shake(float duration, float magnitude)
    {
        Fx.Shake(Mathf.Sqrt(Mathf.Clamp01(magnitude / FullMagnitude)), duration);
        yield return new WaitForSeconds(duration);
    }
}
