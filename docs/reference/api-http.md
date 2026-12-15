# API HTTP et ligne de commande

## API

Toutes les adresses sont sous `/api`. `learnerId` est l'identifiant anonyme du navigateur : facultatif, sans lui rien
n'est retenu. `level` vaut `Junior`, `Medior`, `Senior` ou `Expert` : facultatif, sans lui tous les niveaux.

| Méthode | Adresse | Effet |
|---|---|---|
| `GET` | `/api/themes` | Les thèmes et leur nombre de questions, en tout et par niveau |
| `POST` | `/api/katas` | Démarre un kata : `themeCode`, `questionCount`, `learnerId`, `level`. Renvoie `201` et l'adresse du kata. Avec `learnerId` (Mode Dojo), un niveau au-dessus de la ceinture est refusé (`409`, `Katas.LevelLocked`) et, sans `level`, seuls les niveaux ouverts sont tirés. Avec le cookie `dotdojo.mode=libre`, `learnerId` est ignoré : rien n'est compté, tous les niveaux sont ouverts |
| `GET` | `/api/katas/{id}` | La question suivante (jamais la bonne réponse) et les réponses déjà données |
| `POST` | `/api/katas/{id}/answers` | Répond : `questionId`, `selectedKeys`. Renvoie la correction et l'explication |
| `POST` | `/api/katas/{id}/skips` | Passe une question : elle revient en fin de kata |
| `POST` | `/api/katas/{id}/review` | Kata terminé : nouveau kata avec ses questions ratées |
| `GET` | `/api/exams/{id}` | Un examen de grade : questions (avec leur thème, pour le détail par famille), réponses choisies, temps restant ; la correction à la fin |
| `PUT` | `/api/exams/{id}/answers/{questionId}` | Enregistre, remplace ou efface (liste vide) une réponse ; refusé après l'heure de fin |
| `POST` | `/api/exams/{id}/finish` | Termine l'examen |
| `GET` | `/api/questions/summaries?ids=…` | Énoncé, thème et niveau de questions données |
| `POST` | `/api/grade-exams` | Démarre l'examen de grade d'une ceinture, le seul examen : `learnerId`, `grade` (`Yellow` à `Black`). Il se joue ensuite par `/api/exams/{id}` ; `grade` et, à la fin, `passed` y figurent, et `remainingSeconds` est nul sans chrono ([ADR 0011](../adr/0011-ceinture-globale-par-examen-de-grade.md)). Il n'y a plus d'examen sur un thème. Refusé en mode libre (cookie `dotdojo.mode=libre` : `409`, `Grades.FreeMode`) |
| `GET` | `/api/learners/{learnerId}/belt` | La ceinture gagnée par examen (`White` pour un inconnu) : ce que porte le sensei de chaque page |
| `GET` | `/api/learners/{learnerId}/progress` | La progression d'un apprenant : ceinture, maîtrise par famille et par thème, état des cinq grades, questions à revoir |
| `GET` | `/api/widget/question-of-the-day?lang=fr` | La question du jour et sa correction (CORS limité) |
| `POST` | `/api/widget/answer` | Compte une réponse à la question du jour, sans rien garder du visiteur : `questionId`, `date` (le `day` de la question : aujourd'hui ou hier), `option` (`B`, ou `A,C`), `source` (le `?src=` de la page, ignoré pour un autre site). Renvoie le détail du jour : réponses, bonnes réponses, par option et par site. `400` pour une autre question, une option inconnue ou un jour plus ancien ; 10 appels par minute et par adresse ([ADR 0012](../adr/0012-comptage-anonyme-question-du-jour.md)) |
| `GET` | `/api/widget/stats?days=7` | Les totaux du compteur sur 1 à 30 jours : par jour, par source et canal (une ligne par couple), nombre de sources externes (`sites` : toutes sauf la page de DotDojo), question la plus ratée, réponses d'aujourd'hui (total et par site, `today.sources`). Sans le détail par option. En cache cinq minutes, vidé par une nouvelle réponse ; la page Question du jour lit le même cache |
| `GET` | `/health` | Répond si la base répond |

Exemple : un kata de 5 questions sur EF Core.

```bash
curl -i -X POST http://localhost:8080/api/katas -H "Content-Type: application/json" \
  -d '{"themeCode":"dotnet.efcore","questionCount":5,"level":"Senior"}'
```

## Ligne de commande

L'exécutable de l'hôte (`dotnet run --project src/API/DotDojo.Api --` en local, l'image en production) accepte un
verbe ; sans verbe, il lance le site.

| Verbe | Effet |
|---|---|
| `migrate-database` | Crée ou met à jour les trois schémas |
| `import-questions <dossier>` | Charge ou met à jour les questions d'un dossier |
| `republish-questions` | Republie toute la banque vers Sessions |
