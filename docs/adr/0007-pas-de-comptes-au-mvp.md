# ADR 0007 — Pas de comptes : un identifiant anonyme tiré par le navigateur

## Contexte

DotDojo ne demande ni adresse e-mail ni mot de passe : aucune donnée personnelle. Progression doit pourtant rattacher
des réponses à quelqu'un.

## Décision

- Le **navigateur tire un GUID aléatoire** à la première visite et le garde dans son `localStorage`. Il l'envoie au
  démarrage d'un kata ou d'un examen (`learnerId`).
- Sessions le transmet dans `QuestionAnswered` et `QuizCompleted` ; Progression y rattache les réponses.
- **Sans identifiant**, le kata se joue et rien n'est retenu.
- Connaître l'identifiant suffit à lire la progression associée, comme un lien non listé.

Écarté :

- **Des comptes** : données personnelles, envoi d'e-mails, RGPD.
- **Un cookie posé par le serveur** : il demanderait un bandeau de consentement.

## Conséquences

- Changer de navigateur ou vider son stockage fait repartir de zéro.
- Seul un GUID aléatoire est accepté (`Guid.Empty` est refusé). La progression ne contient aucune donnée sensible.
