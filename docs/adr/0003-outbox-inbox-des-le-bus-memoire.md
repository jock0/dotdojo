# ADR 0003 — Outbox et inbox dès le bus en mémoire

## Contexte

Tout tourne dans un seul processus ; un bus en mémoire suffit. Mais publier sur le bus juste après `SaveChanges`
expose à deux pannes : l'événement perdu (arrêt après la transaction) et l'événement fantôme (publié, puis
transaction annulée).

## Décision

- **Outbox** : l'événement est écrit dans `<schéma>.outbox_messages`, dans la même transaction que les données. Un
  job Quartz le publie, puis le marque comme traité.
- **Inbox** : le consommateur note l'identifiant du message dans `<schéma>.inbox_messages` avant de le traiter. Un
  message déjà vu est ignoré.
- Le mécanisme est écrit une fois, dans `DotDojo.Common.Infrastructure`, et chaque module s'y branche.

Écarté : l'outbox intégrée de MassTransit. Elle aurait caché le mécanisme que ce projet veut montrer.

## Conséquences

- Livraison « au moins une fois » ; l'inbox rend le traitement idempotent, et un test de rejeu le vérifie.
- Quelques secondes séparent l'écriture de la publication : l'intervalle du job.
- Changer de transport (RabbitMQ, par exemple) ne touche que la configuration du bus, pas les modules.
