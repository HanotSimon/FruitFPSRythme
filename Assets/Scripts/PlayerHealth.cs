using System;
using UnityEngine;

/// <summary>
/// Points de vie du joueur. Ajouté automatiquement sur le joueur par <see cref="PlayerSplat"/> : aucune configuration
/// de scène nécessaire. Les dégâts passent par <see cref="TakeDamage"/> (appelé quand un ennemi touche le joueur),
/// et <see cref="HealthBar"/> les affiche en bas à gauche de l'écran.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    /// <summary>Le plus grand nombre de PV qu'une map peut donner.</summary>
    public const int Limit = 20;

    [SerializeField] private int maxHealth = 5;

    public int Current { get; private set; }
    public int Max => maxHealth;
    public bool IsDead => Current <= 0;

    /// <summary>Déclenché à chaque changement de PV (valeur actuelle, maximum).</summary>
    public event Action<int, int> Changed;
    public event Action Died;

    HealthBar bar;

    void Awake()
    {
        Current = maxHealth;
    }

    void Start()
    {
        Refresh();
    }

    void OnDestroy()
    {
        if (bar != null)
            Destroy(bar.transform.parent.gameObject);
    }

    /// <summary>Retire des PV. Renvoie true si le joueur meurt de ce coup.</summary>
    public bool TakeDamage(int amount = 1)
    {
        if (IsDead)
            return false;

        Current = Mathf.Max(0, Current - amount);
        Refresh();

        if (IsDead)
        {
            Died?.Invoke();
            return true;
        }

        return false;
    }

    /// <summary>Fixe le nombre de PV de la map et remet le joueur en pleine forme. À appeler au début de la partie.</summary>
    public void SetMax(int max)
    {
        maxHealth = Mathf.Clamp(max, 1, Limit);
        Current = maxHealth;
        Refresh();
    }

    void Refresh()
    {
        if (bar == null)
            bar = HealthBar.Create(GameHud.Create().Info);

        bar.Show(Current, maxHealth);
        Changed?.Invoke(Current, maxHealth);
    }
}
