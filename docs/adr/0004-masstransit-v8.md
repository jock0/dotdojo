# ADR 0004 — MassTransit v8 malgré la licence commerciale de la v9

## Contexte

MassTransit est passé sous licence commerciale avec la v9. La v8 reste open source (Apache 2.0). DotDojo est gratuit :
une licence payante n'est pas envisageable.

## Décision

- **MassTransit v8**, version épinglée dans `Directory.Packages.props`.
- **MediatR v12**, la dernière version sous licence libre.
- Le code métier ne dépend jamais de MassTransit : il publie et consomme par les abstractions de
  `DotDojo.Common.Application` (`IEventBus`, `IIntegrationEventHandler<T>`).

## Conséquences

- Aucun coût de licence ; aucune nouvelle fonctionnalité de MassTransit au-delà de la v8.
- Si la v8 n'est plus maintenue, il suffit de remplacer l'implémentation d'`IEventBus` (Rebus, RabbitMQ.Client),
  sans toucher aux modules.
