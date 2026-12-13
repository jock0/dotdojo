# Progression

Progression dit à l'apprenant **où il en est** : sa ceinture, sa maîtrise et ce qui le sépare du grade suivant. Il
retient ce que [Sessions](sessions.md) lui transmet, sous l'identifiant anonyme du navigateur.

```mermaid
flowchart LR
    b["Questions"] -- "QuestionPublished,<br/>QuestionRetired" --> q[("questions")]
    s["Sessions"] -- "QuestionAnswered" --> a[("learner_answers")]
    s -- "QuizCompleted" --> k[("completed_katas")]
    s -- "GradeExamCompleted" --> g[("grade_results")]
    q & a & k & g -- "Dapper : 5 requêtes,<br/>un aller-retour" --> r["GET /api/learners/{id}/progress"]
```

La réponse donne ([ADR 0011](../adr/0011-ceinture-globale-par-examen-de-grade.md)) :

- la **ceinture**, de la blanche à la noire : le plus haut examen de grade réussi ;
- la **maîtrise** par famille et par thème : la part des points dont la dernière réponse est juste ;
- l'état des **cinq grades** : acquis, prochain, plus tard, bientôt ; pour le prochain, la **préparation** (taux de
  réussite des 20 dernières réponses de chaque famille aux niveaux de l'examen, 0 % sous 5 réponses, pondéré par les
  poids fixes), le repassage possible après un échec, les thèmes à travailler en priorité et les familles qui
  manquent de réponses ;
- par thème, le nombre de réponses, de bonnes réponses et la **préparation** (20 dernières réponses) ;
- les **questions à revoir** et le nombre de katas terminés.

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
| `ProgressionQuestion` | La copie locale d'une question : thème, points, active ou retirée. |
| `GradeResult` | Un examen de grade terminé, réussi ou raté. |
| `GradeBoard` | La ceinture, la maîtrise et l'état des grades, calculés à la lecture. |
| `RecordAnswerCommand`, `RecordCompletedKataCommand`, `RecordGradeResultCommand` | Ajoutent au journal, une seule fois par message. |
| `GetProgressQuery` | La progression d'un apprenant. |

Un événement sans identifiant d'apprenant est ignoré.

## Schéma `progression`

| Table | Contenu |
|---|---|
| `learner_answers` | Le journal, indexé par apprenant, thème et date |
| `completed_katas` | Les katas terminés |
| `questions` | La copie de la banque réduite à la maîtrise : thème, points, active |
| `grade_results` | Les examens de grade terminés, indexés par apprenant |
| `outbox_messages`, `inbox_messages` (et leurs tables `_consumers`) | La messagerie |
