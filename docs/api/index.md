# Code

Chaque type public des couches lues par les autres (`Domain`, `Application`, `IntegrationEvents`, `Presentation`
des modules et de `Common`) et de l'interface `DotDojo.Web`, avec une phrase qui dit ce qu'il est ou ce qu'il fait.

Ces pages sont générées à partir des commentaires XML. Le test `PublicTypes_Should_HaveASummary` échoue si un type
public n'a pas son résumé.

| Espace de noms | Contenu |
|---|---|
| `DotDojo.Common.*` | Le socle : résultats et erreurs, commandes et requêtes, événements, endpoints |
| `DotDojo.Modules.Questions.*` | La banque de questions ([Questions](../modules/questions.md)) |
| `DotDojo.Modules.Sessions.*` | Les katas et les examens ([Sessions](../modules/sessions.md)) |
| `DotDojo.Modules.Progression.*` | La progression ([Progression](../modules/progression.md)) |
| `DotDojo.Web.*` | L'interface Blazor et son contrat `IDojoApi` |
