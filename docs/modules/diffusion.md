# Diffusion

Diffusion publie la **question du jour sur LinkedIn**, deux fois par semaine, sans que personne ne prépare le post :
l'image de la question, un texte qui donne le thème et le niveau, et un lien vers la page pour vérifier sa réponse.
La réponse n'est jamais dans le post.

```mermaid
flowchart LR
    cron["Quartz<br/>mardi et jeudi, 08:30"] --> job["Tâche de publication"]
    job -- "image dessinée en mémoire" --> card["Moteur d'image<br/>du site"]
    job -- "un post par jour" --> db[("diffusion.posts")]
    job -- "essai" --> disk["Journal, image et requête<br/>sur disque"]
    job -- "publication" --> li["LinkedIn<br/>API officielle"]
    li -. "le lien ?src=linkedin" .-> site["Page Question du jour"]
```

Exemple de texte : `Question du jour Scrum · Scrum Master · Medior. Tu as la réponse ? Viens la vérifier :
https://dotdojo.maconsult.ltd/question-du-jour?src=linkedin #scrum #agile`

## Ce qu'il fait

- **Une tâche planifiée** prépare le post de la question du jour : le texte (en français ou en anglais), l'image et
  sa description pour les lecteurs d'écran.
- **Le mode essai**, actif par défaut, fait tout sauf appeler LinkedIn : il écrit la requête au journal, dépose
  l'image et la requête dans un dossier, et note le jour à l'état « essai ».
- **La publication réelle** envoie l'image, puis le post, par l'API officielle de LinkedIn.
- **Jamais deux fois le même jour** : le jour est réservé en base avant tout envoi. Une relance, un double clic ou une
  réponse perdue ne publient pas un second post.
- **Une alerte par mail** au propriétaire : sept jours avant la fin de la connexion, et quand un post échoue.

Tout est éteint par défaut (`Diffusion:LinkedIn:Enabled` à `false`). Le fonctionnement complet est dans
[Diffusion en détail](diffusion-detail.md) ; les choix dans l'[ADR 0014](../adr/0014-publication-linkedin-par-api-officielle.md).

## Se reconnecter tous les 60 jours

LinkedIn donne un jeton de 60 jours qui ne se renouvelle pas tout seul. Un mail arrive sept jours avant la fin ;
au-delà, les posts s'arrêtent : hors mode essai, le jour passe en échec et un mail le dit. Se reconnecter prend une minute.

Les pages de connexion n'existent que sur le **port de gestion** (8081), publié sur la boucle locale de la machine qui
fait tourner le conteneur : jamais sur le site public.

1. **Ouvrir un tunnel SSH** vers cette machine, en gardant 8081 comme port local (l'adresse de rappel déclarée chez
   LinkedIn le nomme) :

   ```bash
   ssh -L 8081:127.0.0.1:8081 <machine>
   ```

2. **Ouvrir la page de gestion** : <http://localhost:8081/diffusion/linkedin> (en anglais :
   `http://localhost:8081/en/diffusion/linkedin`). Elle dit à qui DotDojo est connecté et quand le jeton expire.
3. **Cliquer sur « Se reconnecter »** (« Se connecter à LinkedIn » la première fois). LinkedIn demande de se connecter
   si besoin, puis renvoie sur la page de gestion : « Connexion réussie », et la nouvelle date d'expiration, 60 jours
   plus tard.
4. **Fermer le tunnel.**

La demande de connexion vaut dix minutes : au-delà, il faut repartir de la page de gestion.

## Les deux boutons de la page de gestion

| Bouton | Ce qu'il fait |
|---|---|
| **Essai** | Prépare le post du jour sans l'envoyer : requête au journal, image et requête sur disque, jour à l'état « essai ». |
| **Publier pour de vrai** | Publie le post du jour sur LinkedIn, après une page de confirmation qui montre le texte. Fonctionne aussi en mode essai : c'est ainsi que part le premier post réel. Visible seulement avec une connexion valide. |

Un jour déjà essayé peut encore être publié pour de vrai. Un jour publié ou en échec ne l'est plus.

## Mettre en service

1. Déclarer l'application sur le portail des développeurs de LinkedIn, avec les produits « Share on LinkedIn » et
   « Sign In with LinkedIn using OpenID Connect », et l'adresse de rappel
   `http://localhost:8081/diffusion/linkedin/callback`.
2. Fournir `Diffusion__LinkedIn__ClientId` et `Diffusion__LinkedIn__ClientSecret` par l'environnement, régler
   `Diffusion:Management:Port` à `8081` et publier ce port sur `127.0.0.1` seulement, au même numéro : le tunnel
   `ssh -L 8081:127.0.0.1:8081` arrive alors sur l'adresse de rappel déclarée.
3. Pour recevoir les alertes, régler `Email:Provider` à `Brevo` et fournir `Email__Brevo__ApiKey` par l'environnement :
   une clé limitée aux e-mails transactionnels, avec l'expéditeur `Email:From` vérifié chez Brevo. Sans cela, les
   alertes ne vont qu'au journal.
4. Passer `Diffusion:LinkedIn:Enabled` à `true` : la tâche tourne en mode essai.
5. Se connecter par la page de gestion, cliquer sur « Essai », puis sur « Publier pour de vrai » pour le premier post.
6. Passer `Diffusion:LinkedIn:DryRun` à `false` : les posts partent seuls.

Les réglages sont décrits dans la [configuration](../reference/configuration.md#diffusion).
