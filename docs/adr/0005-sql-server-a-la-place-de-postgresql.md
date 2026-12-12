# ADR 0005 — SQL Server à la place de PostgreSQL

## Contexte

Le socle de départ était écrit pour PostgreSQL : Npgsql, colonnes `jsonb`, et le SQL de l'outbox en syntaxe
PostgreSQL. DotDojo tourne sur **SQL Server 2022 Express**. Changer de fournisseur EF Core ne suffit pas : l'outbox et
l'inbox s'appuient sur du SQL écrit à la main.

## Décision

- **EF Core** : `UseSqlServer`, nommage `snake_case` conservé, historique des migrations dans le schéma du module.
- **Messages** : `nvarchar(max)` à la place de `jsonb`.
- **SQL de l'outbox réécrit en T-SQL** :

| PostgreSQL | T-SQL | Pourquoi |
|---|---|---|
| `LIMIT n` | `TOP (@BatchSize)` | Syntaxe ; la taille du lot devient un paramètre |
| `FOR UPDATE` | `WITH (UPDLOCK, READPAST, ROWLOCK)` | Une seconde instance saute les lignes verrouillées au lieu d'attendre |
| `SELECT EXISTS(...)` | `SELECT CASE WHEN EXISTS(...) THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END` | Pas d'expression booléenne dans un `SELECT` |
| `@Content::json` | `@Content` | La colonne est du texte |

Écarté :

- **Garder PostgreSQL** : une seconde base à exploiter.
- **SQL généré par EF Core pour l'outbox** : EF Core n'exprime pas `READPAST` sans SQL brut.

## Conséquences

- Les tests d'intégration tournent contre l'image `mcr.microsoft.com/mssql/server:2022-CU27-ubuntu-22.04`, la même que
  le `docker-compose.yml` : le T-SQL de l'outbox est exécuté à chaque `dotnet test`.
- SQL Server Express limite une base à 10 Go et la mémoire tampon à 1 Go : largement assez pour une banque de
  questions.
