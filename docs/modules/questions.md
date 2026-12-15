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
    answer["POST /api/widget/answer"] -- "une réponse de plus" --> counts[("questions.question_of_the_day_answers")]
    counts --> stats["GET /api/widget/stats"]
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
| `AnswerQuestionOfTheDayCommand` | Compte une réponse à la question du jour, sans rien garder du visiteur, et renvoie le détail du jour. |
| `DailyAnswerCount` | Le nombre de réponses d'un jour pour une question, une source, un canal et une option : le compteur ne garde que ces totaux. |
| `AnswerSources` | La règle qui range une réponse sous un site, la page de DotDojo, la source d'un lien ou `autre` ; la liste des sources acceptées dans `?src=`. |
| `GetQuestionOfTheDayStatsQuery` | Les totaux des derniers jours : par jour, par source, la question la plus ratée. |

## Points d'entrée HTTP

`GET /api/widget/question-of-the-day?lang=fr` : la question du jour et sa correction, pour le
[widget](../guide/widget.md). Réponse en cache une heure, CORS limité aux sites autorisés, 60 appels par minute et par
adresse.

`POST /api/widget/answer` et `GET /api/widget/stats?days=7` : le comptage anonyme des réponses et ses totaux
([ADR 0012](../adr/0012-comptage-anonyme-question-du-jour.md)). 10 réponses par minute et par adresse, limite tenue
en mémoire ; totaux en cache cinq minutes dans la requête `GetQuestionOfTheDayStatsQuery`, que lisent aussi la
page Question du jour, vidés par la commande qui compte une nouvelle réponse.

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
| `question_of_the_day_answers` | Les réponses à la question du jour, en totaux : jour, question, source, canal, option, verdict, nombre. Ni adresse, ni cookie, ni identifiant |
| `outbox_messages`, `inbox_messages` (et leurs tables `_consumers`) | La messagerie |
