# Contribuer

## Ajouter ou corriger une question

1. Modifier le fichier du thème dans `content/questions/`, au [format des questions](../question-format.md).
2. Toute modification d'une question existante augmente sa `version` : c'est ce qui la fait remplacer à l'import.
3. Valider :

   ```bash
   python3 tools/validate-questions.py
   ```

Le contenu est original : une source d'inspiration est citée, jamais recopiée. Les questions sont sous licence
CC BY-SA 4.0.

## Modifier le code

```bash
dotnet format     # met le code au format du .editorconfig ; la CI le vérifie (--verify-no-changes)
dotnet build      # les avertissements sont des erreurs
dotnet test       # Docker requis pour les tests d'intégration
```

| Tests | Ce qu'ils vérifient |
|---|---|
| Architecture (NetArchTest) | Aucun module ne dépend d'un autre, sauf de ses `IntegrationEvents` ; l'interface ne dépend d'aucun module ; chaque type public a son résumé XML |
| Unitaires | Règles d'une question, déroulé d'un kata et d'un examen, versions de la copie locale |
| Composants (bUnit) | Pages et composants Blazor : correction, minuteur, langue |
| Intégration (Testcontainers) | De bout en bout contre un vrai SQL Server : import, outbox, bus, inbox, kata, examen, progression, pages servies |

## Documenter le code

Les projets `Domain`, `Application`, `IntegrationEvents`, `Presentation` et `DotDojo.Web` refusent un membre public
sans commentaire XML (erreur CS1591).

| Objet | Le résumé dit |
|---|---|
| Entité, agrégat, valeur | Ce que c'est dans le monde réel |
| Commande, requête | Ce que l'utilisateur obtient |
| Événement d'intégration | Ce qui vient de se passer, et qui l'écoute |
| Composant Blazor | Ce que l'écran montre |
| Job, réglage | Quand il tourne, ce qu'il change |

Pas de paraphrase du nom. Les propriétés d'un `record` positionnel sont décrites par ses balises `<param>`. Ce qui
n'apprend rien au lecteur passe en `internal`.

## Proposer une modification

Une pull request à la fois, basée sur le `main` courant ; elle est fusionnée en avance rapide (fast-forward). La CI
tourne sur chaque pull request vers `main` : la fusion attend le statut `ci / build-test (pull_request)` vert, et une
pull request en retard sur `main` est refusée tant qu'elle n'est pas mise à jour (ce qui relance la CI).
