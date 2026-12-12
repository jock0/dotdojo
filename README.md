<p align="center">
  <img src="docs/images/dotdojo.svg" alt="DotDojo" width="120">
</p>

<h1 align="center">DotDojo</h1>

<p align="center"><strong>Révise .NET et Scrum comme au dojo : une question, une explication, zéro trou en entretien.</strong></p>

<p align="center">
  <a href="https://github.com/jock0/dotdojo/actions/workflows/ci.yml"><img src="https://github.com/jock0/dotdojo/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
  <a href="https://jock0.github.io/dotdojo/"><img src="https://img.shields.io/badge/docs-DocFX-117EAB" alt="Documentation"></a>
  <img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10">
  <a href="LICENSE"><img src="https://img.shields.io/badge/code-MIT-292721" alt="Code MIT"></a>
  <a href="content/LICENSE.md"><img src="https://img.shields.io/badge/questions-CC%20BY--SA%204.0-00A388" alt="Questions CC BY-SA 4.0"></a>
</p>

<p align="center">
  <a href="https://jock0.github.io/dotdojo/">Documentation</a> ·
  <a href="docs/guide/demarrer.md">Démarrer</a> ·
  <a href="docs/architecture.md">Architecture</a> ·
  <a href="docs/adr/0001-monolithe-modulaire.md">Décisions</a>
</p>

![L'accueil de DotDojo](docs/images/accueil.png)

## Fonctionnalités

- **425 questions** .NET et Scrum PSM I, en quatre niveaux, chacune expliquée, en français et en anglais.
- **Katas** de 10 questions, corrigés à chaque réponse. Une question passée revient en fin de kata ; les questions
  ratées se rejouent d'un clic.
- **Examen chronométré** : 90 secondes par question, correction à la fin. L'heure de fin est tenue par le serveur.
- **Progression sans compte** : la préparation par thème et les questions à revoir, rattachées à un identifiant
  anonyme du navigateur.
- **Question du jour** à poser sur n'importe quel site, en deux lignes de HTML et 6 Ko.
- **Une image Docker** qui porte le site, les migrations et l'import des questions.

![Une question de kata, corrigée](docs/images/kata.png)

## Architecture

Un monolithe modulaire .NET 10 : un seul processus, trois modules qui ne se parlent que par événements, une base
SQL Server avec un schéma par module.

```mermaid
flowchart LR
    subgraph web["dotdojo-web"]
        ui["Interface Blazor"]
        Q["Questions"]
        S["Sessions"]
        P["Progression"]
    end
    db[("SQL Server")]

    ui --> Q & S & P
    Q -- "QuestionPublished" --> S
    S -- "QuestionAnswered<br/>QuizCompleted" --> P
    Q & S & P --> db
```

Les événements passent par une outbox et une inbox : rien ne se perd, rien n'est traité deux fois. Des tests
d'architecture vérifient qu'aucun module ne dépend d'un autre. Détails : [Architecture](docs/architecture.md).

## Démarrage rapide

Prérequis : Docker.

```bash
echo 'MSSQL_SA_PASSWORD=<8 caractères ou plus : majuscule, minuscule, chiffre, symbole>' > .env
docker compose up --build
```

Puis ouvrir <http://localhost:8080>. Pour développer avec `dotnet run` et lancer les tests :
[Démarrer](docs/guide/demarrer.md).

## Stack

| | |
|---|---|
| Application | ASP.NET Core, Blazor (.NET 10) |
| Données | SQL Server 2022, EF Core 10 en écriture, Dapper en lecture |
| Messagerie | MassTransit v8, outbox et inbox, Quartz |
| Tests | xUnit, bUnit, NetArchTest, Testcontainers |
| Documentation | DocFX, Mermaid |

## Licence

Code sous licence [MIT](LICENSE). Questions sous licence [CC BY-SA 4.0](content/LICENSE.md).
