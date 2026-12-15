# Configuration

Chaque réglage se lit dans `appsettings.json` et `modules.{module}.json`. Une variable d'environnement le remplace :
les `:` deviennent `__` (`Widget:AllowedOrigins:0` → `Widget__AllowedOrigins__0`).

## Hôte

| Réglage | Défaut | Rôle |
|---|---|---|
| `ConnectionStrings:Database` | *(vide)* | Chaîne de connexion SQL Server. Obligatoire. |
| `Widget:AllowedOrigins` | `https://maconsult.ltd` | Sites autorisés à afficher le widget (CORS). Une entrée par index. Leurs réponses sont comptées sous leur nom, et leur nom est accepté dans `?src=` ([ADR 0012](../adr/0012-comptage-anonyme-question-du-jour.md)). |
| `Widget:PermitPerMinute` | `60` | Appels du widget, et de l'image de la question du jour, par minute et par adresse IP. |
| `Widget:AnswersPerMinute` | `10` | Réponses à la question du jour par minute et par adresse IP, comptées en mémoire seulement. |
| `Site:SourceCodeUrl` | `https://github.com/jock0/dotdojo` | Lien « code source » du site. |
| `Site:DocumentationUrl` | `https://jock0.github.io/dotdojo/` | Lien « documentation » du site. |
| `DotDojo:PublicBaseUrl` | `https://dotdojo.maconsult.ltd` | Adresse publique du site, celle qu'il écrit pour qu'on la recopie : extraits « Mets-la sur ton site » de la page Question du jour, et, sans le schéma, pied de l'image de la question du jour. Jamais lue dans la requête (`Host`). Adresse absolue en `http` ou `https`, vérifiée au démarrage. Remplace `Site:SiteAddress`. |
| `ASPNETCORE_ENVIRONMENT` | `Production` dans l'image | `Development` active OpenAPI et la création des schémas au démarrage. |
| `ASPNETCORE_HTTP_PORTS` | `8080` dans l'image | Port d'écoute. |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` dans l'image | Prend en compte `X-Forwarded-For` et `X-Forwarded-Proto`. |

## Modules

| Réglage | Défaut | Rôle |
|---|---|---|
| `{Module}:Outbox:IntervalInSeconds` | `1` | Fréquence de publication de l'outbox. |
| `{Module}:Outbox:BatchSize` | `50` | Messages publiés par passage. |
| `{Module}:Inbox:IntervalInSeconds` | `1` | Fréquence de traitement de l'inbox. |
| `{Module}:Inbox:BatchSize` | `50` | Messages traités par passage. |
| `Sessions:Exams:CloseIntervalInSeconds` | `30` | Fréquence de clôture des examens expirés. |

`{Module}` vaut `Questions`, `Sessions` ou `Progression`. Les fichiers `modules.*.json` passent avant les secrets
utilisateur, les variables d'environnement et la ligne de commande : ces trois sources ont le dernier mot.

## Journaux

Serilog, configuré dans la section `Serilog`. L'image écrit en JSON compact sur la sortie standard.
