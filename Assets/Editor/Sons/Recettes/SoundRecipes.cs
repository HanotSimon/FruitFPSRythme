using System;

/// <summary>
/// Une recette par son du jeu. Chaque recette empile des couches : attaque (clic, claque), corps (grave, guitare),
/// puis petite queue (réverbération, gouttes, braises).
///
/// Pour en modifier une : change les nombres, puis menu « Pulp Riff > Générer les sons ».
/// Pour utiliser un vrai enregistrement à la place : glisse-le dans Assets/Resources/Sons.asset.
/// </summary>
public static partial class SoundRecipes
{
    public class Recipe
    {
        /// <summary>Nom du son dans le jeu (SoundId) et du fichier .wav.</summary>
        public string name;
        /// <summary>Nombre de versions : le jeu en tire une au hasard, pour ne jamais lasser.</summary>
        public int variants;
        /// <summary>Boucle : la fin doit s'enchaîner parfaitement sur le début.</summary>
        public bool loop;
        /// <summary>Fabrique une version (0, 1, 2...).</summary>
        public Func<int, SynthSound> make;
    }

    static Recipe One(string name, int variants, Func<int, SynthSound> make)
    {
        return new Recipe { name = name, variants = variants, make = make };
    }

    static Recipe Loop(string name, Func<int, SynthSound> make)
    {
        return new Recipe { name = name, variants = 1, loop = true, make = make };
    }

    // ShootOff et KillGood n'y sont pas : ce sont les sons d'origine de Simon (failsound et killsound).
    public static readonly Recipe[] All =
    {
        One("ShootGood", 4, ShootGood),
        One("ShootPerfect", 4, ShootPerfect),
        One("KillPerfect", 4, KillPerfect),

        One("DashOff", 3, DashOff),
        One("DashGood", 3, DashGood),
        One("DashPerfect", 3, DashPerfect),
        One("DashReady", 1, DashReady),

        One("FinisherStart", 2, FinisherStart),
        One("FinisherGood", 2, FinisherGood),
        One("FinisherPerfect", 2, FinisherPerfect),

        One("Jump", 3, Jump),
        One("AirJumpGood", 2, AirJumpGood),
        One("AirJumpPerfect", 3, AirJumpPerfect),
        One("Land", 3, Land),
        One("JumpPad", 2, JumpPad),
        One("SpeedFloor", 2, SpeedFloor),
        One("WallDashOff", 2, WallDashOff),
        One("WallDashGood", 2, WallDashGood),
        One("WallDashPerfect", 2, WallDashPerfect),
        One("WallBoost", 1, WallBoost),

        One("KnifeThrow", 3, KnifeThrow),
        One("KnifeHit", 3, KnifeHit),
        One("KnifeStick", 3, KnifeStick),
        One("KnifeExplodeGood", 2, KnifeExplodeGood),
        One("KnifeExplodePerfect", 2, KnifeExplodePerfect),

        One("Explosion", 3, Explosion),
        One("ChainExplosion", 3, ChainExplosion),
        One("Bounce", 3, Bounce),

        One("ScreamStart", 1, ScreamStart),
        Loop("ScreamLoop", ScreamLoop),
        One("ScreamEnd", 1, ScreamEnd),
        One("ChainsawStart", 1, ChainsawStart),
        Loop("ChainsawLoop", ChainsawLoop),
        One("ChainsawEnd", 1, ChainsawEnd),
        One("HoldPerfect", 1, HoldPerfect),

        One("BeatMiss", 3, BeatMiss),
        One("Refused", 2, Refused),
        One("ComboUp", 1, ComboUp),
        One("MultiplierUp", 1, MultiplierUp),
        One("CountTick", 1, CountTick),
        One("CountGo", 1, CountGo),
        One("Hurt", 3, Hurt),
        One("Death", 1, Death),
        One("Victory", 1, Victory),
        One("Defeat", 1, Defeat),
        One("ScoreTick", 1, ScoreTick),

        One("UiHover", 2, UiHover),
        One("UiClick", 2, UiClick),
        One("UiBack", 1, UiBack),
        One("UiOpen", 1, UiOpen),
        One("UiError", 1, UiError),

        One("CreatorPlace", 4, CreatorPlace),
        One("CreatorDelete", 2, CreatorDelete),
        One("CreatorMove", 2, CreatorMove),
        One("CreatorUndo", 1, CreatorUndo),
        One("CreatorSurprise", 1, CreatorSurprise),
    };
}
