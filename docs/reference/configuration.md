# Configuration

Chaque réglage se lit dans `appsettings.json` et `modules.{module}.json`. Une variable d'environnement le remplace :
les `:` deviennent `__` (`Widget:AllowedOrigins:0` → `Widget__AllowedOrigins__0`).

## Hôte

| Réglage | Défaut | Rôle |
|---|---|---|
| `ConnectionStrings:Database` | *(vide)* | Chaîne de connexion SQL Server. Obligatoire. |
| `Widget:AllowedOrigins` | `https://maconsult.ltd` | Sites autorisés à afficher le widget (CORS). Une entrée par index. |
| `Widget:PermitPerMinute` | `60` | Appels du widget par minute et par adresse IP. |
| `Site:SourceCodeUrl` | `https://github.com/jock0/dotdojo` | Lien « code source » du site. |
| `Site:DocumentationUrl` | `https://jock0.github.io/dotdojo/` | Lien « documentation » du site. |
| `ASPNETCORE_ENVIRONMENT` | `Production` dans l'image | `Development` active OpenAPI et la création des schémas au démarrage. |
| `ASPNETCORE_HTTP_PORTS` | `8080` dans l'image | Port d'écoute. |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` dans l'image | Prend en compte `X-Forwarded-For` et `X-Forwarded-Proto`. |

## Modules

| Réglage | Défaut | Rôle |
|---|---|---|
| `{Module}:Outbox:IntervalInSeconds` | `10` | Fréquence de publication de l'outbox. |
| `{Module}:Outbox:BatchSize` | `50` | Messages publiés par passage. |
| `{Module}:Inbox:IntervalInSeconds` | `10` | Fréquence de traitement de l'inbox. |
| `{Module}:Inbox:BatchSize` | `50` | Messages traités par passage. |
| `Sessions:Exams:CloseIntervalInSeconds` | `30` | Fréquence de clôture des examens expirés. |

`{Module}` vaut `Questions`, `Sessions` ou `Progression`. Les fichiers `modules.*.json` passent avant les secrets
utilisateur, les variables d'environnement et la ligne de commande : ces trois sources ont le dernier mot.

## Journaux

Serilog, configuré dans la section `Serilog`. L'image écrit en JSON compact sur la sortie standard.
