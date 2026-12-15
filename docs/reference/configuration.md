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

## Diffusion

Publication de la question du jour sur LinkedIn, dans `modules.diffusion.json`.

| Réglage | Défaut | Rôle |
|---|---|---|
| `Diffusion:LinkedIn:Enabled` | `false` | Interrupteur général. À `false`, la tâche n'est pas planifiée. |
| `Diffusion:LinkedIn:DryRun` | `true` | Mode essai : la tâche prépare le post, journalise la requête qui serait envoyée (sans jeton), écrit l'image et la requête sur disque, et n'envoie rien. Il ne demande pas de connexion à LinkedIn. À `false`, la tâche publie pour de bon, y compris un jour déjà essayé ; sans jeton valide, ou si LinkedIn refuse, le jour passe en échec et une alerte part. Sur la page de gestion, « Essai » et « Publier pour de vrai » ignorent ce réglage. |
| `Diffusion:LinkedIn:Schedule` | `0 30 8 ? * TUE,THU` | Expression cron Quartz : mardi et jeudi à 08:30. |
| `Diffusion:LinkedIn:TimeZone` | `Europe/Brussels` | Fuseau de `Schedule`. |
| `Diffusion:LinkedIn:Language` | `fr` | Langue du texte et de l'image : `fr` ou `en`. |
| `Diffusion:LinkedIn:ApiVersion` | `202611` | Version mensuelle de l'API LinkedIn (en-tête `LinkedIn-Version`), au format AAAAMM. |
| `Diffusion:LinkedIn:DryRunOutputDirectory` | *(vide)* | Dossier des fichiers du mode essai ; vide : `dotdojo-diffusion` dans le dossier temporaire. |
| `Diffusion:LinkedIn:ExpiryCheckSchedule` | `0 0 8 * * ?` | Expression cron Quartz de la vérification quotidienne du jeton : à sept jours de son expiration, un mail d'alerte part, une fois par jeton. |
| `Diffusion:LinkedIn:RedirectUri` | *(vide)* | Adresse de rappel déclarée dans l'application LinkedIn ; vide : `http://localhost:{Diffusion:Management:Port}/diffusion/linkedin/callback`. |
| `Diffusion:LinkedIn:ImageAvailabilityAttempts` | `10` | Nombre de lectures de l'état de l'image envoyée avant d'abandonner (le jour passe en échec), de 1 à 60. |
| `Diffusion:LinkedIn:ImageAvailabilityDelay` | `00:00:03` | Attente entre deux lectures de l'état de l'image, une minute au plus. |
| `Diffusion:LinkedIn:ImageReadyFallbackDelaySeconds` | `10` | Attente fixe avant de publier quand LinkedIn refuse de lire l'état de l'image (403, jeton `w_member_social` seul), de 0 à 120 secondes. |
| `Diffusion__LinkedIn__ClientId`, `Diffusion__LinkedIn__ClientSecret` | *(aucun)* | Identifiants de l'application LinkedIn. Secrets : variables d'environnement seulement, jamais dans un fichier du dépôt ni dans un journal. |
| `Diffusion:Management:Port` | *(aucun)* | Port de gestion, 8081 en production : les pages de connexion à LinkedIn ne répondent que sur lui, jamais sur le port public. Sans port, elles n'existent pas. À publier sur `127.0.0.1` seulement ([ADR 0014](../adr/0014-publication-linkedin-par-api-officielle.md)). |

Une fois activée, la configuration est vérifiée au démarrage : une expression cron, un fuseau, une langue, une
version, une adresse de rappel ou une attente de l'image hors bornes arrête l'hôte.

## Mails

Alertes envoyées au propriétaire du site, section `Email` de `appsettings.json`.

| Réglage | Défaut | Rôle |
|---|---|---|
| `Email:Provider` | `Log` | `Log` : le destinataire et le sujet vont au journal, rien n'est envoyé. `Brevo` : envoi par l'API HTTP de Brevo. |
| `Email:From`, `Email:FromName` | `info@maconsult.ltd`, `DotDojo` | Expéditeur. |
| `Email:DefaultTo` | `info@maconsult.ltd` | Destinataire d'un message qui n'en nomme pas. |
| `Email__Brevo__ApiKey` | *(aucun)* | Clé de l'API Brevo, envoyée dans l'en-tête `api-key`. Secret : variable d'environnement seulement, jamais journalisée. |

## Journaux

Serilog, configuré dans la section `Serilog`. L'image écrit en JSON compact sur la sortie standard.
