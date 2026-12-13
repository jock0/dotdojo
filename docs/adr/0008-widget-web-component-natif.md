# ADR 0008 — Widget « question du jour » : un web component natif

## Contexte

La question du jour doit s'intégrer sur d'autres sites, avec une balise :

```html
<dotdojo-question-du-jour lang="fr"></dotdojo-question-du-jour>
```

Deux variantes ont été construites, avec le même rendu et le même endpoint
(`GET /api/widget/question-of-the-day`) :

- **A** : un Blazor Custom Element, qui fait tourner le composant sur WebAssembly ;
- **B** : un web component natif en JavaScript, sans framework.

Mesures (`tools/measure-widget.py` : Chromium sans interface, page hôte sur une autre origine, médianes) :

| Mesure | B — natif | A — Blazor |
|---|---|---|
| Transféré, cache vide | **6 Ko** | 2 101 Ko |
| Requêtes | 3 | 46 |
| Question affichée, cache vide | **93 ms** | 1 156 ms |
| Question affichée, cache vide, Fast 3G | **0,6 s** | 12,7 s |
| Question affichée, cache plein, Fast 3G | **0,4 s** | 2,0 s |

Le poids de A vient surtout du runtime .NET (954 Ko compressés), pas du composant.

## Décision

- **Les sites intègrent la variante B** : `/_content/DotDojo.Web/widget/dotdojo-question-du-jour.js`.
- **La variante A reste dans le dépôt** (`src/Widget/DotDojo.Widget`, sous `/widget/a`), comme démonstration.

Écarté : une iframe. Hauteur à gérer, style impossible à suivre, une page entière chargée pour un encart.

## Conséquences

- Le site hôte ajoute l'origine de DotDojo à `script-src`, `connect-src`, `img-src` et `style-src` dans sa CSP. Le
  style est un fichier, pas une balise `<style>` : une CSP stricte refuse le style en ligne d'un Shadow DOM, et
  n'aurait sinon que `'unsafe-inline'` ou une empreinte à suivre. La variante A demanderait aussi
  `'wasm-unsafe-eval'`.
- Le script n'insère les textes reçus que par `textContent`, et son style vit dans un Shadow DOM.
- `tools/measure-widget.py` se relance après chaque changement du widget.
