# Pulp Riff : suivi de la demande

Règle : une case n'est cochée que si le point a été **testé en jeu**, pas seulement écrit.
`E` = testé dans l'éditeur Unity, `B` = testé dans le build Windows.

## Façon de travailler

- [x] Nouvelle branche depuis `main` (`pulp-riff`), pas de push, pas de merge
- [ ] Un commit par étape terminée
- [x] Lecture de `Assets/Scripts`, de la scène et des prefabs, état des lieux vérifié en jeu
- [ ] Commentaires et textes du jeu en français
- [ ] Valeurs réglables dans l'inspecteur
- [ ] Uniquement des assets déjà présents ou générés par code
- [ ] Code existant étendu, pas réécrit
- [ ] Le jeu reste jouable à la fin de chaque étape

## Réponses de Simon (à respecter)

- [ ] Fin de map réglable pour chaque map ; ses deux niveaux finissent après le dernier beat
- [x] Niveau 2 : fenêtres ±0,25 s Perfect / ±0,4 s Good ; niveau 1 inchangé (±0,15 / ±0,25)
- [ ] Ses deux niveaux : réglages seulement (score requis, quelques fruits explosifs), décor intact, `.txt` jamais modifiés
- [ ] Une 3e map de démo montre toutes les nouveautés
- [x] Tir hors rythme : il tue sans points
- [ ] Longs sons : labels `Scream` (flammes) et `Chainsaw` (tronçonneuse), touche R maintenue
- [x] Style « néon metal » (fond sombre, contours lumineux, éclairs)
- [ ] `Documents\FruitFPSRythme` avec `Musiques` et `Maps`, commun à l'éditeur et au build
- [x] Titre « Pulp Riff »

## Partie 1 : gameplay

- [x] 1. Crosshair vivant sur un ennemi (couleur, taille, animation)
- [x] 2. Cercles qui se referment sur le crosshair, une couleur par action, lisibles quand les beats s'enchaînent
- [x] 3. Zone de tolérance good / perfect adaptée au cercle, discrète, fidèle aux fenêtres du niveau
- [x] 4. Dash toujours possible, vrai cooldown de base, réduit sur Good, supprimé sur Perfect
- [x] 5. Finisher éclair : fonce sur l'ennemi ciblé et le tue à l'arrivée, quelle que soit la distance
- [ ] 6. JumpPad : meilleur ressenti, plaçable dans le créateur
- [x] 7. Saut en l'air si le timing est bon
- [x] 8. Couteau au clic droit, explose et tue autour s'il est lancé au bon timing
- [x] 9. Wall dash avec F (depuis ou le long du mur), WallBoost, sols accélérateurs
- [x] 10. Fruits explosifs, réactions en chaîne spectaculaires et lisibles, ennemis qui rebondissent entre eux
- [ ] 11. Action longue (colonne « fin » du `.txt`) : flammes et tronçonneuse, testée sur une copie
- [ ] 12. Sons addictifs pour chaque action, variante Perfect plus satisfaisante, `failsound` plus joué à chaque tir, sons remplaçables facilement
- [x] 13. Compteur Miss / Good / Perfect à la fin, total = nombre de beats
- [x] 14. Score lié à la vitesse, multiplicateur affiché, scores requis rééquilibrés
- [x] Saut en l'air, couteau et wall dash : « bon timing » = proche de n'importe quel beat, sans le consommer

## Partie 2 : menu

- [x] Jouer : liste des maps (deux niveaux + maps créées), meilleur score, nom de la musique
- [ ] Création de maps : créer, modifier, dupliquer, supprimer
- [ ] Options : sensibilité, volume musique, volume effets, couleurs des beats, zone de tolérance
- [x] Menu pause
- [x] Retour au menu depuis la pause et depuis l'écran de fin

## Partie 3 : créateur de maps

- [ ] Map jouable en moins de deux minutes : choisir une musique, garder les valeurs par défaut, jouer
- [ ] Réglages fins rangés à part

### Musiques
- [x] Un sous-dossier par morceau (audio + `.txt`)
- [ ] Bouton « ouvrir le dossier », bouton « actualiser »
- [ ] « Lisez-moi » qui explique le format et les labels
- [x] Les deux musiques du projet sont proposées
- [x] Fichier manquant ou illisible : message clair qui dit quoi corriger, sans planter

### Configuration
- [ ] Général : nom, musique, décalage audio, difficulté, taille et forme de l'arène, ambiance (ciel, lumière, couleurs)
- [ ] Fruits : lesquels, combien au total, combien en même temps, fréquence, part d'explosifs
- [ ] Règles : score à atteindre (proposé selon le nombre de beats), PV, fenêtres good et perfect, vitesse du joueur, gravité
- [ ] Objets : décors, plateformes, murs, jump pads, wall boosts, sols accélérateurs, apparition des fruits et du joueur

### Édition
- [ ] Palette par catégorie avec aperçu, clic pour poser
- [ ] Déplacer, tourner, redimensionner, dupliquer, supprimer
- [ ] Grille magnétique
- [ ] Annuler / rétablir
- [ ] Réglages propres aux objets interactifs (force d'un jump pad...)
- [ ] Bouton Tester : lance la map puis ramène à l'éditeur au même endroit
- [ ] Bouton Surprends-moi : map aléatoire jouable et modifiable

### Technique
- [ ] Map sauvegardée en JSON lisible, facile à partager
- [ ] Tout fonctionne dans un build Windows, catalogue sans API d'éditeur
- [ ] Nouvel objet dans la palette = une entrée de plus dans le catalogue
- [ ] Maps créées et niveaux existants : même chargement, mêmes règles

## Vérification finale

- [ ] Le projet compile sans erreur, console propre en jeu
- [x] Les deux niveaux se lancent depuis le menu et se jouent jusqu'à l'écran de fin
- [ ] Chacun des 14 points fonctionne en jeu
- [ ] Une map créée de zéro avec une musique du dossier externe se sauvegarde, se retrouve après redémarrage et se joue
- [x] Un dossier de musique incomplet affiche un message clair
- [ ] Un build Windows se lance et le créateur de maps y fonctionne

## Résumé final (court)

- [ ] Ce qui marche et a été testé
- [ ] Ce qui ne l'a pas été ou reste incomplet
- [ ] Les choix faits à la place de Simon
- [ ] Ce qu'il doit essayer lui-même (ressenti, sons, équilibrage)
- [ ] Mini guide : créer sa première map, ajouter un objet à la palette

## Remise en état de la machine

- [x] Remettre le son de l'éditeur Unity (coupé pendant les tests)
- [ ] Signaler `Assets/_Recovery` (créé par Unity, ni committé ni supprimé)
- [ ] Signaler la CLI Unity restée en 1.3.0 (fichier utilisé par la session)
- [ ] Remettre 2 processus d'import Unity (réduits à 1 pour libérer de la mémoire ; revient tout seul au redémarrage de Unity)
- [ ] Signaler la mémoire du PC : pas redémarré depuis le 9 novembre, 72 Go réservés sur 75, un redémarrage la libérerait

## Notes de chantier (à retirer à la fin)

- Limite d'utilisation atteinte le 24 décembre vers 17 h 38 ; Simon a remis des crédits à 18 h. Modules relancés avec des carnets de reprise.
- RÈGLE DE SIMON (18 h 07) : à 100 % des crédits, tout s'arrête, pas un token de plus. Agents coupés à 80 %, arrêt total à 90 %, moniteurs compris, pas de reprise automatique.
- Workflow en cours : tâche wv65erouj, exécution wf_4be045af-740 (script scratchpad/workflows/releve.js). Moniteur de fin des agents : bzif38w9d.
