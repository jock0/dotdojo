# ADR 0012 — Question du jour : un comptage anonyme, en totaux par jour

## Contexte

La page Question du jour montre qui répond et d'où : réponses des sept derniers jours, part de bonnes réponses, sites
qui affichent la question, question la plus ratée. Il faut donc compter les réponses données sur la page de DotDojo
et dans le widget posé sur d'autres sites, sans compte et sans rien qui désigne la personne qui répond
([ADR 0007](0007-pas-de-comptes-au-mvp.md)).

## Décision

- **Un endpoint public** : `POST /api/widget/answer` `{ questionId, date, option }`, appelé une fois par question
  chargée, par le widget (variante B) quand le visiteur a répondu. La page de DotDojo l'appelle par le même widget.
- **Des totaux, pas des réponses** : la table `questions.question_of_the_day_answers` garde une ligne par jour,
  question, source, canal, option et verdict, avec un nombre. Ni adresse IP, ni cookie, ni user-agent, ni
  identifiant d'apprenant : il n'y a aucune colonne pour eux.
- **La source vient du serveur** : un appel d'un autre site prend le nom de son `Origin` s'il figure dans
  `Widget:AllowedOrigins`, sinon `autre`. La page de DotDojo compte sous `dotdojo.maconsult.ltd`, ou sous la source
  de son lien (`?src=maconsult.ltd`) si elle est acceptée : les sites autorisés et la liste
  `AnswerSources.LinkNames` (`linkedin`, pour les posts), seul endroit à compléter pour une nouvelle source. Une
  source inconnue dans `?src=` compte comme la page elle-même, sous `dotdojo.maconsult.ltd`.
- **Le canal** (page, widget, lien) distingue un même site qui affiche le widget et renvoie aussi vers la page.
- **Les abus** : une limite d'appels par adresse, tenue en mémoire par le limiteur d'ASP.NET Core (10 par minute
  par défaut, `Widget:AnswersPerMinute`). L'adresse n'est ni enregistrée ni journalisée.
- **La lecture** : `GET /api/widget/stats?days=7`. Le détail du jour par option ne s'y trouve pas : il revient
  seulement dans la réponse au `POST`, à qui vient de répondre.
- **Une seule source pour les totaux** (15/12/2026) : la requête `GetQuestionOfTheDayStatsQuery` garde ses totaux
  cinq minutes dans le cache du module (`ICacheService`), sous une clé qui porte une version ; la commande qui compte
  une réponse change la version, ce qui rend toutes les périodes périmées d'un coup. L'API et la page rendue par le
  serveur lisent ce même cache ; il n'y a plus de cache de sortie sur `/api/widget/stats`. Après sa réponse, la page
  Question du jour reprend la carte « Aujourd'hui », les tuiles, le graphique et le tableau de la page servie de
  nouveau, au lieu de recalculer la carte à partir de la réponse au `POST` : avant, la carte montrait le total
  d'après la réponse et les tuiles celui d'avant, une réponse de moins.
- **Le module Questions** garde le compteur : il choisit la question du jour et connaît ses bonnes réponses. Aucun
  autre module n'en a besoin, donc aucun événement d'intégration.

Écarté :

- **Une ligne par réponse** avec l'heure : plus précise, mais elle permettrait de recouper une réponse avec les
  journaux d'un proxy. Les totaux par jour suffisent à la page.
- **Un outil de mesure d'audience** : un traceur de plus, et un bandeau de consentement.
- **Un module dédié** : il devrait recevoir les questions par événement pour corriger une réponse, pour une seule
  table.

## Conséquences

- Les chiffres sont indicatifs : rien n'empêche un visiteur de recharger la page pour répondre de nouveau, dans la
  limite d'appels.
- La page de confidentialité dit ce qui est gardé, et rien d'autre.
- Derrière un proxy, la limite par adresse suppose `X-Forwarded-For` (`ASPNETCORE_FORWARDEDHEADERS_ENABLED`, activé
  dans l'image).
