# Déployer

Une seule image porte le site, les migrations et l'import des questions.

```bash
docker build -t dotdojo-web .
```

| Commande du conteneur | Effet |
|---|---|
| *(aucune)* | Le site, sur le port 8080 |
| `migrate-database` | Crée ou met à jour les schémas des modules, puis s'arrête |
| `import-questions content/questions` | Charge ou met à jour la banque, puis s'arrête |
| `republish-questions` | Republie toute la banque vers Sessions |

## Ordre de démarrage

```mermaid
flowchart LR
    m["migrate-database"] --> i["import-questions<br/>(au premier déploiement,<br/>puis à chaque nouvelle banque)"] --> w["le site"]
```

```bash
docker run --rm -e ConnectionStrings__Database="<chaîne>" dotdojo-web migrate-database
docker run --rm -e ConnectionStrings__Database="<chaîne>" dotdojo-web import-questions content/questions
docker run -d -p 8080:8080 -e ConnectionStrings__Database="<chaîne>" dotdojo-web
```

## L'image

- Utilisateur non root ; journaux en JSON compact sur la sortie standard.
- Les en-têtes `X-Forwarded-*` du reverse proxy sont pris en compte.
- `/health` dit si la base répond.
- La chaîne de connexion ne vient que de l'environnement.
- Les clés Data Protection (antiforgery, circuits Blazor) sont écrites dans
  `/home/app/.aspnet/DataProtection-Keys` : montez-y un volume pour qu'elles survivent à un redémarrage.

La publication sur LinkedIn est éteinte par défaut. Pour l'allumer, avec son port de gestion publié sur la boucle
locale seulement, suivre [Diffusion](../modules/diffusion.md#mettre-en-service).

Tous les réglages sont dans [Configuration](../reference/configuration.md).
