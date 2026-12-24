using UnityEngine;

/// <summary>
/// Repère du créateur de maps (départ du joueur, apparition de fruits) : visible en éditant, caché en jeu.
/// À poser à la racine du prefab : tout ce que l'objet affiche en dessous suit.
/// </summary>
public class MapMarker : MonoBehaviour
{
    // Pris une seule fois au départ : les fruits qui naissent plus tard sous un point d'apparition restent visibles.
    Renderer[] renderers;
    Light[] lights;
    Collider[] colliders;

    void Awake()
    {
        Show(false);
    }

    /// <summary>Affiche ou cache le repère. <see cref="MapBuilder"/> l'appelle dans le créateur.</summary>
    public void Show(bool visible)
    {
        if (renderers == null)
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            lights = GetComponentsInChildren<Light>(true);
            colliders = GetComponentsInChildren<Collider>(true);
        }

        foreach (Renderer r in renderers)
            r.enabled = visible;
        foreach (Light l in lights)
            l.enabled = visible;
        // En jeu, un repère ne doit arrêter ni le joueur ni les tirs.
        foreach (Collider c in colliders)
            c.enabled = visible;
    }
}
