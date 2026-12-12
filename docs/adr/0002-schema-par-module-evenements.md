# ADR 0002 — Un schéma SQL par module, des événements entre modules

## Contexte

Les modules partagent un même SQL Server. Sans règle, un module finit par lire les tables d'un autre, et les
frontières disparaissent.

## Décision

- Chaque module possède son schéma (`questions`, `sessions`, `progression`) et son `DbContext`.
- Aucun module ne lit ni n'écrit le schéma d'un autre.
- Un module qui a besoin des données d'un autre les reçoit par **événement d'intégration** et en garde une copie.
  Sessions garde ainsi sa copie des questions publiées.
- Les contrats sont des `record` dans `DotDojo.Modules.<Module>.IntegrationEvents`, seul projet qu'un autre module
  peut référencer.

Écarté :

- **Jointures entre schémas** : couplage fort, migrations entremêlées.
- **Appels directs entre modules** : un couplage dans le temps ; un module en panne bloque l'autre.

## Conséquences

- Des données sont dupliquées, volontairement.
- Les modules sont cohérents à terme, pas instantanément : une question publiée apparaît dans les katas quelques
  secondes plus tard.
