using UnityEngine;

/// <summary>
/// Tout ce que le joueur peut abattre (ennemis, projectiles ennemis...).
/// Appelé par WeaponSystem et par le Finisher du PlayerController.
/// </summary>
public interface IShootable
{
    void OnShot(Vector3 point, Vector3 direction);
}
