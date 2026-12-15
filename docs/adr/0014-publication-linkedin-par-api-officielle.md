# ADR 0014 — Publication LinkedIn par l'API officielle

## Contexte

Deux fois par semaine, le module Diffusion publie la question du jour sur le profil LinkedIn du propriétaire du site.
L'API officielle demande un jeton de membre, obtenu par le flux OAuth 2.0 à code d'autorisation (« 3-legged OAuth ») :
le membre se connecte sur linkedin.com, accorde les autorisations `openid profile w_member_social`, et LinkedIn renvoie
son navigateur sur une adresse de rappel du site avec un code, que le site échange contre un jeton. L'auteur des posts,
`urn:li:person:{sub}`, se lit ensuite sur `https://api.linkedin.com/v2/userinfo`.

Deux contraintes en découlent :

- **La page de connexion et l'adresse de rappel donnent le droit de publier au nom du propriétaire.** Le conteneur sert
  le site public sur le port 8080, derrière un tunnel ouvert sur Internet : ces pages ne doivent jamais y être
  joignables.
- **Le jeton d'un membre dure 60 jours et ne se renouvelle pas tout seul.** Les jetons de rafraîchissement
  programmatiques sont réservés aux partenaires de LinkedIn. Tous les 60 jours, il faut se reconnecter.

Ce document décrit la connexion, la garde du jeton et la limite des 60 jours. La publication elle-même (envoi de
l'image et du post, réessais, idempotence) le complétera.

## Décision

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

## Alternatives écartées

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

## Conséquences et limites

- Avec la gestion activée, le conteneur écoute deux ports. Le déploiement publie le second sur la boucle locale
  seulement et fournit l'identifiant et le secret de l'application par l'environnement.
- Tous les 60 jours : un tunnel SSH, la page de gestion, « Se reconnecter ». Le mail de J-7 le rappelle.
- Les `state` en attente vivent en mémoire : un seul processus sert le site, et un redémarrage au milieu d'une
  connexion oblige seulement à la recommencer.
- Data Protection écrit un avertissement à la création d'une clé du trousseau (« No XML encryptor configured ») : c'est
  la limite du chiffrement au repos décrite plus haut, attendue.
