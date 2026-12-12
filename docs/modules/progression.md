# Progression

Progression dit à l'apprenant **où il en est**, par thème. Il retient ce que [Sessions](sessions.md) lui
transmet, sous l'identifiant anonyme du navigateur.

```mermaid
flowchart LR
    s["Sessions"] -- "QuestionAnswered" --> a[("learner_answers")]
    s -- "QuizCompleted" --> k[("completed_katas")]
    a & k -- "Dapper : 3 requêtes,<br/>un aller-retour" --> r["GET /api/learners/{id}/progress"]
```

La réponse donne, par thème :

- le nombre de réponses et de bonnes réponses ;
- la **préparation** : le taux de réussite sur les 20 dernières réponses du thème ;
- les **questions à revoir** : celles dont la dernière réponse était fausse ;
- le nombre de katas terminés.

## Écrire avec EF Core, lire avec Dapper

Les écritures sont de simples ajouts au journal, faits par EF Core dans la même transaction que l'inbox. Aucun score
n'est stocké : tout se calcule à partir du journal.

Les lectures demandent « les 20 dernières réponses de chaque thème » et « la dernière réponse de chaque question ».
Des fonctions de fenêtrage les expriment directement :

```sql
ROW_NUMBER() OVER (PARTITION BY theme_code ORDER BY answered_on_utc DESC)
```

Voir l'[ADR 0006](../adr/0006-ef-core-en-ecriture-dapper-en-lecture.md).

## Objets principaux

| Objet | Rôle |
|---|---|
| `LearnerAnswer` | Une réponse. Le journal ne fait que grandir. |
| `CompletedKata` | Un kata terminé, avec son score et sa durée. |
| `RecordAnswerCommand`, `RecordCompletedKataCommand` | Ajoutent au journal, une seule fois par réponse ou par kata. |
| `GetProgressQuery` | La progression d'un apprenant. |

Un événement sans identifiant d'apprenant est ignoré.

## Schéma `progression`

| Table | Contenu |
|---|---|
| `learner_answers` | Le journal, indexé par apprenant, thème et date |
| `completed_katas` | Les katas terminés |
| `outbox_messages`, `inbox_messages` (et leurs tables `_consumers`) | La messagerie |
