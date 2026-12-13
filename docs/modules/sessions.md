# Sessions

Sessions fait **jouer les katas et les examens**. Il garde sa propre copie des questions, tenue à jour par les
événements de [Questions](questions.md).

```mermaid
stateDiagram-v2
    direction LR
    [*] --> EnCours: StartKata / StartExam
    EnCours --> EnCours: répondre, passer (kata)<br/>répondre, changer d'avis (examen)
    EnCours --> Terminé: dernière question (kata)<br/>Finish ou heure de fin (examen)
    Terminé --> [*]: QuizCompleted
```

- **Kata** : chaque réponse est corrigée aussitôt. Une question passée revient en fin de kata. Un kata terminé peut
  être rejoué avec ses seules questions ratées.
- **Examen** : 90 secondes par question tirée, 30 minutes au plus. L'heure de fin est fixée par le serveur. Les
  réponses se changent jusqu'à la fin et ne sont corrigées qu'à ce moment. Un job Quartz clôt toutes les
  30 secondes les examens laissés ouverts.
- **Examen de grade** ([ADR 0011](../adr/0011-ceinture-globale-par-examen-de-grade.md)) : un examen qui tire dans
  toutes les familles, avec leurs poids fixes, aux niveaux de la ceinture visée ; sans chrono sauf la noire.
  Sessions le corrige, décide de la réussite et publie `GradeExamCompleted`. Il refuse un grade hors ordre, déjà
  acquis, pas encore ouvert, ou raté depuis moins de 24 heures.

## Objets principaux

| Objet | Rôle |
|---|---|
| `QuizSession` | Un kata ou un examen. Refuse une réponse en double, hors session ou après la fin. |
| `SessionMode` | Kata ou examen. |
| `SessionQuestion` | La copie locale d'une question. Elle ne revient jamais à une version plus ancienne. |
| `StartKataCommand`, `AnswerQuestionCommand`, `SkipQuestionCommand`, `StartReviewKataCommand` | Le kata. |
| `StartExamCommand`, `RecordExamAnswerCommand`, `FinishExamCommand` | L'examen. |
| `CloseExpiredExamsCommand` | Clôt les examens dont l'heure est passée. |
| `StartGradeExamCommand` | Tire un examen de grade ; la grille vient de `DotDojo.Common.Domain.Grades`. |

Une colonne `rowversion` sur `quiz_sessions` empêche qu'un double clic compte deux réponses.

## Points d'entrée HTTP

Voir [l'API HTTP](../reference/api-http.md) : `/api/themes`, `/api/katas`, `/api/exams`, `/api/grade-exams`,
`/api/questions/summaries`.

## Événements

| Sens | Événement | Quand |
|---|---|---|
| Reçoit | `QuestionPublishedIntegrationEvent`, `QuestionRetiredIntegrationEvent` | Une question change dans la banque |
| Publie | `QuestionAnsweredIntegrationEvent` | Une réponse est corrigée |
| Publie | `QuizCompletedIntegrationEvent` | Un kata ou un examen de thème se termine |
| Publie | `GradeExamCompletedIntegrationEvent` | Un examen de grade se termine, réussi ou raté |

Les événements publiés portent l'identifiant anonyme de l'apprenant, ou rien s'il n'en a pas ; un examen de grade
l'exige.

## Schéma `sessions`

| Table | Contenu |
|---|---|
| `questions` | La copie locale |
| `quiz_sessions` | Katas et examens ; questions tirées, leurs thèmes (examen de grade) et réponses en JSON ; grade et réussite |
| `outbox_messages`, `inbox_messages` (et leurs tables `_consumers`) | La messagerie |
