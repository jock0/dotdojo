# ADR 0014 — Publication LinkedIn par l'API officielle

## Contexte

Deux fois par semaine, le module Diffusion publie la question du jour sur le profil LinkedIn du propriétaire du site :
l'image de la question ([ADR 0013](0013-image-de-la-question-du-jour.md)), un texte qui donne le thème et le niveau sans
jamais la réponse, et un lien vers la page. Personne ne prépare le post à la main ; le propriétaire se reconnecte
seulement de temps en temps.

Deux voies existent pour publier sans intervention : un outil tiers de planification de posts, comme Postiz, qui se
connecte lui-même à LinkedIn ; ou l'API officielle de LinkedIn, appelée par DotDojo.

L'API officielle demande un jeton de membre, obtenu par le flux OAuth 2.0 à code d'autorisation (« 3-legged OAuth ») :
le membre se connecte sur linkedin.com, accorde les autorisations `openid profile w_member_social`, et LinkedIn renvoie
son navigateur sur une adresse de rappel du site avec un code, que le site échange contre un jeton. L'auteur des posts,
`urn:li:person:{sub}`, se lit ensuite sur `https://api.linkedin.com/v2/userinfo`.

Quatre contraintes en découlent :

- **La page de connexion et l'adresse de rappel donnent le droit de publier au nom du propriétaire.** Le conteneur sert
  le site public sur le port 8080, derrière un tunnel ouvert sur Internet : ces pages ne doivent jamais y être
  joignables.
- **Le jeton d'un membre dure 60 jours et ne se renouvelle pas tout seul.** Les jetons de rafraîchissement
  programmatiques sont réservés aux partenaires de LinkedIn. Tous les 60 jours, il faut se reconnecter.
- **Un post publié ne se reprend pas.** Une tâche relancée, un double clic ou une réponse perdue ne doivent jamais
  publier deux fois le même jour au nom du membre.
- **Le propriétaire doit être prévenu** quand le jeton approche de sa fin ou qu'un post échoue. Le port SMTP sortant
  n'est pas ouvert depuis l'hôte de production.

Ce document décrit le choix de l'API officielle, la connexion, la garde du jeton, la limite des 60 jours, puis la
publication elle-même : l'envoi de l'image et du post, l'idempotence et la politique de réessai ; enfin
l'ordonnancement de la tâche et l'envoi des alertes.

## Décision

### L'API officielle, appelée par DotDojo

DotDojo publie lui-même par l'API de LinkedIn : la Posts API et l'Images API, avec le produit « Share on LinkedIn »
(autorisation `w_member_social`) et la connexion « Sign In with LinkedIn using OpenID Connect » (`openid profile`).

- **Le post naît là où vit la question.** Le texte, l'image et le lien sont produits par le site, à partir de la
  banque et du moteur d'image, sans repasser par HTTP. Un outil tiers demanderait de lui pousser l'image et le texte
  avant chaque post, ou de les lui faire télécharger.
- **Le droit de publier reste dans DotDojo.** Le jeton est chiffré dans sa base ; aucun autre service ne le garde.
- **Tout est dans le dépôt.** Le format du texte, l'échappement, l'unicité du jour et la politique de réessai se lisent
  et se testent ici, contre un faux LinkedIn ; aucun test ni la CI n'appelle le vrai.
- **Le prix : la mécanique de LinkedIn est à la charge du site**, c'est-à-dire la connexion OAuth, la limite des
  60 jours, la version mensuelle de l'API (`LinkedIn-Version`) et la protection des pages de connexion. La suite de
  ce document la décrit.

### Les pages de connexion sur un port de gestion

- **Un second écouteur Kestrel**, sur le port `Diffusion:Management:Port` (8081 en production). Sans port, le réglage
  par défaut, les pages n'existent pas du tout. Avec un port, l'hôte l'ajoute aux adresses d'écoute : `8080` devient
  `8080;8081` (`ASPNETCORE_HTTP_PORTS`), ou l'adresse est ajoutée à `ASPNETCORE_URLS` en développement.
- **Trois adresses**, en français et sous `/en` en anglais : `/diffusion/linkedin` (l'état de la connexion),
  `/diffusion/linkedin/connect` (le départ vers LinkedIn) et `/diffusion/linkedin/callback` (le rappel, une seule
  adresse, celle que l'application LinkedIn déclare).
- **Deux gardes.** La route exige le port de gestion dans l'en-tête `Host` (`RequireHost("*:8081")`) ; un filtre
  vérifie en plus le port local de la connexion TCP (`HttpContext.Connection.LocalPort`). L'en-tête `Host` vient du
  client et se forge ; le port sur lequel la connexion est arrivée, non. Sur le port public, les trois adresses
  répondent 404, avec la page introuvable du site. Un test d'intégration le vérifie pour chacune, avec un `Host`
  forgé qui nomme le port de gestion.
- **En production**, le port de gestion est publié sur la boucle locale seulement (`-p 127.0.0.1:8081:8081`) et l'on
  y accède par un tunnel SSH vers la machine qui fait tourner le conteneur
  (`ssh -L 8081:127.0.0.1:8081 <machine>`), puis `http://localhost:8081/diffusion/linkedin`. Le port local du tunnel
  doit rester 8081 : c'est lui que nomment l'en-tête `Host` et l'adresse de rappel. Dans le conteneur, Kestrel écoute
  sur toutes les interfaces : les autres conteneurs du même réseau Docker atteignent donc aussi le port de gestion.
  Le mandataire public, lui, ne vise que le port du site.
- **Des pages minimales** : du HTML sans script ni style, chaque valeur encodée, `Cache-Control: no-store`,
  `Referrer-Policy: no-referrer` (l'adresse de rappel porte le code) et une politique de sécurité du contenu à elles,
  `default-src 'none'`. Celle du site force le passage en https (`upgrade-insecure-requests`), ce que l'adresse du
  tunnel n'est pas.

### Le `state` anti-CSRF

- **Aléatoire** : 256 bits tirés par `RandomNumberGenerator`, en base64url, envoyés à LinkedIn dans `state`.
- **À usage unique et de courte durée** : le site garde en mémoire les `state` en attente, dix minutes au plus. Le
  rappel retire le sien, valide ou non : rejoué, il est refusé.
- **Lié au navigateur** : la page de départ pose le cookie `dotdojo.linkedin.state`, qui contient le `state` chiffré
  par ASP.NET Core Data Protection. Il est `HttpOnly`, `Secure` (les navigateurs tiennent `http://localhost` pour un
  contexte sûr), limité à `/diffusion/linkedin`, et dure dix minutes. Il est `SameSite=Lax` et non `Strict` : le
  rappel est une navigation venue de linkedin.com, qui doit l'emporter.
- **Vérifié avant tout** : le rappel lit et efface le cookie, compare son `state` à celui de l'adresse (comparaison à
  temps constant), puis le retire de la mémoire. Un `state` absent, différent, inconnu, déjà utilisé ou expiré donne
  une page d'erreur et un statut 400 ; aucun code ne part chez LinkedIn. Une erreur renvoyée par LinkedIn (`error`,
  quand le membre refuse) n'est lue qu'après.

### L'adresse de rappel en `http://localhost` : ce qui a été vérifié

Par défaut, l'adresse de rappel est `http://localhost:8081/diffusion/linkedin/callback` ; le réglage
`Diffusion:LinkedIn:RedirectUri` en donne une autre.

La documentation de Microsoft sur le flux à code d'autorisation (« LinkedIn 3-Legged OAuth Flow ») dit que l'adresse
doit être absolue, que ses paramètres sont ignorés, qu'elle ne peut pas contenir `#` et qu'elle doit être l'une de
celles que l'application déclare. Elle demande d'ajouter l'adresse de rappel « via HTTPS ». Elle ne dit rien de
`http://localhost` : ni qu'il est accepté, ni qu'il est refusé.

**Non vérifié** : que le portail des développeurs de LinkedIn accepte une adresse `http://localhost`. La question se
tranche en déclarant l'adresse dans l'application. Si elle est refusée, l'écouteur de gestion peut passer en https
avec un certificat (`https://localhost:8081/…`, déclaré par `Diffusion:LinkedIn:RedirectUri`) ; ce n'est pas mis en
œuvre.

### Le jeton, chiffré au repos

- **Une ligne par canal** dans `diffusion.connections` (index unique) : l'auteur, le jeton chiffré, les autorisations
  accordées, l'heure de la connexion, celle de l'expiration et celle de l'alerte d'expiration. Une nouvelle connexion
  remplace le jeton.
- **ASP.NET Core Data Protection**, avec un trousseau propre à Diffusion : ses clés vivent dans
  `diffusion.data_protection_keys` (`PersistKeysToDbContext`), parce que le système de fichiers du conteneur est
  éphémère. Le trousseau du site (antiforgery, circuits Blazor) ne change pas : un module n'a pas à décider où vivent
  les clés de tout le site.
- **Rien dans les journaux** : ni le jeton, ni le code, ni le secret de l'application. Trois sources l'auraient écrit :
  - les lignes « Request starting » d'ASP.NET Core contiennent l'adresse complète, donc le code du rappel : leur
    catégorie, `Microsoft.AspNetCore.Hosting.Diagnostics`, est réglée sur `Warning` (la journalisation des requêtes
    par Serilog garde la méthode, le chemin sans paramètres, le statut et la durée) ;
  - au niveau Trace, la journalisation de `HttpClient` passe la valeur brute de l'en-tête `Authorization` (le jeton)
    en propriété structurée, même quand son message la masque : elle est retirée pour le client de LinkedIn, qui
    journalise lui-même ce qui compte ;
  - un objet écrit au journal par mégarde : le jeton et la commande qui porte le code masquent leur valeur dans
    `ToString`, et d'une erreur de LinkedIn seul son code est gardé.

  Des tests le vérifient : unitaires, avec un journal qui garde toutes les lignes de tous les niveaux et leurs
  valeurs ; d'intégration, à travers Serilog configuré comme en production, les catégories d'ASP.NET Core, de
  `HttpClient` et de Polly ouvertes à tous les niveaux. Le test d'intégration échoue si `Hosting.Diagnostics` revient
  au niveau `Information`.
- **Identifiant et secret de l'application** : variables d'environnement seulement
  (`Diffusion__LinkedIn__ClientId`, `Diffusion__LinkedIn__ClientSecret`), jamais dans un fichier du dépôt ; un test
  le vérifie.
- **Client HTTP typé** pour l'échange du code et `userinfo`, avec Polly : deux réessais, délai exponentiel avec
  gigue, sur les erreurs transitoires seulement (réseau, délai dépassé, 408, 429, 5xx), et dix secondes au plus par
  tentative. Une réponse comme 400 ou 401 est définitive.

### La limite du chiffrement au repos

Le trousseau de Diffusion vit dans la même base que le jeton, et ses clés n'y sont pas chiffrées : aucun certificat ne
les protège. Qui emporte la base entière, ou l'une de ses sauvegardes, emporte les clés avec le jeton, et peut le
déchiffrer.

- **Ce que le chiffrement protège** : une lecture de la table `diffusion.connections` ou de ses colonnes (une requête,
  un outil d'administration, une capture d'écran), les journaux, une exportation partielle qui ne prend pas
  `diffusion.data_protection_keys`. Le jeton n'y apparaît jamais en clair.
- **Ce qu'il ne protège pas** : la base entière, ou une sauvegarde complète.
- **L'option écartée pour l'instant** : chiffrer les clés elles-mêmes (`ProtectKeysWithCertificate`, ou une autre
  méthode `ProtectKeysWith*`), avec un certificat fourni par l'environnement. Les clés et le jeton ne seraient alors
  lisibles qu'avec un secret gardé hors de la base. C'est un secret de plus à fournir, à faire tourner et à
  sauvegarder à part : sans lui, le jeton est perdu, et il faut se reconnecter.
- **La portée réelle** : le jeton n'accorde que `openid profile w_member_social`, c'est-à-dire lire l'identité du
  membre et publier en son nom. Il expire au plus 60 jours après la connexion. Il ne donne ni la messagerie, ni les
  relations, ni le mot de passe du compte. En cas de vol, une nouvelle connexion le remplace, et le membre peut
  retirer l'accès de l'application dans les réglages de son compte LinkedIn.

### La limite des 60 jours

- **L'expiration est gardée** : l'heure de la connexion plus `expires_in` (5 184 000 secondes, 60 jours).
- **Une vérification par jour**, tâche Quartz sur `Diffusion:LinkedIn:ExpiryCheckSchedule` (08:00, Europe/Brussels,
  avant les posts de 08:30). À sept jours ou moins de l'expiration, un mail part par `IEmailSender` au destinataire
  par défaut (`Email:DefaultTo`, info@maconsult.ltd), en français puis en anglais. **Une seule fois par jeton** :
  l'heure d'envoi est enregistrée, et remise à zéro par une nouvelle connexion. Un envoi qui échoue n'est pas compté :
  la vérification du lendemain réessaie.
- **Un avertissement structuré au journal**, chaque jour à partir de sept jours avant l'expiration, avec le nombre de
  jours restants (`DaysLeft`) ; une simple information avant.
- **Jeton absent, expiré ou indéchiffrable au moment de publier** : la tâche s'arrête proprement. Le jour passe à
  l'état `Failed` avec la raison, une alerte part, et rien n'est retenté : l'index unique (jour, canal) bloque toute
  relance du même jour. Le mode essai ne lit jamais le jeton : sans connexion, l'auteur du post reste un marqueur.
- **Se reconnecter avant l'échéance** : tant que le membre est connecté sur linkedin.com et que son jeton est valide,
  LinkedIn saute l'écran de consentement et renvoie aussitôt un nouveau jeton de 60 jours.

### La publication : l'image, puis le post

Hors essai (`Diffusion:LinkedIn:DryRun` à `false`), avec `Diffusion:LinkedIn:Enabled` à `true` et un jeton valide,
la tâche publie. Trois appels à l'Images API, puis un à la Posts API, tous avec `Authorization: Bearer`,
`LinkedIn-Version` (réglage `Diffusion:LinkedIn:ApiVersion`) et `X-Restli-Protocol-Version: 2.0.0` :

1. `POST https://api.linkedin.com/rest/images?action=initializeUpload`, avec `initializeUploadRequest.owner` égal à
   l'auteur (`urn:li:person:{sub}`). La réponse donne l'URN de l'image et une adresse d'envoi.
2. `PUT` du PNG sur cette adresse, avec le jeton (l'Images API le demande pour une image). Le jeton ne part que vers
   une adresse `https` de `linkedin.com` ou d'un de ses sous-domaines ; toute autre adresse fait échouer le post sans
   rien envoyer.
3. `GET /rest/images/{URN encodée}`, jusqu'à l'état `AVAILABLE` : au plus `Diffusion:LinkedIn:ImageAvailabilityAttempts`
   lectures (10 par défaut, de 1 à 60), espacées de `Diffusion:LinkedIn:ImageAvailabilityDelay` (3 secondes par
   défaut, une minute au plus). `PROCESSING_FAILED`, ou des lectures épuisées, font passer le jour à `Failed` avec la
   raison, sans post. Un 403 sur cette lecture n'est pas un échec : voir « La lecture de l'état de l'image » plus bas.
4. `POST /rest/posts` : `author`, `commentary` (le texte au format little), `visibility: PUBLIC`,
   `distribution.feedDistribution: MAIN_FEED`, `targetEntities` et `thirdPartyDistributionChannels` vides,
   `content.media` (l'URN de l'image et sa description `altText`), `lifecycleState: PUBLISHED`,
   `isReshareDisabledByAuthor: false`. LinkedIn répond 201 et donne l'identifiant du post dans l'en-tête
   `x-restli-id` ; il est enregistré, et le jour passe à `Published`.

Tout échec fait passer le jour à `Failed` avec sa raison, et un mail part : « le post n'est pas parti », ou « le post
est peut-être parti » quand la réponse à sa création s'est perdue (voir plus bas). Un 401 dit que LinkedIn refuse le
jeton (expiré avant l'heure prévue, ou révoqué par le membre) : le mail demande de se reconnecter.

Le journal ne garde ni le jeton ni l'adresse d'envoi de l'image (elle est signée) : la journalisation de `HttpClient`
est retirée pour ce client comme pour celui de la connexion, et les messages ne citent que les URN, les étapes et les
statuts. Les mêmes tests que pour la connexion le vérifient, tous niveaux ouverts.

### L'idempotence : un post par jour et par canal

- **Le jour est réservé avant tout envoi.** La ligne (jour, canal) est écrite en base à l'état `Planned` avant le
  premier appel à LinkedIn ; l'index unique (jour, canal) refuse une seconde exécution, même simultanée.
- **`Planned`, `Published` et `Failed` arrêtent tout** : une relance du même jour, essai ou publication réelle, répond
  « déjà traité » et n'appelle pas LinkedIn. `Planned` est aussi l'état d'une exécution arrêtée en route.
- **Un essai n'empêche pas la publication réelle.** Un essai n'a rien envoyé : il n'y a aucun doublon à craindre. La
  publication réelle reprend la ligne `DryRun` : elle passe à `Planned`, puis à `Published` ou `Failed`. La reprise
  est une mise à jour conditionnelle (`UPDATE … SET status = 'Planned' WHERE … AND status = 'DryRun'`) : de deux
  publications concurrentes, une seule trouve la ligne encore à `DryRun` et part ; l'autre répond « déjà traité ». Un
  test d'intégration lance quatre publications simultanées sur un jour d'essai et vérifie qu'un seul
  `POST /rest/posts` atteint le faux LinkedIn. La tâche planifiée avec `DryRun` à `false` reprend de même un jour
  resté à `DryRun`.
- **Un essai est fait une fois par jour** : un second essai sur une ligne `DryRun` répond « déjà traité » et ne réécrit
  ni la ligne ni les fichiers. Le bouton « Essai » suit la même règle que la tâche, sans cas particulier.
- **Un post publié dont l'enregistrement échoue** reste à `Planned` : il n'est pas renvoyé non plus.
- **La création du post n'est jamais réessayée sur une réponse ambiguë.** Un délai dépassé après l'envoi, une
  connexion coupée, une réponse 5xx ou un 201 sans `x-restli-id` laissent ouverte la possibilité que LinkedIn ait créé
  le post. Le jour passe à `Failed` avec l'erreur `Diffusion.LinkedIn.PostOutcomeUnknown`, et le mail demande de
  vérifier le profil. Un post manquant se rattrape à la main ; un doublon publié au nom du membre, non.

### La politique de réessai

Polly, derrière le client HTTP typé de la publication :

- **Seulement sur une réponse 429 ou 5xx**, trois réessais au plus. Jamais sur une erreur réseau ni sur un délai
  dépassé, jamais sur une autre réponse 4xx : un 400, un 401 ou un 403 sont définitifs.
- **`Retry-After` respecté** quand la réponse le donne ; sinon un délai exponentiel avec gigue, à partir d'une
  seconde. Un `Retry-After` de plus d'une minute n'est pas attendu : l'appel échoue aussitôt (`RateLimited`), plutôt
  que de rappeler LinkedIn trop tôt ou de bloquer la tâche.
- **La création du post (`POST /rest/posts`) n'est réessayée que sur un 429** : c'est la seule réponse qui dit que
  LinkedIn n'a pas traité la requête. Un 5xx peut venir après la création.
- **Rien n'est réessayé après une création réussie** : la réponse 201 termine la publication.
- **Trente secondes au plus par appel**, l'envoi de l'image compris.

Le jeton refusé (401) n'est jamais réessayé, ni par Polly ni par la tâche : le jour est en échec, et il faut se
reconnecter.

### Les deux boutons de la page de gestion : « Essai » et « Publier pour de vrai »

- **Des POST sur le port de gestion seulement** (`/diffusion/linkedin/dry-run`, `/diffusion/linkedin/publish`,
  `/diffusion/linkedin/publish/confirm`, et `/en/…`), avec les deux mêmes gardes que les autres pages : 404 sur le
  port public, même avec un en-tête `Host` forgé.
- **Protégés contre la falsification de requête** par le jeton antiforgery d'ASP.NET Core : la page de gestion pose
  son cookie et place le jeton dans un champ caché de chaque formulaire ; un POST sans jeton, avec un jeton forgé ou
  sans le cookie répond 400, avant toute réservation et tout appel à LinkedIn. La politique de sécurité du contenu
  des pages passe de `form-action 'none'` à `form-action 'self'`. Aucune page n'a de script.
- **« Essai »** fait le mode essai pour la question du jour, quel que soit `Diffusion:LinkedIn:DryRun` : la requête au
  journal, l'image et la requête sur disque, une ligne `DryRun`. Il ne demande ni connexion ni `Enabled`, et suit la
  règle d'unicité de la tâche.
- **« Publier pour de vrai »** publie le post du jour, quel que soit `DryRun` : c'est le premier post réel, déclenché
  à la main avant de quitter le mode essai. Il exige `Diffusion:LinkedIn:Enabled` à `true` et une connexion valide ;
  le bouton n'apparaît qu'avec une connexion valide. Il passe par une page de confirmation qui rappelle le jour, la
  langue, le thème, le niveau et le texte du post, sans rien envoyer ni réserver. Son formulaire porte son propre
  jeton antiforgery et une preuve de confirmation : le jour, chiffré par Data Protection, valable dix minutes. Sans
  cette preuve, ou avec celle d'un autre jour, la publication est refusée (400).
- **Les deux respectent l'unicité (jour, canal)** décrite plus haut : un essai le matin n'empêche pas le post réel ; un
  second clic sur « Publier pour de vrai » le même jour répond « déjà traité » (409) et n'appelle pas LinkedIn.

### La lecture de l'état de l'image avec `w_member_social` seul

L'Images API indique qu'un jeton qui n'a que `w_member_social` ne peut pas faire le `GET` de `rest/images` par la
passerelle versionnée (403). Le jeton de DotDojo est dans ce cas.

- **L'attente de l'état `AVAILABLE` reste la règle** : elle vaut dès que LinkedIn répond.
- **Sur un 403 de `GET /rest/images/{urn}`, et sur lui seul**, la publication n'échoue pas : elle attend un délai
  fixe, `Diffusion:LinkedIn:ImageReadyFallbackDelaySeconds` (10 secondes par défaut, de 0 à 120, vérifié au
  démarrage), puis publie. Un avertissement va au journal : « image status not readable (403), fallback delay ».
- **Les autres réponses ne changent pas** : un 401 est un jeton refusé, une autre erreur 4xx fait échouer le jour.
- **Le risque accepté** : une image encore en traitement au moment du post. La documentation de l'ancienne Assets API
  prévient qu'un post créé avant la fin du traitement de son image n'est pas visible. La durée de ce traitement n'est
  pas documentée ; le délai se règle sans changer le code.

### La tâche planifiée : Quartz seul

- **Deux tâches Quartz**, enregistrées par le module comme les autres (`IConfigureOptions<QuartzOptions>`) : la
  publication, sur `Diffusion:LinkedIn:Schedule` (mardi et jeudi à 08:30), et la vérification du jeton, sur
  `Diffusion:LinkedIn:ExpiryCheckSchedule` (chaque jour à 08:00), toutes deux dans le fuseau
  `Diffusion:LinkedIn:TimeZone` (Europe/Brussels). Avec `Diffusion:LinkedIn:Enabled` à `false`, ni l'une ni l'autre
  n'est planifiée.
- **Une seule exécution à la fois** (`[DisallowConcurrentExecution]`). L'unicité du jour ne repose pas sur elle :
  l'index unique (jour, canal) tient même contre un bouton de la page de gestion pressé au même moment.
- **Le jour de la question est le jour UTC**, comme pour le widget : la tâche de 08:30 publie la question que la page
  affiche à cette heure.
- **Pas de tâche « manquée » rattrapée** : un site arrêté à l'heure prévue ne publie pas au redémarrage. Le bouton
  « Publier pour de vrai » rattrape un jour à la main.

### Les alertes : l'API HTTP de Brevo

- **Les mails passent par `IEmailSender`**, l'abstraction commune du site : le module ne sait pas comment ils partent.
- **En production, `Email:Provider` vaut `Brevo`** : un `POST /v3/smtp/email` sur l'API HTTP transactionnelle de
  Brevo, en https, la clé dans l'en-tête `api-key`. La clé vient de l'environnement (`Email__Brevo__ApiKey`) et n'est
  jamais journalisée ; la journalisation de `HttpClient` est retirée pour ce client, comme pour ceux de LinkedIn.
- **Par défaut, `Log`** : le destinataire et le sujet vont au journal, rien ne part. Le développement et les tests
  n'envoient donc aucun mail.
- **Un envoi qui échoue ne fait pas échouer la publication** : l'état du jour est déjà enregistré. Pour l'alerte de
  J-7, l'heure d'envoi n'est notée qu'après un envoi réussi : la vérification du lendemain réessaie.

### Ce que la documentation ne tranche pas

- **Le type de contenu de l'envoi de l'image** : l'exemple de la documentation (`curl --upload-file`) n'en donne pas ;
  le PNG part sans en-tête `Content-Type`.

## Alternatives écartées

- **Un outil tiers de planification, comme Postiz** : il gère la connexion à LinkedIn et le calendrier des posts. Mais
  c'est un service de plus à héberger, à mettre à jour et à sauvegarder, avec sa propre base, qui garde le droit de
  publier au nom du membre. Le texte et l'image, produits par DotDojo, devraient lui être poussés avant chaque post ;
  l'unicité du jour et le format du texte vivraient hors du dépôt. Et sans statut de partenaire, il reste soumis à la
  même limite des 60 jours.
- **Hangfire à côté de Quartz, ou un choix entre les deux par un réglage** : les trois tâches existantes du site, la
  publication de l'outbox, le traitement de l'inbox et la clôture des examens expirés, sont des tâches Quartz. Une
  seule bibliothèque d'ordonnancement suffit : une seconde apporterait ses tables, son tableau de bord à protéger et
  deux façons d'écrire une tâche, pour deux tâches de plus qui tiennent dans une expression cron.
- **Un envoi par SMTP** : le port SMTP sortant n'est pas ouvert depuis l'hôte de production. L'API HTTP de Brevo
  passe par https, comme les appels à LinkedIn.
- **Les pages sur le site public, derrière un mot de passe** : DotDojo n'a pas de comptes
  ([ADR 0007](0007-pas-de-comptes-au-mvp.md)). Ajouter une authentification pour trois pages élargit la surface
  publique ; une faille ou un mot de passe faible donne le droit de publier.
- **Un filtre par adresse IP sur le port public** : derrière le tunnel, toutes les requêtes arrivent de la même
  adresse ; celle du client vient de `X-Forwarded-For`, qu'il peut forger.
- **`RequireHost` seul** : l'en-tête `Host` est fourni par le client. Il reste comme première garde, pas comme la
  seule.
- **Une règle d'accès du tunnel devant un sous-domaine de gestion** : la protection dépend alors d'un service et d'une
  configuration hors du dépôt ; une règle mal écrite expose la page sur Internet.
- **Un outil en ligne de commande qui fait le flux sur le poste et écrit le jeton en base** : il demande le secret de
  l'application et un accès direct à la base de production depuis le poste.
- **Le générateur de jetons du portail LinkedIn, puis une saisie** : utile pour un essai, mais le jeton passe par le
  presse-papiers, et il faut quand même une page pour le saisir.
- **Un conteneur à part pour la gestion** : un second déploiement, avec sa configuration et ses secrets, pour trois
  pages.
- **Réessayer la création du post sur un délai dépassé ou un 5xx** : la plupart des pannes passagères seraient
  rattrapées, au prix d'un doublon possible au nom du membre. LinkedIn ne documente pas de clé d'idempotence pour
  `POST /rest/posts`, et vérifier l'existence du post avant de le renvoyer demanderait `r_member_social`, réservé aux
  partenaires.
- **Des boutons protégés par le seul port de gestion** : une page d'un autre site ouverte dans le même navigateur peut
  soumettre un formulaire vers `http://localhost:8081` tant que le tunnel est ouvert ; le jeton antiforgery l'en
  empêche.
- **Une ligne d'essai qui bloque le jour** : la tâche en essai du matin, ou un clic sur « Essai », empêcherait alors le
  premier post réel du même jour, alors qu'un essai n'a rien envoyé.
- **Un 403 sur l'état de l'image traité comme un échec** : avec un jeton `w_member_social`, chaque publication réelle
  échouerait sans post.

## Conséquences et limites

- DotDojo suit l'API de LinkedIn : la version mensuelle (`Diffusion:LinkedIn:ApiVersion`) se change par un réglage,
  à mettre à jour avant que LinkedIn ne retire la version en place.
- La publication sur une page entreprise n'est pas couverte : elle demande `w_organization_social` et l'accès à la
  Community Management API, soumis à validation de LinkedIn.
- Les statistiques des posts ne sont pas lues : le lien porte `?src=linkedin`, que le comptage anonyme de la question
  du jour retient déjà ([ADR 0012](0012-comptage-anonyme-question-du-jour.md)).
- Avant le premier post réel, tout se vérifie en mode essai : la tâche planifiée, réglée comme en production, écrit
  l'image et la requête sur disque, et n'envoie rien. Un test d'intégration le fait, avec Quartz, contre SQL Server et
  la vraie banque de questions.
- Avec la gestion activée, le conteneur écoute deux ports. Le déploiement publie le second sur la boucle locale
  seulement et fournit l'identifiant et le secret de l'application par l'environnement.
- Tous les 60 jours : un tunnel SSH, la page de gestion, « Se reconnecter ». Le mail de J-7 le rappelle.
- Les `state` en attente vivent en mémoire : un seul processus sert le site, et un redémarrage au milieu d'une
  connexion oblige seulement à la recommencer.
- Data Protection écrit un avertissement à la création d'une clé du trousseau (« No XML encryptor configured ») : c'est
  la limite du chiffrement au repos décrite plus haut, attendue.
