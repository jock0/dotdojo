# ADR 0013 — L'image de la question du jour, dessinée par SkiaSharp

## Contexte

La question du jour part deux fois par semaine sur LinkedIn, en image. DotDojo la produit lui-même :
`GET /question-du-jour/image?lang=fr|en&format=paysage|carre&date=AAAA-MM-JJ` rend un PNG de 1200 × 627 ou
1080 × 1080, avec la carte de la question telle que la page la montre (thème Dojo) : niveau, énoncé, options, sans la
bonne réponse ni l'explication, et en pied le logo et l'adresse de la page.

L'image doit se dessiner dans le conteneur du site (`mcr.microsoft.com/dotnet/aspnet`), sans navigateur.

## Décision

- **SkiaSharp** (licence MIT), avec `SkiaSharp.NativeAssets.Linux.NoDependencies` : la bibliothèque native ne demande
  ni fontconfig ni aucun paquet système ; l'image Docker ne change pas. La publication `linux-x64` n'embarque que la
  bibliothèque de Linux.
- **Le dessin est de la présentation** : il vit dans `DotDojo.Web` (`QuestionImage/`), qui ne connaît aucun module.
  La question vient de `IDojoApi.GetQuestionOfTheDayAsync`, que l'hôte implémente au-dessus de la requête du module
  Questions. Elle arrive en `QuestionView`, le type qui ne porte jamais les bonnes réponses ni l'explication : l'image
  ne peut pas les dessiner.
- **Polices embarquées** dans l'assembly, sous la SIL Open Font License (fichiers `OFL-*.txt` à côté) : Inter 400, 600
  et 800, les fichiers que le site sert (sous-ensemble latin), et Plus Jakarta Sans 800 pour le titre et le nom
  DotDojo (fontsource 5.3.1, sous-ensemble latin). Skia ne lit pas le WOFF2 : les fichiers sont décompressés en
  TrueType, sans perte (mêmes glyphes, mêmes tables).
- **Mise en page calculée avant le dessin** (`QuestionCardLayout`) : les tests lisent chaque texte dessiné et chaque
  position, sans analyser l'image.
- **Cache** : en mémoire et `Cache-Control: public, max-age` jusqu'à minuit à Bruxelles pour aujourd'hui et les jours
  à venir, jamais au-delà de minuit UTC, quand le widget change de question ; un jour pour une date passée (seule une
  nouvelle banque la changerait). Les appels suivent la limite du widget, 60 par minute et par adresse.
- **Dates** : du 13/12/2026, mise en ligne, à aujourd'hui + 60 jours ; le jour est le jour UTC, comme le widget.

## Alternatives écartées

- **Chromium sans interface** (Playwright, PuppeteerSharp) : le rendu exact de la page, mais un navigateur de plusieurs
  centaines de Mo dans l'image et un processus à surveiller, pour deux images par semaine.
- **ImageSharp.Drawing** : en .NET pur, sans bibliothèque native. Sa licence (Six Labors Split License) est gratuite
  pour un projet open source, mais ce n'est pas une licence OSI : une condition de plus à suivre pour le code MIT de
  DotDojo.

## Conséquences et limites

- Pas de mise en forme typographique (HarfBuzz) : ni crénage ni ligatures. Le widget coupe déjà les ligatures
  d'Inter (`=>` ne devient pas une flèche).
- Le sous-ensemble latin des polices n'a pas de flèche : `→` est dessinée `->`. Un test vérifie que chaque caractère
  de la banque a son glyphe.
- Les textes prennent la plus grande taille qui tient : énoncé de 34 à 18 px en paysage (options à 85 %, deux
  colonnes), de 46 à 24 px en carré (une colonne). Au plus petit, les options sont coupées à trois, deux puis une
  ligne avec une ellipse, l'énoncé en dernier. Toute la banque publiée tient sans coupure dans les deux langues et les
  deux formats (test) ; la plus serrée, `dotnet.messaging-0014`, descend à 18 px en paysage.
- **Carré recommandé** (15/12/2026) : en dessous de 22 px pour l'énoncé, la taille de son texte, le paysage se lit
  mal dans un fil. L'image paysage est rendue quand même, avec l'en-tête `X-DotDojo-Hint: carre-recommande` ; le
  carré n'en porte jamais. La taille dépend de toute la carte, options comprises, pas de la seule longueur de
  l'énoncé : le plus long de la banque, `dotnet.messaging-0018` (440 caractères en français), a des options courtes
  et tient à 22 px, sans en-tête ; sont concernés 4 énoncés sur 622 en français (de 18 à 21 px), 3 en anglais. Il
  n'y a pas de page d'administration où le signaler : l'en-tête suffit.
- Le pied écrit l'adresse de `DotDojo:PublicBaseUrl` sans son schéma (`dotdojo.maconsult.ltd`), suivie de
  `/question-du-jour` ou `/en/question-du-jour` : le réglage qui donne aussi l'adresse des extraits de la page
  Question du jour. Il remplace `Site:SiteAddress`, qui disait la même chose.
