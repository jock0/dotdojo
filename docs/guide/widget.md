# Widget « question du jour »

La question du jour s'affiche sur n'importe quel site autorisé, en deux lignes :

```html
<script src="https://dotdojo.maconsult.ltd/_content/DotDojo.Web/widget/dotdojo-question-du-jour.js" defer></script>
<dotdojo-question-du-jour lang="fr"></dotdojo-question-du-jour>
```

La page Question du jour donne ces deux lignes à copier, avec l'adresse publique du site
(`DotDojo:PublicBaseUrl`), jamais celle par laquelle la page a été demandée.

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
- Sur la page Question du jour de DotDojo, le détail par réponse vient de cet événement ; la carte « Aujourd'hui »,
  les tuiles, le graphique et le tableau sont repris de la page servie de nouveau après la réponse, qui lit les mêmes
  totaux que `GET /api/widget/stats`. Dans le tableau, le canal vaut `page` (la page ouverte directement), `lien`
  (la page ouverte par un lien qui nomme sa source, `?src=linkedin`) ou `widget` (le widget posé sur un site,
  toujours pour `autre`).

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
Un paramètre invalide donne `400`.

Une question longue rapetisse en paysage. Quand son énoncé ne tient plus en 22 px au moins, l'image paysage est
rendue quand même, avec l'en-tête `X-DotDojo-Hint: carre-recommande` : le carré la montre plus grande. DotDojo n'a
pas de page d'administration ; l'en-tête se lit avec `curl -s -D - -o /dev/null "<adresse de l'image>"`. Le
15/12/2026, 4 énoncés sur 622 sont concernés en français, 3 en anglais. L'image reste en cache jusqu'à minuit (Bruxelles) pour aujourd'hui et les jours à
venir, un jour pour une date passée. Le choix de SkiaSharp, les polices et les limites de la mise en page sont dans
l'[ADR 0013](../adr/0013-image-de-la-question-du-jour.md).
