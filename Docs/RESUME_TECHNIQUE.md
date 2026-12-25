# Pulp Riff : résumé technique

Document autonome : il suffit à comprendre le projet sans ouvrir le code, et peut être donné tel quel comme contexte à une autre personne ou à une IA. Les valeurs chiffrées viennent du code, des scènes et des assets au 25 décembre 2026 (version 0.1.0). Le pendant côté joueur est `RESUME_FONCTIONNEL.md`.

## 1. En bref

- **Le jeu** : FPS de rythme solo. Des fruits vivants attaquent le joueur dans une arène de concert ; chaque action (tir, dash, finisher, flammes, tronçonneuse) est jugée par rapport aux beats de la musique.
- **Titre** : Pulp Riff. Le projet et le dossier du joueur s'appellent encore `FruitFPSRythme`.
- **Moteur** : Unity 6000.4.10f1, URP 17.4, C#, environ 40 000 lignes dans `Assets/Scripts`, plus les outils dans `Assets/Editor`.
- **Plateforme** : Windows 64 bits. Joué au clavier et à la souris.
- **Particularité** : presque tout est généré par code : interface, effets, modèles du décor, bruitages, morceau de démo, musique du menu.
- **Langue** : code en anglais (noms de classes et de méthodes), commentaires et textes du jeu en français.
- **Contenu jouable** : 2 niveaux du projet, 1 map de démo, un créateur de maps complet, un générateur de maps aléatoires.

### Paquets utiles

| Paquet | Usage |
|---|---|
| `com.unity.inputsystem` 1.19.0 | Toutes les entrées (l'ancien `Input` n'est pas utilisé) |
| `com.unity.render-pipelines.universal` 17.4.0 | Rendu |
| `com.unity.ugui` 2.0.0 et TextMesh Pro | Interface |
| `com.unity.nuget.newtonsoft-json` 3.2.2 | Maps, options et scores en JSON |
| `com.unity.pipeline` 1.0.1 | Pilotage de l'éditeur en ligne de commande (tests) |

Cinemachine, ProBuilder, Timeline, Visual Scripting, AI Navigation et Test Framework sont aussi dans le manifeste. Il n'y a pas de tests automatiques dans le dépôt : les essais ont été faits avec des scripts externes.

## 2. Organisation du projet

```
Assets/
  Scenes/              MenuScene, GameplayScene, CreatorScene (dans cet ordre dans le build)
  Scripts/
    (racine)           PlayerController, WeaponSystem, GameStateManager, ScoreManager,
                       PlayerHealth, JumpPad, WallBoost, SpawnPoint, CameraShake
    Core/              Références, dossiers, entrées, options, session, JSON, bilan
    Rhythm/            Chef d'orchestre, beatmaps, lecture des .txt, cercles
    Player/            Actions longues, couteau, wall dash, mesure de vitesse
    Enemies/           Cerveau des fruits, directeur, explosions, morts, apparitions
    Level/             Chargement d'une partie, niveaux du projet
    Maps/              Format des maps, règles, stockage, construction, catalogue
    Music/             Bibliothèque, lecture des dossiers, vérification des fichiers audio
    Creator/           Créateur de maps (UI/, View/, Generation/)
    Menu/              Pages du menu principal
    UI/                Style, boîte à outils (Kit/), affichage en jeu (Hud/), écrans (Screens/)
    Fx/                Effets visuels
    World/             Arènes, ambiances, matériel de scène (Stage/)
    Audio/             Banque et lecteur de sons
  Editor/              ProjectSetup, TestBuild, Setup/, Musique/ (synthèse), Sons/ (synthèse)
  Resources/           GameAssets, Catalogue, Fruits, Sons, NeonTexteLueur
  ScriptableObjects/   Beatmaps (SongA, SongB) et Levels (Level_1, Level_2)
  Shaders/             PulpBlock, PulpFloor, PulpGlow, PulpSky, PulpLit.hlsl
  Prefabs/, Models/Pulp/, Materials/Pulp/, Sounds/
  StreamingAssets/Exemples/   morceau et map de démo, livrés avec le jeu
SUIVI.md               Liste de tout ce qui a été demandé et testé
Build/, Builds/        Versions compilées et fichiers itch.io, ignorés par git
```

Packs graphiques tiers : `Adventure_Character`, `DLS_Party_Characters`, `Low Poly AR Weapon Pack 1` et `Low Poly Trees & Nature Pack`.

## 3. Principes d'architecture

1. **Un seul chemin de chargement.** Les niveaux du projet (`LevelData`) sont convertis en `MapData`. Niveaux, démo et maps de joueurs passent tous par `LevelManager`, `MapBuilder` et les mêmes règles.
2. **Singletons de scène** via `Instance` : `RhythmManager`, `PlayerController`, `WeaponSystem`, `ScoreManager`, `SpeedMeter`, `HoldAction`, `KnifeThrower`, `GameStateManager`.
3. **Classes statiques pour l'état global** : `GameSession`, `GameSettings`, `GameInput`, `EnemyDirector`, `CreatorSession`. Leur état est remis à zéro par `RuntimeInitializeOnLoadMethod(SubsystemRegistration)`, donc le projet supporte l'entrée en mode Play sans rechargement de domaine.
4. **Auto-assemblage.** Les scripts compagnons s'ajoutent seuls : `PlayerController` ajoute `SpeedMeter`, `WallDash`, `HoldAction` et `KnifeThrower` ; `PlayerSplat` ajoute `PlayerHealth` ; `EnemyDirector` ajoute `FruitEnemy` aux prefabs. Les scènes sont donc presque vides.
5. **Références via `Resources/GameAssets.asset`** : tout ce qu'il cite entre dans le build. Il contient niveaux, catalogue, sons, 8 fruits, musique du menu et matériaux.
6. **Communication par événements** : `RhythmManager.BeatJudged`, `OnBeatReached` et `MissedTiming`, `FruitEnemy.Killed`, `ScoreManager.BonusEarned`, `EnemyDirector.ChainFinished`, `WeaponSystem.Fired`, `GameSettings.Changed`, `LevelManager.Started`, `PlayerHealth.Changed` et `Died`.
7. **Recyclage** : effets, taches de jus, textes, sources audio et lumières sont mis en réserve et plafonnés.
8. **Copie de travail** : pendant une partie, la `BeatmapData` est une instance créée à la volée ; les assets ne sont jamais modifiés.

## 4. Déroulement d'une partie

1. Le menu appelle `GameSession.Play(map)` (ou `Test(map)` depuis le créateur). `SceneChanger` charge `GameplayScene` derrière deux volets.
2. `LevelManager.Load` :
   - bloque les commandes (`GameInput.Blocked`) et crée le HUD ;
   - construit la map avec `MapBuilder.Build` ;
   - ajoute 4 points d'apparition de secours s'il n'y en a aucun ;
   - configure `EnemyDirector` ;
   - applique les règles au joueur (`ApplyRules`, `PlaceAt`) ;
   - cherche puis charge la musique avec `MusicLibrary` ; toute erreur affiche `LoadingErrorScreen` avec une phrase claire ;
   - fabrique la beatmap, crée le `GameStateManager` avec le score requis, puis appelle `RhythmManager.Load`.
3. Compte à rebours de 3 secondes, musique lancée avec `PlayScheduled`.
4. `GameStateManager` surveille la fin : mort, dernier beat plus délai, ou fin de la musique.
5. `EndGame` arrête le jugement, construit le `GameResult`, joue la scène de victoire ou de mort, fige le temps et ouvre `EndScreen`.
6. `GameSession.Leave` ramène à la liste des maps, ou au créateur après un test.

Dans l'éditeur, lancer directement `GameplayScene` charge le niveau 1. Les touches 1 et 2 changent de niveau (éditeur seulement).

## 5. Moteur de rythme (`Scripts/Rhythm`)

### Données

- `BeatmapData` (ScriptableObject) : titre, clip, fichier de labels, décalages, fenêtres Perfect et Good, liste de `BeatEvent`.
- `BeatEvent` : `time`, `action`, `duration` (0 pour une action brève), `EndTime`, `IsHold`.
- `BeatAction` : `Shoot`, `Dash`, `Finisher`, `Scream`, `Chainsaw`. Les deux dernières sont des actions longues.
- `BeatmapImporter` lit les labels exportés par Audacity.

### Format du `.txt`

Une ligne par beat, trois colonnes séparées par des tabulations : début, fin, label. Temps en secondes.

```
12.500000	12.500000	Shoot
16.000000	19.500000	Scream
```

- Synonymes acceptés : `Tir` ; `Cri` et `Flammes` pour Scream ; `Tronçonneuse`. La casse est ignorée.
- Tolérances : virgule décimale, espaces ou points-virgules si la ligne n'a pas de tabulation, BOM, lignes `\` d'Audacity.
- Action longue de moins de 0,25 s : durée remplacée par 1 s, avec un avertissement.
- Une ligne illisible est ignorée et expliquée ; elle ne bloque pas le reste.

### Horloge

L'horloge audio (`AudioSettings.dspTime`) avance par paliers d'environ 20 ms. `RhythmManager.UpdateClock` avance donc avec `Time.unscaledDeltaTime` et corrige doucement l'écart (12 % à chaque nouveau palier), avec recalage immédiat au-delà de 80 ms.

`GetSongTime()` = horloge − départ + `musicOffset` − latence audio réglée dans les options. Elle est négative pendant le compte à rebours.

### Jugement

| Méthode | Rôle |
|---|---|
| `TryHit(action)` | Compare au beat le plus proche qui attend cette action dans la fenêtre Good, et le consomme |
| `CheckTiming(out beat)` | Regarde si on est en rythme sur n'importe quel beat, sans le consommer. Sert au saut en l'air, au couteau, au wall dash, aux jump pads et aux wall boosts. Pendant un son long, toujours au moins Good |
| `TryGetHold` et `AddHeldTime` | Gèrent les actions longues |

- Chaque beat est jugé une seule fois : Perfect + Good + Miss = nombre de beats.
- Un beat dont la fenêtre Good est passée devient Miss.
- Une action longue est jugée à la fin du son : au moins 80 % tenu = Perfect, au moins 40 % = Good.
- Une action hors rythme ne consomme aucun beat et ne casse pas le combo ; à moins de 0,45 s d'un beat, `MissedTiming` indique « trop tôt » ou « trop tard ».
- `BeatPulse` vaut 1 sur le beat puis retombe à 0 (vitesse 3,5). Il est aussi envoyé aux shaders sous le nom `_BeatPulse`.

### Affichage

`BeatmapRenderer` choisit les cercles à montrer (6 au maximum, rayon de départ 300, anneau cible 46) et `BeatUI` les dessine, avec une couleur et une forme par action. `UIFeedback` affiche PERFECT, GOOD, MISS et les points.

## 6. Joueur

### `PlayerController`

Toutes les vitesses (course, chute, poussées, dash, finisher) sont additionnées puis appliquées en un seul `CharacterController.Move` par image, ce qui rend la détection du sol fiable.

| Réglage | Valeur |
|---|---|
| Course | 10 m/s dans l'inspecteur, remplacé par la map (11 par défaut) |
| Accélération | 130 m/s² au sol, 60 en l'air |
| Saut | 1 m et gravité 9,81 dans l'inspecteur ; maps créées : 1,8 m et 20 m/s² |
| Tolérances de saut | 0,12 s après avoir quitté le sol (coyote), 0,12 s avant de le toucher (buffer) |
| Saut en l'air | 2,6 m sur Good, 4,6 m sur Perfect, un par beat |
| Dash | 0,25 s à 30 m/s, ×1,25 sur Perfect, rayon balayé 1,3 m |
| Recharge du dash | 1,2 s hors rythme, 0,35 s sur Good, 0 sur Perfect |
| Finisher | portée 300 m, visée 22°, 110 m/s minimum, 0,35 s maximum |
| Finisher Perfect | projette les fruits dans un rayon de 9 m |
| Chute | −1 PV, retour au dernier endroit sûr, 1,5 s d'invulnérabilité |

- `beatIgnoresCooldown` : un dash sur un beat « Dash » part même pendant la recharge.
- Sauter pendant un dash garde 55 % de l'élan.
- `IsUntouchable` est vrai pendant un dash, un finisher, 0,25 s après un finisher et juste après une chute.
- API pour le décor : `Launch`, `LaunchHorizontal`, `Push`, `Carry`, `Hang`.

### Scripts compagnons

| Classe | Rôle et valeurs |
|---|---|
| `WeaponSystem` | Tir au rayon, portée 100 m. Aide à la visée : 0,35 m sur Good, 0,8 m sur Perfect, rien hors rythme. Les murs arrêtent les balles. Pas de munitions. Anime aussi l'arme |
| `KnifeThrower`, `ThrownKnife` | 62 m/s. Recharge 0,8 s, ou 0,35 s sur Perfect. Explosion de 6 m sur Good, 9 m sur Perfect. Explose en l'air après 1,6 s. Hors rythme : couteau simple qui se plante |
| `WallDash` | Portée 1,5 m (3 m pour un wall boost). Poussée 24, 32 ou 42 m/s selon le timing, recharge 0,7 s hors rythme. En rythme, il recharge aussi le dash |
| `HoldAction` | Flammes : 14 m, demi-angle 20°. Tronçonneuse : 5 m, demi-angle 55°, course ×1,4. Dégâts toutes les 0,08 s |
| `SpeedMeter` | Multiplicateur ×1 à ×3 : ×1 jusqu'à 2 m/s, ×3 à 34 m/s. Monte en 0,12 s, redescend en 1,4 s. La vitesse verticale compte pour 25 % |
| `PlayerSplat`, `PlayerHealth` | 1 PV par coup, 2 s d'immunité, 2,5 s de trêve ennemie, taches de jus à l'écran. 20 PV au maximum |
| `CameraRig` | Secousses, zooms, inclinaison et champ de vision. Décalages ajoutés juste avant le rendu puis retirés : la visée n'est jamais faussée |

## 7. Ennemis (`Scripts/Enemies`)

### `FruitEnemy`

Machine à états : `Spawning`, `Chasing`, `Windup`, `Attacking`, `Recovering`, `Dancing`, `Knocked`, `Rising`, `Dead`. Le profil est choisi d'après le nom du prefab (`ApplyAutoProfile`).

| Fruit | Type | Détail |
|---|---|---|
| Aubergine | Thrower | Projectile à 9 m/s |
| Avocat | Thrower | Noyau gros et lent, 7,5 m/s |
| Piment | Thrower | Boule de feu petite et rapide, 11 m/s |
| Cactus | Turret | Immobile, 3 épines en éventail, 10 m/s |
| Banane, carotte | Charger | Fonce à 13 m/s pendant 0,75 s au plus, puis étourdi 1,6 s |
| Citron | Hopper | Saute, onde de choc de 2,4 m |
| Melon | Hopper | Saute, onde de choc de 3 m |

- Annonce avant chaque attaque : environ 1 s (1,2 tourelle, 1,1 fonceur, 0,95 sauteur). Le fruit vise pendant les 70 premiers pour cent puis s'engage.
- Marche à 2,4 m/s, recharge de 2,5 à 4,5 s, pas d'attaque pendant 1,5 s après l'apparition.
- Un fruit qui touche le joueur danse 1,5 s, sans défense.
- Un fruit meurt en un coup.
- `KillCause` : `Shot`, `Dash`, `Finisher`, `Knife`, `KnifeExplosion`, `FruitExplosion`, `Bounce`, `Flames`, `Chainsaw`, `Fall`.

### `EnemyDirector`

Décide qui attaque et quand : 2 attaquants au maximum en même temps, environ 1,1 s entre deux attaques, trêve après chaque coup reçu. Il gère aussi le nombre de fruits, leur choix et la part d'explosifs, répartie régulièrement plutôt que tirée au sort.

### Explosions et rebonds

Réglages dans `Resources/Fruits.asset` (`FruitTuning`).

| Réglage | Valeur |
|---|---|
| Rayon mortel | 8 m, et fruits projetés jusqu'à 14,4 m |
| Mèche | 0,12 s, puis 0,14 s entre deux explosions d'une chaîne |
| Souffle sur les fruits | 17 m/s |
| Poussée du joueur | 13, jusqu'à 6 m, sans dégâts |
| Choc mortel | 16 m/s, ou 9 m/s pour un explosif |
| Rebond | 65 % rendu par un mur, 90 % transmis au fruit cogné |

- `ChainReaction` : chaque fruit explosif touché explose à son tour. Couleur et hauteur du son changent à chaque étape (gamme pentatonique).
- `ChainReaction.Scoring` : une chaîne commencée hors rythme ne rapporte rien.
- `FruitBounce` : fruit projeté, comportement de boule de billard.
- `FruitDeath`, `FruitRemains` : mort différente selon la cause (tranché, grillé, foudroyé, soufflé, écrasé).
- `FruitQuery` : ciblage et dégâts en sphère ou en cône ; détruit aussi les projectiles ennemis.
- `FruitSpace` : trouve une place libre pour apparaître ou se relever.
- `FruitSpawner` : rythme d'apparition commun à la map. S'il vaut 0, chaque `SpawnPoint` garde le sien.
- `EnemyProjectile` : lent, destructible d'un tir. Couche `Fruit` (numéro 6).
- `DangerWarning` : bords rouges, « ! » et flèche vers la menace.

## 8. Score et fin de partie

| Élément | Points de base |
|---|---|
| Beat Perfect | 100 |
| Beat Good | 50 |
| Fruit tué en rythme ou par une réaction valable | 25 |
| Action longue tenue | 100 par seconde (25 toutes les 0,25 s) |
| Bonus de groupe | 25 × (fruits − 1) |

Tout est multiplié par `SpeedMeter.Multiplier`, arrondi au dixième. Un tir hors rythme, un couteau simple et une chute ne rapportent rien (`GameStateManager.CountsInRhythm`).

**Score requis** (`MapRules`) : (100 × beats + 100 × secondes d'actions longues) × part de la difficulté, arrondi à 100 près (à 50 près sous 1 000). Parts : Facile 0,55, Normal 0,9, Difficile 1,2, Enfer 1,5. Il peut aussi être fixé à la main.

**Préréglages de difficulté**

| | Facile | Normal | Difficile | Enfer |
|---|---|---|---|---|
| PV | 8 | 5 | 4 | 3 |
| Perfect (±) | 0,16 s | 0,12 s | 0,09 s | 0,07 s |
| Good (±) | 0,30 s | 0,22 s | 0,17 s | 0,13 s |
| Fruits en même temps | 6 | 8 | 10 | 13 |
| Secondes entre fruits | 2 | 1,5 | 1,1 | 0,8 |
| Part d'explosifs | 20 % | 15 % | 15 % | 20 % |

**Note** (`GameResult`) : précision = (Perfect + Good ÷ 2) ÷ beats. S à partir de 93 %, A 80 %, B 62 %, C 40 %, sinon D.

**Records** (`BestScores`) : `scores.json`, une entrée par identifiant de map. Pas enregistrés pour un test du créateur ni en cas de mort. Une map finie sans atteindre l'objectif enregistre quand même son score.

## 9. Maps

### `MapData` (fichier `.json`)

Clés en français, vecteurs sur une ligne, couleurs en `#RRGGBB`.

| Clé | Contenu |
|---|---|
| `version`, `id`, `nom` | Version 1, identifiant stable, nom |
| `musique` | `projet/<beatmap>` ou `dossier/<sous-dossier>` |
| `decalageAudioMs`, `difficulte` | Décalage des beats ; `facile`, `normal`, `difficile`, `enfer` |
| `arene` | `forme` (`carre`, `rond`, `hexagone`, `couloir`, `croix`, `iles`, `projet`), `taille` (20 à 200), `hauteurMurs` (0 à 40) |
| `ambiance` | Préréglage, couleurs du ciel, sol, murs, néons, lumière, brouillard |
| `fruits` | `types`, `total` (0 = sans limite), `enMemeTemps`, `secondesEntreDeux`, `partExplosifs` |
| `regles` | Score, PV, fenêtres, vitesse, gravité, saut, `fin` (`dernierBeat` ou `finDeLaMusique`), délai |
| `objets` | Liste : `type`, `position`, `rotation`, `taille`, `couleur`, `reglages` |

Pour la vitesse, la gravité et le saut, 0 veut dire « garder la valeur de l'inspecteur ». `MapRules.Repair` corrige les valeurs absurdes d'un fichier modifié à la main.

### Classes

| Classe | Rôle |
|---|---|
| `MapStorage` | Lit, enregistre, duplique ; la suppression déplace dans `Corbeille` |
| `MapBuilder` | Construit la map, pour le jeu comme pour le créateur. `BuiltMap` garde le résultat |
| `ObjectCatalog`, `CatalogEntry` | 57 objets posables, dans `Resources/Catalogue.asset` |
| `IMapConfigurable`, `ObjectSetting` | Réglages propres à un objet (force d'un jump pad...) |
| `ArenaBuilder`, `ArenaShapes` | Sol, murs et collisions des arènes générées |
| `AmbiencePresets`, `MapLook` | 9 ambiances ; copies des matériaux, partagées par map |

### Objets interactifs

- `JumpPad` : force réglable de 8 à 45, ×1,25 en rythme. Hauteur = force² ÷ (2 × gravité).
- `WallBoost` : force de 20 à 140, durée de 0,2 à 2 s, +20 % en rythme, déclenché par la touche F.
- `SpeedFloor` : 12 à 60 m/s ; l'élan est gardé en sortant.
- Jump pads, wall boosts et sols accélérateurs agissent aussi sur les fruits.

### Niveaux fournis

| Map | Musique | Beats | Fenêtres | Score requis |
|---|---|---|---|---|
| Niveau 1 | Enter Sandman | 300 (233 tirs, 41 dashs, 26 finishers) | ±0,15 / ±0,25 s | 27 000 |
| Niveau 2 | Back In Black | 41 (30 tirs, 8 dashs, 3 finishers) | ±0,25 / ±0,40 s | 3 700 |
| Démo | Pulp Riff (démo) | 143 (113 tirs, 19 dashs, 7 finishers, 2 flammes, 2 tronçonneuses) | ±0,12 / ±0,22 s | 14 000 |

Les niveaux 1 et 2 ont 5 PV, 8 fruits maximum et 12 % d'explosifs. La démo a une arène carrée de 100 m, 10 fruits et 35 % d'explosifs.

## 10. Musiques (`Scripts/Music`)

- `MusicLibrary` réunit les musiques du projet et les sous-dossiers du joueur. Chargement en 60 s maximum, 2 clips gardés en mémoire.
- `SongFolderReader` lit un sous-dossier et remplit `errors` et `warnings` sans jamais lever d'exception. Formats `.mp3`, `.ogg`, `.wav` ; 500 Mo maximum pour l'audio, 5 Mo pour le texte.
- `AudioFileProbe` vérifie le vrai format et la durée sans charger le fichier.
- `PlayerFolder` crée les dossiers, le `LISEZ-MOI.txt` et copie les exemples.

### Dossier du joueur

```
Documents/FruitFPSRythme/
  Musiques/<Nom du morceau>/   un fichier audio et un .txt
  Maps/*.json                  une map par fichier, plus Corbeille/
  options.json
  scores.json
```

Commun à l'éditeur et au build. Si Windows refuse l'écriture, le jeu se rabat sur `Application.persistentDataPath` et le menu le signale. Options, maps et scores illisibles sont tolérés ; un fichier de scores abîmé est mis de côté dans une copie.

## 11. Créateur de maps (`Scripts/Creator`)

Séparation stricte en trois :

- **`CreatorSession`** (statique) : map en cours, sélection, outil, historique de 100 étapes. Toute modification passe par `Change(label, action)`, qui permet d'annuler ; deux changements identiques à moins de 0,8 s sont fusionnés. Survit au passage en test.
- **`CreatorView`** : vue 3D, à travers `View/` (caméra, pose, poignées, sélection, raccourcis, repères). Ne connaît pas l'interface.
- **`CreatorUI`** : barre du haut, palette à gauche, onglets à droite (Map, Fruits, Règles, Objet). Ne connaît pas la vue 3D.

`ThumbnailStudio` photographie lui-même chaque objet du catalogue, sur fond noir puis blanc pour en déduire la transparence.

### « Surprends-moi »

`RandomMapGenerator` invente une map à partir d'une graine : la même graine donne la même map.

1. Un thème parmi 9 : Concert, Forêt électrique, Forêt gelée, Skatepark, Usine à jus, Archipel, Stade, Temple du riff, Station orbitale.
2. Une arène, puis dans l'ordre : départ, scène, circuit de sols accélérateurs, centre, structures en symétrie, apparitions, décor.
3. 18 structures (`MapStructures`) : tour, ruelle, pont, cuves, gradins, dalles, piliers, porte, bosse, perchoir, bosquet, abri, muraille, piles, marches, statue, autel, flipper.
4. Parfois un défi : Poudrière, Gravité lunaire, Pied au plancher, La horde, Une seule espèce.
5. `MapPlan` refuse un ensemble qui ne tient pas, et `MapChecker` relit tout : départ dégagé, apparitions valides et reliées, plateformes atteignables, pas de couloir trop étroit.

## 12. Interface (`Scripts/UI` et `Scripts/Menu`)

- `NeonStyle` : palette et polices. `NeonUI` : une fonction par élément. `UiLayout` : mise en page enchaînable, par exemple `NeonUI.Button(ligne, "Jouer", Play).Width(300).Tip("...")`.
- `Kit/` : boutons, curseurs, listes, onglets, champs, couleurs, fenêtres, messages, info-bulles. Tout dérive de `NeonWidget`, `NeonRow` ou `NeonGraphic`.
- `UiScreen` : base d'un écran, ouvert par `UiScreen.Open<T>()` et empilable. `UiRunner` gère Échap et Entrée.
- `NeonGraphic` et `NeonPen` : dessin vectoriel du HUD. `NeonIcons` et `NeonSprites` : images générées.
- `GameHud` assemble : score et multiplicateur, objectif, bonus, combo, viseur, jauge de vitesse, PV, barre d'actions, progression du morceau, compte à rebours.
- Menu : `HomeScreen`, `PlayScreen`, `CreationScreen`, `NewMapScreen`, `MusicScreen`. Derrière, `MenuStage` est une vraie map et `MenuAudio` fournit le beat.
- Écrans : options, touches, mesure de latence, pause, fin, erreur de chargement.

## 13. Effets et son

- **`Fx`** : une ligne depuis n'importe où (`Lightning`, `Explosion`, `Ring`, `Sparks`, `Tracer`, `MuzzleFlash`, `Flash`, `WorldText`, `Shake`, `Punch`, `Tilt`, `ScreenFlash`, `SpeedLines`, `HitStop`). `FxRunner` et `GlowBrush` dessinent les effets lumineux dans un seul maillage. 6 lumières au maximum (`LightPool`).
- **`JuiceFx`** : gouttes, morceaux et taches de jus, 120 taches au maximum.
- **Shaders** : `PulpBlock` (arêtes néon et motifs), `PulpFloor` (grille), `PulpGlow` (lumière additive), `PulpSky` (ciel).
- **`Sfx`** : `Sfx.Play(SoundId.X)`, `PlayAt`, `PlayLoop`, `StopLoop`. Les clips sont dans `Resources/Sons.asset` ; pour en changer un, glisser un autre clip dans sa case. Nouvel identifiant : toujours à la fin de l'enum `SoundId`.

## 14. Génération hors jeu (`Assets/Editor`)

- `Musique/` : moteur audio en C# pur (cordes Karplus-Strong, batterie, synthés, réverbération, mixage en LUFS). Il produit « Pulp Riff » (mi mineur, 150 à la noire) et ses beats, ainsi que la boucle du menu (100 à la noire, 16 mesures).
- `Sons/` : synthèse de tous les bruitages de `Assets/Sounds/Generes`.
- `Setup/` : matériaux, modèles, prefabs, catalogue et scènes. Relançable, ne remplace pas ce qui a été réglé à la main.

| Menu Unity « Pulp Riff » | Effet |
|---|---|
| Tout préparer | Régénère ce qui manque |
| Générer la musique, Générer les sons | Relance la synthèse |
| Refaire les prefabs du décor | Reconstruit les objets |
| Construire la version test (sans les musiques du commerce) | Voir ci-dessous |

**Version test** (`TestBuild.cs`) : retire les niveaux de `GameAssets` le temps du build, vérifie que ni les musiques ni les niveaux ne sont dans le résultat, ajoute un `LISEZ-MOI.txt`, crée `Builds/PulpRiff-<version>-test.zip`, puis remet le projet en état. Le numéro vient de `bundleVersion` et s'affiche dans le menu.

## 15. Étendre le jeu

| But | Marche à suivre |
|---|---|
| Ajouter un objet à la palette | Clic droit sur le prefab, « Pulp Riff - Ajouter au catalogue », ou une entrée dans `Catalogue.asset` |
| Ajouter un fruit | Entrée dans `GameAssets.fruits`, puis son profil dans `FruitEnemy.ApplyAutoProfile` et ses mesures dans `FruitAnatomy` |
| Ajouter une action de beat | `BeatAction`, `BeatActions`, `BeatmapImporter.Labels`, couleur dans `GameSettings`, dessin dans `BeatUI` et `ActionIcons`, puis `TryHit` là où elle se joue |
| Ajouter une ambiance | Une entrée dans `AmbiencePresets` |
| Ajouter une structure ou un thème | Une fonction dans `MapStructures`, une entrée dans `MapThemes` |
| Ajouter un réglage d'objet | Implémenter `IMapConfigurable` |
| Ajouter une option | Champ dans `SettingsData`, commande dans `OptionsPanel` |
| Ajouter une phrase | `MenuTexts` |

## 16. Pièges connus

- Après un build, Unity modifie seul des fichiers de `Assets/Settings`, `ProjectSettings` et la police de secours TextMesh Pro : à restaurer, pas à committer.
- `Assets/_Recovery` a été créé par Unity après un plantage. Il n'est pas dans git.
- `SongB..txt` (deux points) est un ancien fichier de beats, différent de `SongB.txt` utilisé par le niveau 2.
- Une valeur changée dans le code ne change rien si la scène ou l'asset en contient déjà une : modifier l'inspecteur.
- Le nom de studio est encore `DefaultCompany`. Le changer déplace le dossier `persistentDataPath` et le journal du jeu.
- Les deux musiques du commerce sont dans le dépôt et dans le build complet. Elles ne doivent pas être distribuées : utiliser la version test.

## 17. État et historique

- Branche `pulp-riff`, issue de `main`, poussée sur GitHub et pas encore fusionnée.
- Grandes étapes : gameplay complet, menus et démo, créateur de maps, corrections, version test.
- Testé en jeu : les 14 points de gameplay, les deux niveaux, le créateur, le build Windows. Détail dans `SUIVI.md`.
- Pas validé par un test : la qualité sonore à l'oreille et l'équilibrage ressenti par de vrais joueurs.
- **Robots joueurs** : scripts C# hors du jeu qui envoient de vrais événements clavier et souris. L'un vise la partie parfaite (143 Perfect), l'autre joue comme un humain et utilise le décor (137 Perfect, 6 Good). Copies locales dans `Builds/robots`, hors git.

### Idées pour plus tard (rien n'est commencé)

- Générateur de beats : analyser une musique et créer le `.txt` tout seul.
- Mode démo : regarder un robot jouer, avec un niveau réglable.
- Vérification automatique : le robot teste si une map est faisable.
- Map complète depuis un MP3 : beats générés, arène « Surprends-moi », vérification par le robot.
- Fantôme : rejouer contre sa meilleure partie.
- Boss de fin : une pastèque géante qui attaque en rythme et ne prend des dégâts que sur les Perfect.
- Décor vivant : plateformes et murs qui bougent avec la musique.
- Map du jour : la même map aléatoire pour tout le monde, chaque jour.
- Mutateurs : gravité lunaire, tout explosif, vitesse ×1,5, un seul PV.
- Ralenti final : le dernier fruit explose au ralenti.
- Partage en un fichier : map et beats ensemble, sans la musique.
