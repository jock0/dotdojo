# Glossaire

| Terme | Sens | Dans le code |
|---|---|---|
| **Thème** | Le sujet d'une question : EF Core, C#, événements Scrum… | `Theme`, clé `dotnet.efcore` |
| **Niveau** | La difficulté d'une question : Junior, Medior, Senior, Expert | `QuestionLevel` |
| **Kata** | Une série courte de questions sur un thème, corrigée à chaque réponse | `QuizSession`, mode kata |
| **Examen** | L'examen de grade d'une ceinture : les cinq familles, corrigé à la fin ; chronométré pour la noire seulement | `QuizSession`, mode examen, `Grade` |
| **Préparation** | Par famille, le taux de réussite des 20 dernières réponses aux niveaux de l'examen visé (0 % sous 5 réponses), puis la moyenne pondérée | `ReadinessPercent`, `FamilyReadiness` |
| **Mode Dojo** | Le mode par défaut : les katas comptent et ne proposent que les niveaux de l'examen visé et les niveaux inférieurs | `GradeExams.KataLevels`, cookie `dotdojo.mode` |
| **Mode libre** | Tous les niveaux ouverts, rien de compté : ni préparation, ni maîtrise, ni question à revoir, ni examen | `SiteMode`, `FreeMode`, kata sans `LearnerId` |
| **Question à revoir** | Une question dont la dernière réponse était fausse | `QuestionToReviewResponse` |
| **Identifiant anonyme** | Un GUID tiré par le navigateur à la première visite, gardé dans son `localStorage` | `LearnerId` |
| **Copie locale** | Ce que Sessions garde des questions, tenu à jour par les événements de Questions | `SessionQuestion` |
| **Outbox** | La table où un module range ses événements, dans la même transaction que ses données | `outbox_messages` |
| **Inbox** | La table où un module note les événements reçus, pour ne les traiter qu'une fois | `inbox_messages` |

« Kata » est un mot de l'interface. Dans le code, l'agrégat garde un nom technique : `QuizSession`.
