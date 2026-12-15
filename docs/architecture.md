# Architecture

DotDojo est un **monolithe modulaire** .NET 10 : un seul processus, quatre modules aux frontières strictes, une base
SQL Server avec un schéma par module.

## Vue d'ensemble

```mermaid
flowchart TB
    subgraph Navigateurs
        pages["Pages Blazor"]
        widget["Widget « question du jour »<br/>sur un autre site"]
    end
    subgraph web["dotdojo-web : un seul processus"]
        ui["DotDojo.Web<br/>(contrat IDojoApi)"]
        api["API HTTP /api"]
        questions["Questions"]
        sessions["Sessions"]
        progression["Progression"]
        diffusion["Diffusion"]
    end
    db[("SQL Server<br/>un schéma par module")]
    linkedin["LinkedIn"]

    pages --> ui
    widget --> api
    ui --> questions & sessions & progression
    api --> questions & sessions & progression
    questions & sessions & progression & diffusion --> db
    diffusion -- "post de la question du jour" --> linkedin
```

- L'interface est une Blazor Web App. Les pages publiques sont rendues côté serveur ; le kata, l'examen et la
  progression sont interactifs (Interactive Server).
- L'interface ne connaît aucun module. Elle passe par le contrat `IDojoApi`, que l'hôte implémente au-dessus des
  commandes et des requêtes des modules. Elle lit seulement les constantes du domaine partagé (`Common.Domain.Grades`)
  pour expliquer les règles du dojo.
- La langue est dans l'adresse : `/en/…` en anglais, le reste en français. Le cookie `dotdojo.lang` retient le
  dernier choix du lien FR · EN et ne sert qu'à mener la racine, atteinte de l'extérieur, vers `/en` (voir les
  [règles de l'interface](reference/interface.md)).

## Les modules et leurs événements

Un module n'appelle jamais un autre module. Il publie des événements d'intégration ; les autres les reçoivent et
gardent ce dont ils ont besoin.

```mermaid
flowchart LR
    Q["Questions<br/>la banque de QCM"]
    S["Sessions<br/>katas et examens"]
    P["Progression<br/>scores et questions à revoir"]

    Q -- "QuestionPublished<br/>QuestionRetired" --> S
    S -- "QuestionAnswered<br/>QuizCompleted" --> P
```

| Module | Rôle | Schéma | Page |
|---|---|---|---|
| Questions | Banque de questions, import, question du jour | `questions` | [Questions](modules/questions.md) |
| Sessions | Katas et examens, sur sa copie des questions | `sessions` | [Sessions](modules/sessions.md) |
| Progression | Score par thème, préparation, questions à revoir | `progression` | [Progression](modules/progression.md) |
| Diffusion | Post de la question du jour sur LinkedIn, deux fois par semaine | `diffusion` | [Diffusion](modules/diffusion.md) |

Diffusion n'écoute aucun événement : l'image de la question du jour lui vient de l'hôte, qui l'obtient du moteur
d'image du site, derrière une interface que le module déclare (`IQuestionOfTheDayCardSource`).

## Le parcours d'une question

De son fichier JSON jusqu'à la progression de l'apprenant :

```mermaid
sequenceDiagram
    autonumber
    participant F as content/questions/*.json
    participant Q as Questions
    participant B as Outbox, bus, inbox
    participant S as Sessions
    participant P as Progression
    participant N as Navigateur

    F->>Q: import-questions
    Q->>Q: valide, enregistre (version)
    Q->>B: QuestionPublished
    B->>S: met à jour la copie locale
    N->>S: démarre un kata
    S-->>N: une question, sans la bonne réponse
    N->>S: répond
    S-->>N: correction et explication
    S->>B: QuestionAnswered
    B->>P: ajoute la réponse au journal
    N->>P: lit sa progression
```

## La messagerie

Chaque module écrit ses événements dans son **outbox**, dans la même transaction que ses données. Un job Quartz les
publie sur le bus. Le module qui les reçoit les note dans son **inbox** : un message reçu deux fois n'est traité
qu'une fois.

```mermaid
flowchart LR
    subgraph A["Module émetteur"]
        data[("Données")]
        out[("outbox_messages")]
    end
    job["Job Quartz<br/>toutes les 10 s"]
    bus(["Bus MassTransit<br/>en mémoire"])
    subgraph Bm["Module récepteur"]
        inb[("inbox_messages")]
        handler["Gestionnaire<br/>idempotent"]
    end

    data -. "même transaction" .- out
    out --> job --> bus --> inb --> handler
```

L'outbox et l'inbox vivent une seule fois dans `DotDojo.Common.Infrastructure`. Un module s'y branche par
`AddModuleMessaging<TModule>()`.

## Les couches d'un module

```mermaid
flowchart TB
    pres["Presentation<br/>endpoints HTTP"]
    app["Application<br/>commandes, requêtes (MediatR)"]
    dom["Domain<br/>agrégats, règles, événements"]
    infra["Infrastructure<br/>EF Core, Dapper, outbox, inbox"]
    ie["IntegrationEvents<br/>contrats publiés"]

    pres --> app --> dom
    app --> ie
    infra --> pres
    infra --> app
```

L'Infrastructure branche tout le module dans l'hôte : base, messagerie, endpoints. Un autre module ne peut
référencer que `IntegrationEvents`. Des tests d'architecture le vérifient, ainsi que
l'indépendance de l'interface.

## La stack

| Besoin | Outil |
|---|---|
| Hôte, API, interface | ASP.NET Core, Blazor (.NET 10) |
| Écriture | EF Core 10, un `DbContext` par module |
| Lecture de la progression | Dapper |
| Commandes et requêtes | MediatR |
| Bus d'intégration | MassTransit v8 : RabbitMQ en production, en mémoire en développement ([ADR 0009](adr/0009-rabbitmq-bascule-par-parametre.md)) |
| Jobs | Quartz : outbox, inbox, clôture des examens, posts LinkedIn ([ADR 0014](adr/0014-publication-linkedin-par-api-officielle.md)) |
| Appels HTTP sortants | `HttpClient` typés : LinkedIn, avec Polly ; Brevo, pour les mails |
| Base | SQL Server 2022 Express |
| Tests | xUnit, bUnit, NetArchTest, Testcontainers |
| Documentation | DocFX |

Les choix structurants sont expliqués dans les [décisions](adr/0001-monolithe-modulaire.md).
