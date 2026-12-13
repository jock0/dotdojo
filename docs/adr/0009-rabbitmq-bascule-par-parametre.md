# ADR 0009 — RabbitMQ en production, le transport choisi par un paramètre

## Contexte

Au MVP, les événements d'intégration passaient par le bus en mémoire de MassTransit. L'outbox et l'inbox
(ADR 0003) protègent déjà contre la perte et le doublon, mais le bus en mémoire vit dans le processus : il ne montre
pas un vrai courtier, et il ne permettrait pas de sortir un module dans un autre processus.

Le serveur de données de production a un RabbitMQ 4 (vhost `dotdojo`, un utilisateur limité à ce vhost, AMQP sur TLS
seulement).

## Décision

- **Le transport est un paramètre** : `Messaging:Transport` vaut `InMemory` (défaut) ou `RabbitMQ`. Les modules
  publient et consomment de la même façon sur les deux (`IEventBus`, `IIntegrationEventHandler<T>`, ADR 0004) : seule
  la configuration du bus change, dans `DotDojo.Common.Infrastructure`.
- **Production : RabbitMQ sur TLS** (`Messaging:RabbitMQ`, port 5671 par défaut). Le certificat est vérifié contre le
  nom d'hôte et le magasin de confiance de la machine. Le mot de passe vient de l'environnement, jamais du dépôt.
- **Poste de développement : en mémoire**, sans courtier à installer.
- **Tests d'intégration : RabbitMQ** dans un conteneur (Testcontainers). Chaque flux entre modules de la suite passe
  donc par le transport de production ; un test vérifie que le bus de la suite est bien celui du conteneur.
- Une configuration `RabbitMQ` incomplète arrête l'application au démarrage, en nommant chaque paramètre vide.

Écarté :

- **RabbitMQ partout, sans bascule** : un courtier à lancer pour le moindre `dotnet run`.
- **L'outbox de MassTransit** à la place de la nôtre : déjà écartée par l'ADR 0003, le transport n'y change rien.

## Conséquences

- L'ADR 0003 ne change pas : la livraison reste « au moins une fois », et l'inbox rend le traitement idempotent.
- Le contrôle de santé de MassTransit suit la connexion au courtier : RabbitMQ injoignable rend `/health` en échec.
- Les tests d'intégration démarrent deux conteneurs au lieu d'un (SQL Server et RabbitMQ), en parallèle.
