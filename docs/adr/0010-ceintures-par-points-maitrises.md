# ADR 0010 — Ceintures : la part des points du thème maîtrisés

**Remplacé par l'[ADR 0011](0011-ceinture-globale-par-examen-de-grade.md)** : une ceinture globale, gagnée par un
examen de grade ; le calcul en points ci-dessous devient la maîtrise.

## Contexte

La page d'accueil promettait « Gagne ta ceinture : blanche, jaune, verte… jusqu'à la noire, thème par thème ». Le kit
graphique compte six ceintures : blanche, jaune, verte, bleue, marron, noire. Une règle de passage doit résister au
rejeu (refaire les mêmes questions faciles) et refléter le niveau des questions.

## Décision

- **Par thème, la part des points maîtrisés.** Une question vaut les points de son niveau (junior 1, medior 2,
  senior 3, expert 4 ; [format des questions](../question-format.md)). Elle est **maîtrisée** quand la dernière
  réponse de l'apprenant est juste. La part = points maîtrisés / points de toutes les questions actives du thème.
- **Seuils** :

| Ceinture | Part des points |
|---|---|
| Blanche | 0 % |
| Jaune | 20 % |
| Verte | 40 % |
| Bleue | 60 % |
| Marron | 75 % |
| Noire | 90 %, dont au moins une question senior ou expert maîtrisée |

- **Progression garde sa copie de la banque** (thème, points, active), tenue à jour par `QuestionPublished` et
  `QuestionRetired`, comme Sessions (ADR 0002). La ceinture se calcule à la lecture, avec Dapper (ADR 0006) ; rien
  n'est stocké.

Écarté :

- **Paliers par niveau** (jaune = toutes les junior, verte = + medior…) : certains thèmes n'ont presque pas de
  questions d'un niveau (blazor, azure).
- **Katas réussis** : on monte en rejouant les mêmes questions.

## Conséquences

- Rejouer une question déjà maîtrisée ne fait pas monter ; une erreur récente fait redescendre, comme en vrai.
- Une question ajoutée au thème fait baisser la part : la ceinture suit la banque.
- Une question retirée ne compte plus, ni au total ni dans les points maîtrisés.
- Au déploiement, la banque doit être republiée une fois (`republish-questions`) pour remplir la copie de
  Progression.
