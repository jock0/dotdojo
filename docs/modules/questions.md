# Questions

Questions tient la **banque de QCM** : 425 questions sur .NET et Scrum, chacune avec ses réponses, son niveau, son
explication et sa source, en français et en anglais. Il les charge depuis `content/questions/*.json`, les valide
selon le [format des questions](../question-format.md) et annonce chaque question publiée ou retirée.

```mermaid
flowchart LR
    files["content/questions/*.json"] -- "import-questions" --> rules["QuestionRules"]
    rules -- "valide" --> db[("questions.questions")]
    rules -- "toutes les erreurs d'un coup" --> err["Rapport d'import"]
    db --> out[("outbox")] -- "QuestionPublished<br/>QuestionRetired" --> sessions["Sessions"]
    db --> qotd["GET /api/widget/question-of-the-day"]
```

## Objets principaux

| Objet | Rôle |
|---|---|
| `Question` | Une question. Son identifiant (`dotnet.efcore-0001`) ne change jamais ; chaque modification augmente sa version. |
| `QuestionRules` | Les règles du format. Elles renvoient toutes les erreurs à la fois. |
| `Theme` | Le sujet d'une question (`dotnet.efcore`, `scrum.events`…) et sa famille de couleur. |
| `QuestionLevel` | Junior, Medior, Senior ou Expert. |
| `QuestionStatus` | Brouillon, publiée ou retirée. Seules les questions publiées partent vers Sessions. |
| `ImportQuestionsCommand` | Charge un dossier de fichiers. Relancé, il ne crée aucun doublon. |
| `RepublishQuestionsCommand` | Republie toute la banque. |
| `GetQuestionOfTheDayQuery` | Un hachage de la date choisit la question du jour, la même pour tout le monde. |

## Point d'entrée HTTP

`GET /api/widget/question-of-the-day?lang=fr` : la question du jour et sa correction, pour le
[widget](../guide/widget.md). Réponse en cache une heure, CORS limité aux sites autorisés, 60 appels par minute et par
adresse.

## Événements

| Événement | Quand | Effet chez Sessions |
|---|---|---|
| `QuestionPublishedIntegrationEvent` | Une question entre dans la banque ou change de version | La copie locale est mise à jour |
| `QuestionRetiredIntegrationEvent` | Une question quitte la banque | Elle n'entre plus dans les nouveaux katas |

## Schéma `questions`

| Table | Contenu |
|---|---|
| `questions` | Les questions ; options et bonnes réponses en JSON |
| `themes` | Les thèmes |
| `outbox_messages`, `inbox_messages` (et leurs tables `_consumers`) | La messagerie |
