# Diffusion en détail

Cette page décrit le fonctionnement de [Diffusion](diffusion.md) : la connexion à LinkedIn, la publication, les états
d'un post et les erreurs. Les raisons de ces choix sont dans l'[ADR 0014](../adr/0014-publication-linkedin-par-api-officielle.md).

## Le module

Diffusion suit la structure des autres modules (Domain, Application, Infrastructure, Presentation,
IntegrationEvents), avec son schéma `diffusion`. Il ne référence aucun autre module, ni l'interface : l'image de la
question du jour lui vient de l'hôte, par `IQuestionOfTheDayCardSource`, que l'hôte implémente avec le moteur d'image
du site ([ADR 0013](../adr/0013-image-de-la-question-du-jour.md)). Les mails passent par `IEmailSender`, commun au
site.

```mermaid
flowchart LR
    subgraph host["Hôte DotDojo.Api"]
        src["QuestionOfTheDayCardSource<br/>(moteur d'image du site)"]
        mail["IEmailSender<br/>Log ou Brevo"]
    end
    subgraph diff["Module Diffusion"]
        jobs["Tâches Quartz<br/>publication, vérification du jeton"]
        app["PublishQuestionOfTheDayCommand<br/>CheckLinkedInTokenExpiryCommand<br/>ConnectLinkedInCommand"]
        mgmt["Pages de gestion<br/>port 8081 seulement"]
    end
    db[("schéma diffusion")]
    li["LinkedIn"]

    jobs --> app
    mgmt --> app
    app -- "IQuestionOfTheDayCardSource" --> src
    app -- "alertes" --> mail
    app --> db
    app -- "OAuth, Images API, Posts API" --> li
```

### Objets principaux

| Objet | Rôle |
|---|---|
| `DiffusionPost` | Le post d'un jour sur un canal : langue, état, identifiant LinkedIn, erreur. Un seul par jour et par canal. |
| `PostStatus` | `Planned`, `Published`, `Failed` ou `DryRun`. |
| `LinkedInConnection` | La connexion à LinkedIn : l'auteur, le jeton chiffré, son expiration et l'heure de l'alerte. |
| `PublishQuestionOfTheDayCommand` | Prépare et publie (ou essaie) le post d'un jour. |
| `CheckLinkedInTokenExpiryCommand` | Vérifie l'expiration du jeton et envoie l'alerte de J-7, une fois. |
| `ConnectLinkedInCommand` | Échange le code de LinkedIn contre un jeton et l'enregistre, chiffré. |
| `PostCommentary`, `LittleText` | Le texte du post, et son échappement au format « little text » de LinkedIn. |
| `PublishQuestionOfTheDayJob`, `CheckLinkedInTokenExpiryJob` | Les deux tâches Quartz. |

### Schéma `diffusion`

| Table | Contenu |
|---|---|
| `posts` | Un post par jour et par canal (index unique sur `question_day`, `channel`) |
| `connections` | La connexion à LinkedIn, une ligne par canal, le jeton chiffré |
| `data_protection_keys` | Le trousseau ASP.NET Core Data Protection propre à Diffusion |

## La connexion à LinkedIn (OAuth 2.0)

Le flux à code d'autorisation, sur le port de gestion seulement. Le navigateur passe par un tunnel SSH qui garde 8081
comme port local.

```mermaid
sequenceDiagram
    autonumber
    actor P as Propriétaire
    participant N as Navigateur
    participant G as Pages de gestion<br/>(port 8081)
    participant L as LinkedIn
    participant D as diffusion.connections

    P->>N: http://localhost:8081/diffusion/linkedin
    N->>G: GET /diffusion/linkedin
    G-->>N: état de la connexion, « Se reconnecter »
    N->>G: GET /diffusion/linkedin/connect
    G->>G: state aléatoire (256 bits), gardé 10 min en mémoire
    G-->>N: 302 vers LinkedIn, cookie du state chiffré
    N->>L: /oauth/v2/authorization (openid profile w_member_social)
    L-->>N: 302 vers /diffusion/linkedin/callback?code=…&state=…
    N->>G: GET /diffusion/linkedin/callback
    G->>G: cookie = state de l'adresse, state connu, à usage unique
    G->>L: POST /oauth/v2/accessToken (code, identifiant, secret)
    L-->>G: jeton, valable 60 jours
    G->>L: GET /v2/userinfo
    L-->>G: sub → urn:li:person:{sub}
    G->>D: auteur, jeton chiffré, expiration
    G-->>N: « Connexion réussie », nouvelle date d'expiration
```

- Sur le port public, toutes ces adresses répondent 404, même avec un en-tête `Host` qui nomme le port de gestion : la
  route vérifie aussi le port local de la connexion TCP.
- Un `state` absent, différent, inconnu, expiré ou rejoué donne une page d'erreur (400) ; aucun code ne part chez
  LinkedIn.
- Ni le jeton, ni le code, ni le secret de l'application n'apparaissent dans un journal.

## La publication

La tâche de publication tourne sur `Diffusion:LinkedIn:Schedule`. Le bouton « Publier pour de vrai » suit le même
chemin, après sa page de confirmation ; le bouton « Essai » s'arrête à l'écriture sur disque.

```mermaid
sequenceDiagram
    autonumber
    participant Q as Quartz
    participant T as PublishQuestionOfTheDayJob
    participant H as Commande de publication
    participant D as diffusion.posts
    participant C as Moteur d'image (hôte)
    participant L as LinkedIn
    participant M as IEmailSender

    Q->>T: mardi et jeudi, 08:30
    T->>T: Enabled ? sinon rien
    T->>H: jour UTC, langue, DryRun
    H->>D: ligne du jour ?
    alt déjà Planned, Published ou Failed (ou DryRun pour un essai)
        H-->>T: AlreadyHandled, rien n'est envoyé
    else
        H->>C: image de la question du jour
        C-->>H: PNG, thème, niveau, format
        H->>D: réserve le jour : Planned (index unique)
        alt mode essai
            H->>H: requête au journal, PNG et JSON sur disque
            H->>D: DryRun
        else publication réelle
            H->>L: POST /rest/images?action=initializeUpload
            L-->>H: URN de l'image, adresse d'envoi
            H->>L: PUT du PNG
            loop jusqu'à AVAILABLE (403 : délai fixe)
                H->>L: GET /rest/images/{urn}
            end
            H->>L: POST /rest/posts
            alt 201 avec x-restli-id
                L-->>H: identifiant du post
                H->>D: Published, urn:li:share:…
            else échec
                H->>D: Failed, raison
                H->>M: « le post n'est pas parti » ou « est peut-être parti »
            end
        end
    end
```

Chaque appel à LinkedIn porte `Authorization: Bearer`, `LinkedIn-Version` (`Diffusion:LinkedIn:ApiVersion`) et
`X-Restli-Protocol-Version: 2.0.0`. Le corps du post : `author`, `commentary` (au format little text),
`visibility: PUBLIC`, `distribution.feedDistribution: MAIN_FEED`, `content.media` (l'URN de l'image et son
`altText`), `lifecycleState: PUBLISHED`.

### Le texte du post

- En français ou en anglais (`Diffusion:LinkedIn:Language`), tiré des ressources du module : le thème, le niveau,
  une invitation à répondre, le lien `{DotDojo:PublicBaseUrl}/question-du-jour?src=linkedin` (`/en/question-du-jour`
  en anglais), et trois hashtags au plus. Jamais la réponse.
- Les caractères réservés du format little text (`\ | { } @ [ ] ( ) < > # * _ ~`) sont échappés : sans cela, LinkedIn
  tronque ou refuse le post. Les hashtags sont écrits dans la forme du format, `{hashtag|\#|dotnet}`.

### Le mode essai

Avec `Diffusion:LinkedIn:DryRun` à `true` (le défaut), ou par le bouton « Essai », rien ne part : le module n'a même
pas besoin d'une connexion. Il écrit :

- au journal, la requête qui aurait été envoyée (adresse, en-têtes de version et corps, sans jeton) :
  `LinkedIn dry run for {Day}, nothing sent: POST https://api.linkedin.com/rest/posts with LinkedIn-Version …`
- dans `Diffusion:LinkedIn:DryRunOutputDirectory`, l'image et le corps de la requête :
  `dotdojo-linkedin-2026-12-15-fr-paysage.png` et `.json` (`carre` quand le moteur choisit le format carré).

### Les réessais

Polly réessaie seulement sur un 429 ou un 5xx, trois fois au plus, en respectant `Retry-After` jusqu'à une minute. La
création du post n'est réessayée que sur un 429 : après un 5xx, un délai dépassé ou une connexion coupée, le post
existe peut-être, et il n'est jamais renvoyé. Chaque appel a trente secondes au plus.

## Les états d'un post

```mermaid
stateDiagram-v2
    [*] --> Planned: le jour est réservé
    Planned --> DryRun: essai écrit
    Planned --> Published: LinkedIn répond 201
    Planned --> Failed: jeton absent ou refusé, erreur LinkedIn
    DryRun --> Planned: publication réelle du même jour
    Published --> [*]
    Failed --> [*]
```

| État | Sens | Une relance du même jour |
|---|---|---|
| `Planned` | Le jour est réservé, le post est en route ; ou l'exécution s'est arrêtée en route. | Ne fait rien. |
| `DryRun` | Essai fait : requête au journal, image et requête sur disque, rien envoyé. | Un essai ne fait rien ; une publication réelle reprend la ligne. |
| `Published` | LinkedIn a accepté le post ; son identifiant (`urn:li:share:…`) est gardé. | Ne fait rien. |
| `Failed` | Le post n'est pas parti, ou son issue est inconnue ; la raison est gardée. | Ne fait rien. Un post manquant se rattrape à la main. |

La reprise d'un jour `DryRun` est une mise à jour conditionnelle en base : de deux publications simultanées, une seule
part.

## Les erreurs

Les codes vont au journal, dans la colonne `error` et dans les alertes. Aucun ne cite un jeton, un code ou un secret.

| Code | Cause | Ce qu'il faut faire |
|---|---|---|
| `Diffusion.LinkedIn.NotConnected` | Personne ne s'est encore connecté. | Se connecter par la page de gestion. |
| `Diffusion.LinkedIn.TokenExpired` | Le jeton a dépassé ses 60 jours. | Se reconnecter. |
| `Diffusion.LinkedIn.TokenUnreadable` | Le jeton ne se déchiffre plus (trousseau perdu). | Se reconnecter. |
| `Diffusion.LinkedIn.TokenRefused` | LinkedIn refuse le jeton (401) : expiré avant l'heure ou révoqué. | Se reconnecter. |
| `Diffusion.LinkedIn.RateLimited` | LinkedIn limite les appels (429), réessais épuisés. | Attendre ; publier à la main si besoin. |
| `Diffusion.LinkedIn.ServerError` | LinkedIn répond 5xx, réessais épuisés. | Publier à la main si besoin. |
| `Diffusion.LinkedIn.Refused` | Une autre erreur 4xx (400, 403…). | Lire le journal : version d'API, droits de l'application. |
| `Diffusion.LinkedIn.ImageNotAvailable` | L'image n'est pas devenue `AVAILABLE` à temps. | Augmenter `ImageAvailabilityAttempts` ou `ImageAvailabilityDelay`. |
| `Diffusion.LinkedIn.ImageProcessingFailed` | LinkedIn n'a pas pu traiter l'image. | Vérifier l'image du jour en mode essai. |
| `Diffusion.LinkedIn.PostOutcomeUnknown` | La création est partie, sa réponse s'est perdue : le post existe peut-être. | Vérifier le profil ; ne rien renvoyer si le post y est. |
| `Diffusion.LinkedIn.Unreachable` | LinkedIn injoignable, ou réponse illisible, pendant la connexion ou avant la création du post. | Recommencer la connexion ; publier à la main si besoin. |
| `Diffusion.LinkedIn.NotConfigured` | L'identifiant ou le secret de l'application manque. | Fournir `Diffusion__LinkedIn__ClientId` et `Diffusion__LinkedIn__ClientSecret`. |
| `Diffusion.DryRunFailed` | L'essai n'a pas pu écrire ses fichiers. | Vérifier `DryRunOutputDirectory` et ses droits. |

Un jeton absent, expiré, illisible ou refusé fait passer le jour à `Failed` sans réessai, et un mail part. Sans
question du jour (banque vide), rien n'est réservé : la prochaine exécution publiera.

## Les alertes

Par `IEmailSender`, au destinataire `Email:DefaultTo`, en français puis en anglais :

- **J-7** : la vérification quotidienne (`Diffusion:LinkedIn:ExpiryCheckSchedule`, 08:00) envoie un mail une fois par
  jeton, à sept jours ou moins de son expiration. Un envoi raté est retenté le lendemain.
- **Post bloqué ou échoué** : la raison, et ce qu'il faut faire (se reconnecter, vérifier le profil).

En production, `Email:Provider` vaut `Brevo` : l'envoi passe par l'API HTTP de Brevo, le port SMTP sortant n'étant pas
ouvert depuis l'hôte de production. Par défaut, `Log` écrit le destinataire et le sujet au journal, sans rien
envoyer.

## La configuration

Tous les réglages, avec leurs défauts, sont dans la [configuration](../reference/configuration.md#diffusion) :
`Diffusion:LinkedIn` (interrupteur, mode essai, calendrier, fuseau, langue, version de l'API, dossier des essais,
attente de l'image, adresse de rappel), `Diffusion:Management:Port`, et la section `Email`. L'identifiant et le secret
de l'application LinkedIn viennent de l'environnement seulement. Une valeur hors bornes arrête l'hôte au démarrage.

## Les tests

- **Unitaires** : l'échappement little text, le texte des posts, les règles d'état, la politique de réessai, l'absence
  du jeton dans les journaux.
- **D'intégration**, contre SQL Server (Testcontainers) et un faux LinkedIn (WireMock.Net et un handler simulé) :
  connexion, `state` rejoué, 404 sur le port public, publication, 401, 429, image jamais disponible, relance du même
  jour, publications simultanées.
- **L'exécution planifiée en mode essai** : la vraie banque importée, `Enabled` et `DryRun` à `true`, la tâche
  déclenchée par le planificateur Quartz ; le test vérifie la ligne `DryRun`, le PNG, le JSON et la ligne de journal,
  et qu'aucun appel n'atteint LinkedIn.

Aucun test, ni la CI, n'appelle le vrai LinkedIn.
