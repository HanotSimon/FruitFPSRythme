# Pulp Riff : résumé fonctionnel

Document autonome : tout ce que le jeu propose et comment on y joue, sans parler de code. Peut être réutilisé tel quel comme contexte (page de jeu, présentation, suite du développement, échange avec une IA). État au 25 décembre 2026, version 0.1.0. Le pendant côté code est `RESUME_TECHNIQUE.md`.

## 1. Le jeu en bref

**Pulp Riff est un FPS de rythme dans une ambiance de concert metal au néon, où l'on massacre des fruits vivants en suivant la musique.**

- Solo, PC Windows, clavier et souris, textes en français.
- Chaque action se joue sur un beat : plus on est précis, plus on marque.
- Plus on va vite, plus les points sont multipliés, jusqu'à ×3.
- On peut créer ses propres maps, avec ses propres musiques.
- Ton : humour, jus partout, fruits éclatés.

**But d'une partie** : survivre jusqu'à la fin du morceau et atteindre le score demandé.

## 2. Commandes

| Action | Touche de départ |
|---|---|
| Se déplacer | ZQSD (ou WASD), ou les flèches |
| Regarder | Souris |
| Sauter, sauter en l'air | Espace |
| Tirer | Clic gauche |
| Dash | Maj gauche |
| Finisher éclair | E |
| Flammes, tronçonneuse | R, à maintenir |
| Lancer un couteau | Clic droit |
| Wall dash, wall boost | F |
| Pause | Échap |

Toutes les touches se changent dans les options, sauf Échap. Les touches de déplacement suivent leur place sur le clavier : ZQSD sur un AZERTY et WASD sur un QWERTY, sans réglage.

## 3. Le rythme

### Les cercles

Des cercles se referment sur le viseur. Il faut agir quand le cercle touche l'anneau blanc. Chaque action a sa couleur et sa forme :

| Beat | Couleur | Forme |
|---|---|---|
| Tir | Rose | Anneau plein |
| Dash | Bleu | Deux arcs fléchés, à gauche et à droite |
| Finisher | Or | Double anneau à pointes d'éclair |
| Scream (flammes) | Orange | Bande épaisse, large comme le son est long |
| Tronçonneuse | Vert | Bande épaisse, large comme le son est long |

Les couleurs se changent dans les options.

### Perfect, Good, Miss

| Résultat | Quand | Effet |
|---|---|---|
| **Perfect** | Très près du beat | 100 points de base et la meilleure version de l'action |
| **Good** | Un peu à côté | 50 points de base |
| **Miss** | Beat laissé passer | 0 point, combo brisé |

- La marge dépend de la map. En Normal : ±0,12 s pour un Perfect, ±0,22 s pour un Good.
- Une zone de tolérance colorée (or pour Perfect, menthe pour Good) aide à viser ; elle peut être masquée.
- Agir au mauvais moment ne fait pas perdre de beat et ne casse pas le combo. Le jeu indique si c'était trop tôt ou trop tard.
- Un beat réussi compte même si aucun fruit n'est touché.

### Deux familles d'actions

- **Actions demandées par la musique** : tir, dash, finisher, flammes et tronçonneuse. Elles répondent à un beat précis.
- **Actions de style** : saut en l'air, couteau, wall dash et wall boost. Elles profitent de n'importe quel beat, sans l'utiliser. Les jump pads aussi envoient plus haut en rythme.

## 4. Armes et capacités

### Fusil
- Munitions illimitées, portée de 100 m, un fruit meurt en une balle.
- En rythme, une aide à la visée élargit la balle, encore plus sur un Perfect.
- Hors rythme, le tir tue quand même mais ne rapporte rien et sonne creux.
- Les murs arrêtent les balles. On peut détruire les projectiles ennemis en vol.

### Dash
- Ruée très rapide dans la direction choisie, qui rend intouchable.
- En rythme, il tranche tous les fruits traversés. Hors rythme, il les bouscule seulement.
- Toujours disponible, avec une recharge : 1,2 s hors rythme, 0,35 s sur un Good, aucune sur un Perfect.
- Sauter pendant un dash garde l'élan : c'est la façon la plus rapide de traverser l'arène.

### Finisher éclair
- Se transforme en éclair, fonce sur le fruit visé et le tue à l'arrivée, presque quelle que soit la distance.
- Rend intouchable et rebondit après le coup, pour enchaîner en l'air.
- Sur un Perfect, une onde projette les fruits autour.
- Ne marche qu'en rythme. Sans cible, il fait un bond en avant de 12 m.

### Scream : les flammes
- Sur un long son, on maintient R : le personnage crache du feu à 14 m devant lui.
- On garde le fusil en main.

### Tronçonneuse
- Sur un long son, on maintient R : elle découpe tout à 5 m, dans un cône large.
- On court 40 % plus vite.

Pour ces deux actions, tenir au moins 80 % du son donne un Perfect, au moins 40 % un Good. Elles rapportent aussi 100 points par seconde tenue.

### Couteau
- Hors rythme : couteau simple, qui tue le fruit touché ou se plante dans le décor.
- En rythme : il explose et tue tout autour, à 6 m sur un Good et 9 m sur un Perfect.
- Recharge de 0,8 s, ou 0,35 s sur un Perfect.

### Sauts et murs
- **Saut en l'air** : en rythme, on ressaute en plein vol, une fois par beat. +2,6 m sur un Good, +4,6 m sur un Perfect.
- **Wall dash** : près d'un mur, F propulse le long du mur ou loin de lui, plus fort en rythme. En rythme, il recharge aussi le dash.

## 5. Le décor qui aide

| Élément | Effet |
|---|---|
| Jump pad | Envoie en l'air, 25 % plus fort en rythme |
| Tambour | Jump pad géant, encore plus haut |
| Wall boost | Panneau sur un mur : F propulse très loin, plus fort en rythme |
| Sol accélérateur | Emporte dans le sens de ses flèches ; l'élan est gardé en sortant |
| Rampe, tremplin, escalier | Pour prendre de la hauteur |
| Vide | Dans une arène sans murs, tomber coûte 1 PV et ramène au dernier endroit sûr |

Les jump pads, wall boosts et sols accélérateurs agissent aussi sur les fruits.

## 6. Les ennemis

| Fruit | Comportement |
|---|---|
| Aubergine | Garde ses distances et lance des projectiles |
| Avocat | Crache son noyau, gros et lent |
| Piment | Lance des boules de feu, petites et rapides |
| Cactus | Tourelle immobile, trois épines en éventail |
| Banane, carotte | Foncent en ligne droite, puis restent étourdies |
| Citron | Saute et écrase une zone |
| Melon | Comme le citron, avec une zone plus grande |

### Un combat juste
- Toute attaque est annoncée environ une seconde avant : orbe qui grossit, couloir ou cercle rouge au sol.
- Deux fruits au maximum attaquent en même temps.
- Bords rouges, « ! » et flèche préviennent quand on est dans la zone d'une charge ou d'un saut.
- Sauter suffit pour éviter l'onde de choc d'un citron ou d'un melon.
- Un fruit qui touche le joueur fait une danse de victoire, sans défense.
- Les fruits dansent sur les beats.

### Fruits explosifs
- Reconnaissables à leur lueur rouge, leur mèche et le cercle à leurs pieds, qui battent plus vite quand on s'approche.
- Leur explosion tue les fruits à 8 m et projette ceux qui sont un peu plus loin.
- Un explosif touché explose à son tour : **réaction en chaîne**, avec un son de plus en plus aigu.
- L'explosion ne blesse jamais le joueur : tout près, elle le propulse.

### Boules de billard
Un fruit projeté rebondit sur les murs et transmet son élan aux autres. Si le choc est assez fort, il éclate.

## 7. Vie et défaite

- 5 PV en Normal ; chaque coup en enlève 1. Il n'y a pas de soin pendant la partie.
- Après un coup : 2 secondes d'immunité, des taches de jus à l'écran et une courte trêve des ennemis.
- On est intouchable pendant un dash et un finisher.

| Fin | Condition |
|---|---|
| **Victoire** | La map est finie et le score demandé est atteint |
| **Score insuffisant** | La map est finie, mais le score est trop bas |
| **Game over** | Plus de PV |

## 8. Le score

### Points de base

| Source | Points |
|---|---|
| Beat Perfect | 100 |
| Beat Good | 50 |
| Fruit éclaté en rythme ou par une réaction | 25 |
| Flammes ou tronçonneuse tenue | 100 par seconde |
| Plusieurs fruits d'un coup | 25 par fruit au-delà du premier |

### Multiplicateur de vitesse
Tous les points sont multipliés selon la vitesse : **×1 à l'arrêt, jusqu'à ×3 à fond**. Il monte vite et redescend doucement : un dash ou un jump pad profite aussi aux beats qui suivent. Rebondir sur place rapporte peu.

*Exemple : un Perfect à ×2 qui tue un fruit rapporte 200 + 50, soit 250 points.*

### Bonus de style

| Nom | Comment |
|---|---|
| BROCHETTE | Plusieurs fruits tranchés dans un dash |
| SALADE DE FRUITS | Plusieurs fruits dans l'explosion d'un couteau |
| RÉACTION EN CHAÎNE | Plusieurs fruits dans une réaction |
| FRUITS FLAMBÉS | Plusieurs fruits brûlés pendant un Scream |
| JUS PRESSÉ | Plusieurs fruits découpés à la tronçonneuse |

### Combo
Le combo compte les beats réussis d'affilée. Il ne multiplie pas les points ; il se fête et se casse au premier Miss. Paliers :

5 EN RYTHME · 10 ÇA PRESSE · 25 GROS JUS · 50 HEADBANG · 75 FURIE · 100 PULPE FICTION · 150 DIEU DU RIFF · 200 APOCALYPSE

### Ce qui ne rapporte rien
Un tir hors rythme, un couteau simple, un fruit qui tombe dans le vide, et une réaction en chaîne déclenchée hors rythme.

### Note finale
La précision compte un Good pour un demi-Perfect.

| Note | Précision |
|---|---|
| S | 93 % ou plus |
| A | 80 % ou plus |
| B | 62 % ou plus |
| C | 40 % ou plus |
| D | En dessous |

### Score à atteindre
Calculé d'après le nombre de beats et la difficulté, ou choisi à la main. En Normal, un joueur immobile doit être presque parfait, alors qu'un joueur qui court a de la marge. En Difficile et en Enfer, il faut bouger pour gagner.

## 9. Difficultés

| | Facile | Normal | Difficile | Enfer |
|---|---|---|---|---|
| Points de vie | 8 | 5 | 4 | 3 |
| Marge Perfect | ±0,16 s | ±0,12 s | ±0,09 s | ±0,07 s |
| Marge Good | ±0,30 s | ±0,22 s | ±0,17 s | ±0,13 s |
| Fruits en même temps | 6 | 8 | 10 | 13 |
| Un nouveau fruit toutes les | 2 s | 1,5 s | 1,1 s | 0,8 s |
| Fruits explosifs | 20 % | 15 % | 15 % | 20 % |
| Score demandé | Bas | Moyen | Élevé | Très élevé |

La difficulté remplit ces réglages, que l'on peut ensuite changer un par un.

## 10. Maps fournies

| Map | Musique | Contenu | Objectif |
|---|---|---|---|
| Niveau 1 | Enter Sandman (instrumental) | 300 beats, environ 5 min 30 | 27 000 |
| Niveau 2 | Back In Black | 41 beats, environ 30 s, marges très larges | 3 700 |
| Pulp Riff : la démo | Pulp Riff, morceau original | 143 beats, environ 1 min 35, toutes les actions du jeu | 14 000 |

Le niveau 2 s'arrête quelques secondes après son dernier beat, bien avant la fin du morceau.

**La version test, celle à partager, ne contient que la démo** : les deux autres musiques sont des morceaux du commerce que l'on ne peut pas distribuer.

## 11. À l'écran pendant une partie

- **Au centre** : viseur qui réagit quand un fruit est ciblé, cercles des beats, jauge de vitesse en arc.
- **À gauche du viseur** : combo et son mot. **À droite** : PERFECT, GOOD ou MISS et les points.
- **En haut à droite** : multiplicateur, score, barre de l'objectif, bonus de style.
- **En haut** : titre du morceau et progression.
- **En bas à gauche** : points de vie.
- **En bas** : les actions avec leur touche ; la case du prochain beat s'allume.

**Écran de fin** : score, objectif, note, nombre de Perfect, Good et Miss, meilleur combo, fruits éclatés, vitesse moyenne, précision et record.

## 12. Menus et options

**Accueil** : Jouer, Création de maps, Options, Quitter.

**Jouer** : liste des maps, avec musique, difficulté et meilleur score de chacune.

**Pause** : reprendre (après un court compte à rebours), recommencer, options, quitter. Le jeu se met en pause tout seul si on change de fenêtre.

**Options**
- Jeu : sensibilité, champ de vision (60 à 110°), tremblements de caméra, plein écran, affichage des touches.
- Son : volume de la musique, volume des effets, décalage du son.
- Rythme : durée d'approche des cercles (0,7 à 2,5 s), zone de tolérance.
- Couleurs : une couleur au choix pour chaque action.
- Touches : tout est modifiable.
- **Mesure du décalage** : pour un casque sans fil, on tape sur un tic huit fois et le jeu propose le bon réglage.

## 13. Créer ses maps

### Au plus rapide
Nouvelle map, choisir une musique et une difficulté, puis « Jouer tout de suite ». La map est déjà complète et jouable.

### Surprends-moi
Un bouton invente une arène entière avec la musique choisie, jouable et modifiable. Neuf thèmes : Concert, Forêt électrique, Forêt gelée, Skatepark, Usine à jus, Archipel, Stade, Temple du riff, Station orbitale. Parfois un défi s'ajoute :

| Défi | Effet |
|---|---|
| Poudrière | Tous les fruits sont explosifs |
| Gravité lunaire | On saute très haut et on retombe doucement |
| Pied au plancher | Tout va plus vite |
| La horde | Beaucoup plus de fruits, et 2 PV de plus |
| Une seule espèce | Un seul type de fruit |

### Le créateur
Vue 3D, objets à gauche, réglages à droite en quatre onglets :

- **Map** : musique, décalage, difficulté, forme de l'arène (carrée, ronde, hexagone, couloir, croix, îles), taille, murs, ambiance et couleurs.
- **Fruits** : lesquels, combien au total, combien en même temps, à quelle fréquence, part d'explosifs.
- **Règles** : score à atteindre, PV, marges Perfect et Good, vitesse, gravité, saut, moment de la fin.
- **Objet** : position, rotation, taille, couleur et réglages propres, comme la force d'un jump pad.

Neuf ambiances : Nuit néon, Enfer, Toxique, Crépuscule, Glacier, Cosmos, Concert, Orage, Grand jour.

**57 objets, en 6 catégories**

| Catégorie | Objets |
|---|---|
| Départs | Départ du joueur, apparition de fruits |
| Plateformes | Plateforme (carrée, ronde, hexagonale), rampe, tremplin, escalier, pont |
| Murs | Mur, muret, mur incliné, mur percé, pilier |
| Interactifs | Jump pad, tambour, wall boost, sol accélérateur |
| Scène metal | Amplis, caisson, projecteur, portique, arche, tube et éclair néon, écran géant, jet de flammes, crâne, guitare, cymbale, micro, médiator, vinyle, flight case, barrière |
| Nature | Arbres, sapins, buissons, rochers, champignons, fleurs, herbes, avec des versions enneigées |

Le jet de flammes du décor ne blesse personne : il est là pour le spectacle.

**Raccourcis**

| Touche | Effet |
|---|---|
| Clic, puis glisser | Sélectionner, déplacer ; tirer un rectangle dans le vide pour en prendre plusieurs |
| Clic droit | Regarder et voler |
| Molette, clic molette | Avancer, glisser la vue |
| Alt + clic | Tourner autour d'un point |
| 1, 2, 3 | Déplacer, tourner, redimensionner |
| F | Cadrer la sélection |
| 5 | Vue de dessus |
| Ctrl + Z, Ctrl + Y | Annuler, rétablir (100 étapes) |
| Ctrl + C, V, D, A | Copier, coller, dupliquer, tout sélectionner |
| Suppr | Supprimer |
| Flèches, Page haut, Page bas | Pousser d'une case, monter, descendre |
| Ctrl + S | Enregistrer |
| F5 | Tester, puis revenir au même endroit |

Le bouton **Tester** ne garde pas le score.

### Ajouter ses musiques
1. Dans `Documents\FruitFPSRythme\Musiques`, créer un sous-dossier par morceau.
2. Y mettre le fichier audio (`.mp3`, `.ogg` ou `.wav`) et un `.txt` avec les beats.
3. Cliquer sur « Actualiser » dans le jeu.

Le `.txt` se fait avec Audacity, gratuit : on place un marqueur sur chaque beat, avec un de ces labels, puis on exporte les marqueurs.

| Label | Action |
|---|---|
| `Shoot` | Tir |
| `Dash` | Dash |
| `Finisher` | Finisher |
| `Scream` | Flammes, du début à la fin du marqueur |
| `Chainsaw` | Tronçonneuse, du début à la fin du marqueur |

Si quelque chose manque, le jeu explique quoi corriger. Un `LISEZ-MOI.txt` dans le dossier détaille tout.

### Partager une map
Envoyer le fichier `.json` de la map (dossier `Maps`) **et** le sous-dossier de sa musique. Une map supprimée va dans le dossier `Corbeille`, où on peut la récupérer.

## 14. Univers et style

- **Visuel** : « néon metal ». Fond sombre, contours lumineux, éclairs, scène de concert, amplis géants, crâne à crête.
- **Son** : metal. Un morceau original de démo, « Pulp Riff », et une boucle de menu plus lente et plus sombre. Chaque action a une version Perfect plus satisfaisante.
- **Réactions** : le décor, les fruits et l'interface battent avec la musique. Chaque façon de tuer a sa mort : tranché, grillé, foudroyé, soufflé, écrasé.
- **Humour** : par exemple « Le bar à jus est ouvert. C'est toi le patron. » ou « Tué par un dessert. On n'en parlera à personne. »

## 15. Conseils de jeu

- Rester en mouvement : la vitesse peut tripler le score.
- Garder les dashs pour leurs beats et viser le Perfect : ils n'ont alors plus de recharge.
- Attendre que des fruits entourent un explosif avant de tirer dessus.
- Enchaîner jump pad, sauts en l'air sur les beats, puis finisher.
- Utiliser un dash ou un finisher pour traverser une attaque sans dégâts.
- Lancer le couteau en rythme dans un groupe.

## 16. Distribution et état

- **Version test** : un zip Windows de 168 Mo, sans installation. Il faut l'extraire puis lancer `PulpRiff.exe` ; on ne joue pas dans le navigateur.
- **Pour itch.io** : image de couverture, 7 captures et 2 vidéos en 4K (un robot parfait, et un robot qui joue comme un humain) sont prêtes.
- **Terminé et testé** : gameplay, menus, créateur de maps, version Windows.
- **À faire juger par de vrais joueurs** : équilibrage, difficulté et ressenti des sons.
- **Pas encore présent** : manette, multijoueur, classement en ligne, autres langues que le français.

### Idées pour plus tard (rien n'est commencé)
- Générateur de beats à partir d'une musique, et map complète depuis un MP3.
- Mode démo avec un robot qu'on regarde jouer, à niveau réglable, et vérification automatique des maps.
- Fantôme de sa meilleure partie.
- Boss de fin : une pastèque géante qui ne prend des dégâts que sur les Perfect.
- Décor qui bouge avec la musique.
- Map du jour, identique pour tout le monde.
- Mutateurs : gravité lunaire, tout explosif, vitesse ×1,5, un seul PV.
- Ralenti sur le dernier fruit.
- Partage d'une map et de ses beats en un seul fichier.
