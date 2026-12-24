using UnityEngine;

/// <summary>
/// Tous les réglages des explosions, des rebonds et des apparitions de fruits, au même endroit
/// (Assets/Resources/Fruits.asset). Les fruits reçoivent leur cerveau en jeu : on ne peut pas régler ça sur leurs prefabs.
/// </summary>
[CreateAssetMenu(menuName = "Pulp Riff/Réglages des fruits")]
public class FruitTuning : ScriptableObject
{
    static FruitTuning instance;

    public static FruitTuning Instance
    {
        get
        {
            if (instance == null)
                instance = Resources.Load<FruitTuning>("Fruits");
            if (instance == null)
                instance = CreateInstance<FruitTuning>();       // pas encore d'asset : valeurs par défaut
            return instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    [Header("Fruits explosifs")]
    [Tooltip("Rayon mortel de l'explosion, en mètres.")]
    public float blastRadius = 8f;
    [Tooltip("Au-delà du rayon mortel et jusqu'à ce multiple, les fruits sont projetés.")]
    public float knockRadiusFactor = 1.8f;
    [Tooltip("Entre la mort du fruit et son explosion, en secondes : il gonfle.")]
    public float fuseTime = 0.12f;
    [Tooltip("Décalage entre deux explosions d'une chaîne. Plus long = plus lisible.")]
    public float chainDelay = 0.14f;
    [Tooltip("Vitesse des fruits projetés par le souffle, en m/s.")]
    public float blastKnockSpeed = 17f;
    [Tooltip("Points par fruit au-delà du premier.")]
    public int chainBonusPerFruit = 25;

    [Header("Saut sur l'explosion")]
    [Tooltip("Force de la poussée donnée au joueur (0 = aucune). L'explosion ne le blesse jamais.")]
    public float playerPush = 13f;
    [Tooltip("Distance jusqu'à laquelle le joueur est poussé, en mètres.")]
    public float playerPushRadius = 6f;

    [Header("Fruits projetés")]
    [Tooltip("Choc (m/s) à partir duquel un fruit éclate contre un mur ou un autre fruit.")]
    public float breakSpeed = 16f;
    [Tooltip("Choc (m/s) à partir duquel un fruit explosif explose.")]
    public float explosiveBreakSpeed = 9f;
    [Tooltip("Part de la vitesse rendue par un mur (0 = il s'arrête net, 1 = rebond parfait).")]
    [Range(0f, 1f)] public float bounciness = 0.65f;
    [Tooltip("Part de l'élan transmise au fruit cogné (1 = comme au billard).")]
    [Range(0f, 1f)] public float momentumTransfer = 0.9f;
    [Tooltip("Gravité ajoutée pendant le vol, en m/s². Plus haut = moins « ballon ».")]
    public float extraGravity = 7f;
    [Tooltip("Durée pour se relever, en secondes.")]
    public float standUpTime = 0.5f;

    [Header("Apparitions")]
    [Tooltip("Hauteur d'où tombent les fruits qui arrivent, en mètres (moins s'il y a un plafond).")]
    public float dropHeight = 9f;
    [Tooltip("Un fruit évite d'apparaître plus près du joueur que ça.")]
    public float minPlayerDistance = 9f;

    [Header("Danse")]
    [Tooltip("Balancement des fruits sur les beats, en degrés (0 = aucun).")]
    public float danceLean = 7f;
    [Tooltip("Petit bond sur les beats, en mètres.")]
    public float danceHop = 0.35f;
}
