# DotDojo — règles du dépôt

Plateforme communautaire et gratuite de révision aux entretiens .NET et à la certification Scrum (PSM), par QCM.
Projet vitrine de M.A CONSULT SRL. La qualité de lecture compte autant que le fonctionnement.

## Architecture

- **Monolithe modulaire** (.NET 10), un seul déploiement. Voir `docs/architecture.md` et `docs/adr/`.
- Modules : `Questions`, `Sessions`, `Progression` (MVP) ; `Identity`, `Notifications` (V1) ; `Bookify`, `Evently` (plus tard).
- Chaque module : projets `Domain`, `Application`, `Infrastructure`, `Presentation`, `IntegrationEvents`.
- **Un module ne référence jamais un autre module**, sauf son projet `*.IntegrationEvents`. Vérifié par les tests
  d'architecture : ne jamais les affaiblir pour faire passer un build.
- Un schéma SQL Server par module (`questions`, `sessions`, `progression`, `users`, `notifications`).
- Persistance : EF Core partout, **Dapper** pour les lectures de `Progression`.
- Communication inter-modules : événements d'intégration uniquement, via **outbox** (écriture dans la transaction) et
  **inbox** (idempotence côté consommateur). Bus en mémoire au MVP, RabbitMQ en V1 sans changer le code métier.
- Contrats d'événements : `record` immuables ; changement cassant = nouveau type (`QuizCompletedV2`).
- MassTransit **v8** uniquement. MediatR : version du template.

## Front

- Blazor Web App : SSR statique pour les pages publiques, Interactive Server pour les sessions, Interactive
  WebAssembly pour l'administration (V1).
- Pas de bibliothèque de composants (MudBlazor, Fluent) : CSS isolé par composant + variables de `docs/charte.md`.
- Widget « question du jour » : Blazor Custom Element **et** web component natif JS (deux variantes).
- Textes de l'interface : tutoiement, FR et EN.

## Contenu

- Questions au format `docs/question-format.md`, dans `content/questions/`.
- Contenu **original** uniquement. Jamais de copie de scrum.org, d'un simulateur existant, d'un livre ou d'un site
  concurrent. Le Scrum Guide 2020 (CC BY-SA 4.0) peut être cité comme source.
- Licence : code MIT ; contenu des questions CC BY-SA 4.0.

## Sécurité et dépôt public

- Dépôt public : **aucun secret, aucune adresse IP, aucun nom d'hôte ni détail d'infrastructure privée**, ni dans le
  code ni dans l'historique.
- Secrets via variables d'environnement ou `dotnet user-secrets` ; `appsettings.Production.json` hors dépôt.
- Commits signés GPG.

## Tests et CI

- Tests : xUnit 2.9.3 (pas de migration sans besoin). Unitaires, architecture et composants sans Docker ; intégration
  avec Testcontainers (SQL Server), Docker requis.
- La CI lance la mise en forme (`dotnet format --verify-no-changes`), la compilation (avertissements = erreurs), les
  tests sans Docker, la validation des questions et un scan de secrets de tout l'historique. Les tests d'intégration
  tournent en local avant chaque PR.
- Ne jamais retirer, ignorer ou affaiblir un test pour faire passer la CI.

## Commandes

- Build : `dotnet build` · Tests : `dotnet test`
- Documentation : `dotnet tool restore`, puis `dotnet docfx docs/docfx.json --serve` (règles dans
  `docs/analyses/documentation-regles.md`)
- Base locale : `docker compose up -d --wait` (SQL Server 2022 Express ; mot de passe SA dans `.env`, hors dépôt)
- Chaîne de connexion : `dotnet user-secrets --project src/API/DotDojo.Api set "ConnectionStrings:Database" "<...>"`
- Import des questions : `dotnet run --project src/API/DotDojo.Api -e ASPNETCORE_ENVIRONMENT=Development -- import-questions "$PWD/content/questions"`
  (chemin absolu : `dotnet run` se place dans le dossier du projet)
- Republier la banque vers les autres modules : même commande avec `-- republish-questions`, puis lancer l'API pour
  vider l'outbox
- Validation du contenu : `python3 tools/validate-questions.py`
- Migration EF Core : `dotnet tool restore`, puis `dotnet ef migrations add <Nom> --project src/Modules/<Module>/DotDojo.Modules.<Module>.Infrastructure --startup-project src/API/DotDojo.Api --context <Module>DbContext -o Database/Migrations`

## Méthode

- Toute décision structurante = un ADR dans `docs/adr/NNNN-titre.md` (contexte, décision, alternatives, conséquences).
- Petits commits, un sujet par commit, message en anglais à l'impératif.
