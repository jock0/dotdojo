# Widget « question du jour »

La question du jour s'affiche sur n'importe quel site autorisé, en deux lignes :

```html
<script src="https://<dotdojo>/_content/DotDojo.Web/widget/dotdojo-question-du-jour.js" defer></script>
<dotdojo-question-du-jour lang="fr"></dotdojo-question-du-jour>
```

C'est un web component natif de 6 Ko. Tous les visiteurs voient la même question ce jour-là. La correction se fait
sur la page hôte, avec un lien vers un kata du thème.

```mermaid
sequenceDiagram
    participant H as Page hôte
    participant D as DotDojo
    H->>D: dotdojo-question-du-jour.js
    H->>D: GET /api/widget/question-of-the-day?lang=fr
    D-->>H: question, options, correction, explication
    H->>H: l'apprenant répond, la correction s'affiche
    H->>D: POST /api/widget/answer (une fois, sans cookie)
    D-->>H: réponses du jour, par option et par site
```

## Côté DotDojo

- L'origine du site doit figurer dans `Widget:AllowedOrigins` ([Configuration](../reference/configuration.md)).
- La réponse est en cache une heure ; 60 appels par minute et par adresse.
- La réponse du visiteur est comptée, de façon anonyme, sous le nom du site
  ([ADR 0012](../adr/0012-comptage-anonyme-question-du-jour.md)). Le widget envoie ensuite l'événement
  `dotdojo-answer` : la page hôte peut l'écouter pour afficher les totaux du jour (`event.detail.tally`).

## Personnaliser

Quelques propriétés CSS posées sur l'élément changent les couleurs, la police et les arrondis, et rien d'autre :

```css
dotdojo-question-du-jour {
  --dotdojo-ink: #1f2937;      /* texte et bordures */
  --dotdojo-paper: #ffffff;    /* fond de la carte */
  --dotdojo-head: #e5e7eb;     /* bande du titre */
  --dotdojo-accent: #0f75a0;   /* bouton et lien */
  --dotdojo-font: "Source Sans 3", sans-serif;
  --dotdojo-radius: 8px;       /* coins de la carte */
}
```

Les bonnes et les mauvaises réponses gardent leurs couleurs, écrites en foncé.

## Côté site hôte

- CSP : ajouter l'origine de DotDojo à `script-src`, `connect-src`, `img-src` et `style-src`. Le style du widget est
  un fichier servi par DotDojo, jamais une balise `<style>` : `'unsafe-inline'` n'est pas nécessaire.
- Intégrité (SRI) : `integrity="sha384-…"` fige le script, mais le widget ne reçoit alors plus ses corrections.
- Le script n'insère les textes reçus que par `textContent`. Son style vit dans un Shadow DOM et ne touche pas la
  page.

Une variante Blazor WebAssembly existe (`src/Widget`, servie sous `/widget/a`). Elle sert de démonstration : elle
pèse 350 fois plus. Les mesures sont dans l'[ADR 0008](../adr/0008-widget-web-component-natif.md).

## Image pour LinkedIn

La même question, en image, pour un post :

```text
GET /question-du-jour/image?lang=fr&format=paysage&date=2026-12-20
```

| Paramètre | Valeurs | Défaut |
|---|---|---|
| `lang` | `fr`, `en` | `fr` |
| `format` | `paysage` (1200 × 627), `carre` (1080 × 1080) | `paysage` |
| `date` | `AAAA-MM-JJ`, du 13/12/2026 (mise en ligne) à aujourd'hui + 60 jours | aujourd'hui (UTC, comme le widget) |

L'image montre le niveau, l'énoncé et les options dans l'ordre du widget, jamais la bonne réponse ni l'explication.
Un paramètre invalide donne `400`. L'image reste en cache jusqu'à minuit (Bruxelles) pour aujourd'hui et les jours à
venir, un jour pour une date passée. Le choix de SkiaSharp, les polices et les limites de la mise en page sont dans
l'[ADR 0013](../adr/0013-image-de-la-question-du-jour.md).
