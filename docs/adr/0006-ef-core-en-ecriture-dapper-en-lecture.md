# ADR 0006 — EF Core pour écrire, Dapper pour lire la progression

## Contexte

Progression reçoit chaque réponse et chaque kata terminé. Les écritures sont de simples ajouts. Les lectures sont des
agrégats : comptes par thème, taux de réussite sur les dernières réponses, dernière réponse de chaque question.

## Décision

- **Écriture avec EF Core** : le journal (`learner_answers`, `completed_katas`) est écrit dans la même transaction
  que l'inbox. Aucun score n'est stocké.
- **Lecture avec Dapper** : trois requêtes en un aller-retour (`QueryMultipleAsync`), avec des fonctions de
  fenêtrage (`ROW_NUMBER() OVER (PARTITION BY …)`).
- Un index `(learner_id, theme_code, answered_on_utc)` sert les lectures ; un index unique
  `(session_id, question_id)` empêche de compter deux fois une réponse.

Écarté :

- **Lectures en LINQ** : les fonctions de fenêtrage s'y expriment mal ; le SQL généré se lit et s'optimise moins
  bien.
- **Scores stockés** : deux vérités à garder cohérentes, et tout l'existant à recalculer si la règle change.

## Conséquences

- La règle de préparation tient dans une requête ; la fenêtre de 20 réponses est une constante (`ReadinessWindow`).
- Les noms de colonnes du SQL ne sont pas vérifiés à la compilation : les tests de bout en bout exécutent ces requêtes
  contre SQL Server.
