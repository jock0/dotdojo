# Règles de l'interface

Trois éléments portent un sens visuel. Chacun a une forme qui lui est propre.

| Élément | Couleur ? | Forme |
|---|---|---|
| **Thème** | Oui, la teinte de sa famille | Fond de l'en-tête et des cartes du thème |
| **Niveau** | Non | Pastille encre avec 1 à 4 points (Junior à Expert) |
| **Ceinture** | Oui, sa couleur | Le sensei qui la porte, jamais un fond ([ADR 0011](../adr/0011-ceinture-globale-par-examen-de-grade.md)) |
| **Correction** | Jamais seule | Une icône et un mot : « Correct », « À revoir » |

## Titres

Les titres sont en Inter 800, dans la couleur du texte, sans ombre portée. Le grand titre d'une page prend la classe
`headline` (`wwwroot/app.css`).

## Familles de thèmes

Les teintes des familles évitent les couleurs des ceintures (blanc, jaune, vert, bleu, marron, noir) : une carte
de thème ne doit jamais se lire comme une ceinture.

| Famille | Thèmes | Teinte (`wwwroot/app.css`) |
|---|---|---|
| C# et langage | C#, async, LINQ, performance | `--fam-langage` |
| Données | EF Core, SQL, cache | `--fam-donnees` |
| Architecture et web | ASP.NET Core, Blazor, DI, messaging, Azure, sécurité | `--fam-architecture` |
| Pratiques | Tests, DevOps, IA | `--fam-pratiques` |
| Scrum | Théorie, rôles, événements, artefacts | `--fam-scrum` |

Chaque thème de couleurs (Dojo, Gruvbox clair, Gruvbox sombre, Dracula) donne ses valeurs. La teinte sert de fond,
texte en blanc. Écrite sur le papier des cartes, par exemple le lien « Débuter → » au survol, elle prend sa variante
`--fam-…-texte`, foncée (thèmes clairs) ou éclaircie (thèmes sombres) jusqu'à 4,5:1 au moins (AA).

La liste exacte des thèmes est dans le [format des questions](../question-format.md). Le rouge `#B8253D` est réservé
aux erreurs.

## Mode Dojo et mode libre

L'interrupteur, seul dans l'en-tête, est un lien vers `/mode/dojo` ou `/mode/libre`, qui pose le cookie
`dotdojo.mode` ([ADR 0011](../adr/0011-ceinture-globale-par-examen-de-grade.md)) :

- **Mode Dojo** : un niveau au-dessus de la ceinture reste visible, en pointillés, avec un cadenas et « Se débloque à
  la ceinture verte », sans lien.
- **Mode libre** : un bandeau encre sous l'en-tête le rappelle sur chaque page. La page Progression quitte le menu.
  Carte de grade, mascotte de ceinture et boutons d'examen disparaissent. Les cartes n'ont plus de maîtrise et disent
  « Jouer → ».

## Accessibilité

Une réponse juste ou fausse se dit en mots et par une icône, jamais par la couleur seule.
