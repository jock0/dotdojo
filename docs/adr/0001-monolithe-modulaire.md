# ADR 0001 — Monolithe modulaire plutôt que microservices

## Contexte

DotDojo est développé par une seule personne et tourne sur une seule machine. Aucune fonctionnalité n'a besoin d'être
déployée ou mise à l'échelle seule.

## Décision

Un **monolithe modulaire** : un seul processus, un seul déploiement, des modules aux frontières strictes. Chaque module
a son schéma SQL, ne parle aux autres que par événements, et des tests d'architecture vérifient ses dépendances.

Écarté :

- **Microservices** : réseau entre services, un pipeline par service, traçage distribué. Un coût sans bénéfice à
  cette échelle.
- **Monolithe en couches classique** : sans frontières métier, le couplage grandit à chaque fonctionnalité.

## Conséquences

- Développer, déboguer et déployer restent simples.
- Un module peut devenir un service si le besoin apparaît : il ne communique déjà que par événements.
- Les frontières tiennent par les tests d'architecture. Ils ne doivent jamais être affaiblis.
