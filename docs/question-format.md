# Format des questions

Un fichier JSON par thème dans `content/questions/` (par exemple `dotnet.efcore.json`), contenant un tableau de questions.

## Champs

| Champ | Type | Obligatoire | Règle |
|---|---|---|---|
| `id` | string | oui | Stable, jamais réutilisé : `<theme>-<nnnn>` |
| `version` | int | oui | +1 à chaque modification ; l'import met à jour si la version est supérieure |
| `theme` | string | oui | Une valeur de la liste « Thèmes » ci-dessous |
| `level` | enum | oui | `junior`, `medior`, `senior`, `expert` |
| `type` | enum | oui | `single` (une bonne réponse) ou `multiple` |
| `statement` | `{en, fr}` | oui | Énoncé ; `fr` peut être vide au départ |
| `options` | tableau | oui | 2 à 6 éléments `{key, en, fr}`, `key` = `A`…`F` |
| `correct` | tableau de `key` | oui | Exactement 1 si `single`, au moins 1 si `multiple` |
| `explanation` | `{en, fr}` | oui | Pourquoi la bonne réponse est bonne et pourquoi les autres ne le sont pas |
| `weakVsSenior` | `{en, fr}` | non | Pour `senior` et `expert` : ce que répondrait un junior, ce que répond un senior |
| `source` | `{title, url}` | non | Section du Scrum Guide, page Microsoft Learn… |
| `status` | enum | oui | `draft`, `published`, `retired` |

## Thèmes et familles de couleur

| Famille | Thèmes |
|---|---|
| C# et langage (bleu) | `dotnet.csharp`, `dotnet.async`, `dotnet.linq`, `dotnet.performance` |
| Données (vert) | `dotnet.efcore`, `dotnet.sql`, `dotnet.caching` |
| Architecture et web (jaune) | `dotnet.architecture`, `dotnet.aspnetcore`, `dotnet.messaging`, `dotnet.di`, `dotnet.blazor`, `dotnet.azure`, `dotnet.security` |
| Pratiques (rose) | `dotnet.testing`, `dotnet.devops`, `dotnet.ai` |
| Scrum (brun olive) | `scrum.theory` (inclut valeurs et Scrum Guide 2020), `scrum.roles`, `scrum.scrum-master`, `scrum.events`, `scrum.artifacts` (inclut DoD), `scrum.situations` |

Un nouveau thème entre avec sa famille ([règles de l'interface](reference/interface.md)).

## Règle des niveaux

| Niveau | Points | La question demande… |
|---|---|---|
| `junior` | 1 | une définition ou un fait |
| `medior` | 2 | de choisir entre deux notions, d'appliquer une règle ou de déjouer une idée reçue |
| `senior` | 3 | un diagnostic en production ou un arbitrage dans une situation ambiguë |
| `expert` | 4 | le fonctionnement interne ou un cas rare |

## Ton

En français, l'énoncé, les options et l'explication s'adressent à l'apprenant par « tu ».

## Exemple

```json
[
  {
    "id": "dotnet.efcore-0001",
    "version": 1,
    "theme": "dotnet.efcore",
    "level": "medior",
    "type": "single",
    "statement": {
      "en": "You load 5,000 orders only to display them in a read-only report. What is the main benefit of AsNoTracking()?",
      "fr": "Tu charges 5 000 commandes uniquement pour les afficher dans un rapport en lecture seule. Quel est le principal intérêt de AsNoTracking() ?"
    },
    "options": [
      { "key": "A", "en": "The query is translated to a stored procedure.", "fr": "La requête est traduite en procédure stockée." },
      { "key": "B", "en": "The context does not create change-tracking snapshots, which saves memory and CPU.", "fr": "Le contexte ne crée pas d'instantanés de suivi des modifications, ce qui économise mémoire et CPU." },
      { "key": "C", "en": "The results are cached across requests.", "fr": "Les résultats sont mis en cache entre les requêtes." },
      { "key": "D", "en": "Lazy loading is enabled automatically.", "fr": "Le chargement différé est activé automatiquement." }
    ],
    "correct": ["B"],
    "explanation": {
      "en": "AsNoTracking skips the change tracker: entities are not snapshotted, so materialisation is cheaper. It does not cache results, create stored procedures or enable lazy loading.",
      "fr": "AsNoTracking court-circuite le suivi des modifications : aucun instantané n'est créé, la matérialisation coûte moins cher. Il ne met rien en cache, ne crée pas de procédure stockée et n'active pas le chargement différé."
    },
    "source": { "title": "Microsoft Learn — Tracking vs. No-Tracking Queries", "url": "https://learn.microsoft.com/ef/core/querying/tracking" },
    "status": "published"
  }
]
```

## Règles de contenu

- Une question est originale si son énoncé, ses distracteurs et son explication sont rédigés par nous. S'inspirer d'une liste de sujets, d'un article ou d'une documentation est permis : la source peut être citée dans `source`, jamais recopiée. Une question qui reprend la formulation d'un tiers est réécrite avant d'entrer dans le dépôt.
- Une question = une notion. Pas de piège sur la syntaxe exacte d'une API.
- Les distracteurs sont plausibles et chacun est réfuté dans l'explication.
- L'explication nomme les options qu'elle réfute, jamais leur position (« la deuxième option ») : l'ordre des options peut changer, à l'affichage comme dans le fichier. Le validateur refuse ces renvois.
- Les options sont **mélangées à l'affichage**, de façon stable pour un même kata, un même examen ou un même jour du widget ; la lettre affichée suit la position, la clé reste celle du fichier. Dans le fichier, la bonne réponse change tout de même de lettre d'une question à l'autre.
- Les options ont une **longueur et un niveau de détail comparables** : la bonne réponse ne doit pas se repérer parce qu'elle est la plus longue ou la plus précise. Le validateur refuse une bonne réponse plus de 1,25 fois plus longue que le plus long piège, et une option plus de 2 fois plus longue que la plus courte, en anglais comme en français. Les questions publiées avant cette règle sont listées dans `tools/option-length-baseline.txt`, à réécrire.
- Sur la banque publiée, la bonne réponse d'une question `single` n'est l'option la plus longue (en anglais ou en
  français, égalité comprise) que dans **30 % des questions au plus** : avec quatre options, le hasard en donne un
  quart. Les questions vrai/faux, à deux options, ne comptent pas : la longueur de « Vrai » et de « Faux » ne dit rien. Au-delà, un candidat qui choisit toujours l'option la plus longue s'en sortirait trop bien. Le validateur
  calcule cette part et la refuse au-dessus du seuil.
- Un piège est entièrement faux : pas d'option à moitié vraie selon la version de .NET ou le réglage.

## Questions à plusieurs réponses (`multiple`)

- Jamais au niveau `junior`. En `senior` et `expert`, environ une question sur quatre.
- **5 options, dont 2 ou 3 bonnes réponses.**
- L'écran affiche le nombre de réponses attendues (« 2 réponses ») : l'énoncé ne le dit pas. Le validateur refuse
  « (choose two) », « Which three… », « (deux réponses) » ou « Lesquelles trois… » dans l'énoncé d'une question
  `multiple`.
- La correction est **tout ou rien** : la réponse est juste si elle contient exactement les bonnes options, dans
  n'importe quel ordre. Elle compte comme une seule réponse, juste ou fausse, pour la maîtrise et la préparation.
- Chaque bonne réponse et chaque piège est justifié dans l'explication.
- Les questions `multiple` écrites avant ces règles sont listées dans `tools/multiple-shape-baseline.txt` : le
  validateur les signale sans les refuser.
