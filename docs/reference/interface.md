# Règles de l'interface

Trois éléments portent un sens visuel. Chacun a une forme qui lui est propre.

| Élément | Couleur ? | Forme |
|---|---|---|
| **Thème** | Oui, la teinte de sa famille | Fond de l'en-tête et des cartes du thème |
| **Niveau** | Non | Pastille encre avec 1 à 4 points (Junior à Expert) |
| **Ceinture** | Oui, sa couleur | Le sensei qui la porte, jamais un fond ([ADR 0011](../adr/0011-ceinture-globale-par-examen-de-grade.md)) |
| **Correction** | Jamais seule | Une icône et un mot : « Correct », « À revoir » |

## Familles de thèmes

Les teintes des familles évitent les couleurs des ceintures (blanc, jaune, vert, bleu, marron, noir) : une carte
de thème ne doit jamais se lire comme une ceinture.

| Famille | Thèmes | Teinte |
|---|---|---|
| C# et langage | C#, async, LINQ, performance | Violet `#E2D9F3` |
| Données | EF Core, SQL, cache | Framboise `#F3D4E4` |
| Architecture et web | ASP.NET Core, Blazor, DI, messaging, Azure, sécurité | Orange `#FBDCC4` |
| Pratiques | Tests, DevOps, IA | Ardoise `#DFE3E8` |
| Scrum | Théorie, rôles, événements, artefacts | Corail `#F6D3CC` |

La liste exacte des thèmes est dans le [format des questions](../question-format.md). Le rouge `#B8253D` est réservé
aux erreurs.

## Accessibilité

Une réponse juste ou fausse se dit en mots et par une icône, jamais par la couleur seule.
