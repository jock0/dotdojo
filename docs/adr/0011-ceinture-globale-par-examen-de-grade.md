# ADR 0011 — Une ceinture globale, gagnée par un examen de grade

Remplace l'[ADR 0010](0010-ceintures-par-points-maitrises.md).

## Contexte

L'ADR 0010 donnait une ceinture par thème, calculée à partir des katas. Une ceinture d'arts martiaux se gagne
pourtant en passant un grade devant un jury, pas en accumulant des entraînements. Le kit compte six ceintures :
blanche, jaune, verte, bleue, marron, noire.

## Décision

### Une ceinture par apprenant, gagnée par un examen de grade

- L'apprenant a **une seule ceinture**, blanche au départ. Il la monte en réussissant **l'examen de grade** de la
  ceinture suivante, dans l'ordre. Les katas n'ont **aucun effet** sur la ceinture.
- Un examen de grade mélange les cinq familles avec des **poids fixes** : C# et langage 25 %, Architecture et web 25 %,
  Données 20 %, Scrum 20 %, Pratiques 10 % (au moins 2 questions). L'arrondi donne le reste à la famille la plus
  lourde.
- Un échec se repasse **après 24 heures**. L'examen demande l'identifiant anonyme (ADR 0007).

| Grade | Questions | Niveaux | Réussite | Chrono |
|---|---:|---|---:|---|
| Jaune | 20 | 70 % junior, 30 % medior | 70 % | non |
| Verte | 25 | 40 % junior, 60 % medior | 75 % | non |
| Bleue | 30 | 50 % medior, 50 % senior | 75 % | non |
| Marron | 35 | 80 % senior, 20 % expert | 80 % | non |
| Noire | 40 | 50 % senior, 50 % expert | 85 %, et 70 % dans chaque famille d'au moins 4 questions | 90 s par question |

Le partage des niveaux se fait famille par famille, l'arrondi au premier niveau de la ligne.

### Marron et noire attendent leur vivier

Un grade s'ouvre quand, **pour chaque famille et chaque niveau de l'examen**, la banque publiée contient au moins
**deux fois** le nombre de questions que l'examen y tire : un repassage ne retombe pas sur le même examen. Les
questions en relecture (statut `draft`) ne comptent pas. Tant que ce n'est pas le cas, la page Progression montre le
grade verrouillé, avec la mention « bientôt », sans bouton. Le 13/12/2026, jaune, verte et bleue sont ouvertes ;
marron et noire attendent environ 30 questions expert et 4 senior.

### La maîtrise remplace les ceintures par thème

- Le calcul en points de l'ADR 0010 devient la **maîtrise** : une question vaut les points de son niveau (junior 1 à
  expert 4) et compte quand la dernière réponse de l'apprenant est juste. La page Progression la donne par thème et
  par famille ; le résultat d'un kata donne celle du kata.
- La maîtrise est un **indicateur** : elle mesure la couverture de la banque, pas la réussite, et n'a aucun effet sur
  le bouton de l'examen.

### La préparation ouvre le bouton

- **Préparation au grade suivant** : par famille, le taux de réussite des **20 dernières réponses** aux niveaux de
  l'examen visé ; une famille qui en a **moins de 5** compte 0 %, avec le message « réponds à quelques katas de ces
  familles ». Puis la moyenne pondérée par les poids fixes.
- **Seules les réponses aux niveaux de l'examen comptent.** Pour la jaune (junior et medior), une réponse à une
  question senior ou expert ne prépare rien : cinq réponses justes en C# donnent 25 % si elles sont junior ou
  medior, 0 % si elles sont senior (cas relevé le 14/12/2026, `GradeBoardTests`). La page Progression l'affiche
  famille par famille : le taux de réussite, ou « N réponses sur 5 minimum ».
- Le bouton « Passer ma ceinture X » n'apparaît que lorsque la préparation atteint le seuil de réussite de l'examen
  (70, 75, 75, 80, 85 %) et, pour la noire, 70 % dans chaque famille d'au moins 4 questions. Sinon, « Préparation N %
  sur 70 % requis », le détail par famille et au plus trois thèmes à travailler en priorité : d'abord ceux des
  erreurs récentes, pondérés comme la préparation, puis ceux qui ont le plus de points à maîtriser.

### Un seul examen : celui de la ceinture

- Il n'y a pas d'examen sur un thème : la page Examen, sa route `POST /api/exams` et son minuteur par thème sont
  retirés (14/12/2026). Les anciennes adresses `/examen` mènent à la page Progression. S'entraîner sur un thème, c'est
  le kata (jusqu'à 10 questions, corrigé à chaque réponse).
- L'examen d'une ceinture s'ouvre à deux endroits, une fois le seuil atteint : le bouton « Passer ma ceinture X » de
  la page Progression, et « Passe ton examen : ceinture X » à côté de la question du jour, sur l'accueil.
- Sa fin dit « Ceinture X obtenue » ou « Examen échoué, repassage dans 24 h », avec le score détaillé par famille.
- Le seuil est vérifié par l'interface ; Sessions ne connaît pas la préparation, calculée par Progression (pas de
  référence entre modules). Démarrer l'examen par l'API sans l'avoir atteint reste possible : on le passe, sans
  avantage.
- Écarté : la maîtrise comme préparation. Débloquer la jaune aurait demandé environ 235 questions maîtrisées, plus
  dur que l'examen lui-même.

### Qui fait quoi

- **Sessions** tire l'examen, le corrige et décide de la réussite ; il refuse un grade hors ordre, déjà acquis, ou
  repassé avant 24 heures. Il publie `GradeExamCompleted`.
- **Progression** retient les grades réussis (la ceinture) et calcule la maîtrise.
- La grille, les poids et les familles sont un noyau partagé (`DotDojo.Common.Domain.Grades`), lu par les deux.

## Écarté

- **Ceinture par thème** (ADR 0010) : elle se gagnait par l'entraînement, sans épreuve.
- **Prorata des familles selon la banque** : Scrum (43 % des questions) aurait dominé chaque grade.
- **Ouvrir marron et noire tout de suite** : 10 questions expert dans la banque, toutes en C# et Données.

## Conséquences

- La ceinture ne se perd jamais : un grade acquis le reste.
- Le sensei de l'accueil, de l'en-tête et du résultat d'un kata porte la ceinture du visiteur. La ceinture est
  gardée par le serveur ; `wwwroot/sensei.js` la lit sur chaque page (`GET /api/learners/{id}/belt`) avec
  l'identifiant du navigateur, et montre d'abord la dernière vue. Sans identifiant, le sensei reste en blanche.
- Les teintes des familles quittent les couleurs des ceintures.
- Les questions nouvelles entrent en `draft` et ne sont publiées qu'après relecture d'Alain, par lots de 10.
