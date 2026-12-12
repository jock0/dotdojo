---
_layout: landing
---

# DotDojo

**Une question, une explication, zéro trou en entretien.**

DotDojo fait réviser un entretien technique .NET ou la certification Scrum PSM I par QCM courts. Chaque réponse est
expliquée, en français et en anglais. Gratuit, sans compte.

![L'accueil de DotDojo](images/accueil.png)

```mermaid
flowchart LR
    Q["Questions<br/>425 QCM"] -- "événements" --> S["Sessions<br/>katas, examens"]
    S -- "événements" --> P["Progression<br/>scores, à revoir"]
```

| Pour | Lire |
|---|---|
| Lancer DotDojo sur sa machine | [Démarrer](guide/demarrer.md) |
| Comprendre l'architecture | [Architecture](architecture.md), puis [les modules](modules/questions.md) |
| Savoir pourquoi c'est construit ainsi | [Les décisions](adr/0001-monolithe-modulaire.md) |
| Le mettre en production | [Déployer](guide/deployer.md), [Configuration](reference/configuration.md) |
| Afficher la question du jour sur un site | [Widget](guide/widget.md) |
| Ajouter des questions ou du code | [Contribuer](guide/contribuer.md) |
| Lire le code type par type | [Code](api/index.md) |
