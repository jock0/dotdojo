# Démarrer

## Tout lancer avec Docker

Prérequis : Docker.

1. Choisis un mot de passe SA dans un fichier `.env` à la racine. Git l'ignore.

   ```text
   MSSQL_SA_PASSWORD=<8 caractères ou plus : majuscule, minuscule, chiffre, symbole>
   ```

2. Lance tout :

   ```bash
   docker compose up --build
   ```

3. Ouvre <http://localhost:8080>.

```mermaid
flowchart LR
    db["database<br/>SQL Server"] -- "prête" --> m["migrate<br/>les 3 schémas"]
    m -- "terminé" --> i["import<br/>425 questions"]
    i -- "terminé" --> w["web<br/>:8080"]
```

Les migrations et l'import sont idempotents : relancer ne crée aucun doublon. Au premier démarrage, toutes les
questions sont jouables au bout d'une minute et demie environ : l'outbox les livre à Sessions par lots de 50,
toutes les 10 secondes.

## Développer avec `dotnet run`

Prérequis : SDK .NET 10, Docker.

```bash
# La base seule
docker compose up -d --wait database

# La chaîne de connexion, hors du dépôt
dotnet user-secrets --project src/API/DotDojo.Api set "ConnectionStrings:Database" \
  "Server=127.0.0.1,1433;Database=dotdojo;User Id=sa;Password=<le mot de passe du .env>;TrustServerCertificate=True"

# Les questions (crée les schémas en Development)
dotnet run --project src/API/DotDojo.Api -e ASPNETCORE_ENVIRONMENT=Development -- import-questions "$PWD/content/questions"

# Le site
dotnet run --project src/API/DotDojo.Api -e ASPNETCORE_ENVIRONMENT=Development
```

Le chemin des questions doit être absolu : `dotnet run` se place dans le dossier du projet. En Development, le
document OpenAPI est sous `/openapi/v1.json`.

## Tests

```bash
dotnet test
python3 tools/validate-questions.py
```

Les tests d'intégration lancent leur propre SQL Server avec Testcontainers : Docker doit tourner.

## Cette documentation

```bash
dotnet tool restore
dotnet docfx docs/docfx.json --serve --port 8090
```

Le site est servi sur <http://localhost:8090>. La [référence du code](../api/index.md) est générée à partir des
commentaires XML.
