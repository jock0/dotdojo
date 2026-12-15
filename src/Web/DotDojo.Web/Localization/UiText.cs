using DotDojo.Web.Api;
using DotDojo.Web.Catalog;

namespace DotDojo.Web.Localization;

/// <summary>
/// Les textes de l'interface, en français et en anglais. En français, une espace insécable
/// (<c>\u00A0</c>, voir <see cref="Typography"/>) précède <c>? ! ; :</c> et <c>%</c>.
/// </summary>
internal static class UiText
{
    private const string NoBreak = Typography.NoBreakSpace;

    // Shared: header, footer, buttons.
    public static readonly Text Tagline = new(
        "One question, one explanation, no gap at the interview.",
        "Une question, une explication, zéro trou en entretien.");

    public static readonly Text Katas = new("Katas", "Katas");

    public static readonly Text Progress = new("Progress", "Progression");

    public static readonly Text About = new("About", "À propos");

    public static readonly Text MainNavigation = new("Main navigation", "Navigation principale");

    public static readonly Text OtherLanguage = new("Lire en français", "Read in English");

    public static readonly Text AProject = new("a project by", "un projet de");

    public static readonly Text Licenses = new(
        "code under the MIT licence · questions under CC BY-SA 4.0",
        "code sous licence MIT · questions sous CC BY-SA 4.0");

    public static readonly Text SourceCode = new("Source code", "Code source");

    public static readonly Text Documentation = new("Documentation", "Documentation");

    public static readonly Text Privacy = new("Privacy", "Confidentialité");

    public static readonly Text Loading = new("Loading…", "Chargement…");

    /// <summary>« 1 question », « 14 questions ».</summary>
    public static Text QuestionCount(int count) => count == 1
        ? new("1 question", "1 question")
        : new($"{count} questions", $"{count} questions");

    /// <summary>« {0} questions », complété dans le navigateur (wwwroot/progress.js).</summary>
    public static readonly Text QuestionCountTemplate = new("{0} questions", "{0} questions");

    /// <summary>Les questions d'un thème à un niveau : « 2 questions en Junior » ; sans niveau, « 14 questions ».</summary>
    public static Text QuestionCountAt(int count, string? level) => level is null
        ? QuestionCount(count)
        : new($"{QuestionCount(count).En} at {level}", $"{QuestionCount(count).Fr} en {level}");

    // Home.
    public static readonly Text HomeBadge = new("Free · no account · FR / EN", "Gratuit · sans compte · FR / EN");

    public static readonly Text HomeTitle = new("Practise .NET and Scrum like at the dojo", "Révise .NET et Scrum comme au dojo");

    public static readonly Text StartAKata = new("Start a kata", "Commencer un kata");

    public static readonly Text ChooseDiscipline = new("Choose your discipline", "Choisis ta discipline");

    public static readonly Text HowItWorks = new("How it works", "Comment ça marche");

    public static readonly Text StepTrain = new("1. Train", "1. Entraîne-toi");

    public static readonly Text StepTrainText = new(
        "Katas of up to ten questions, theme by theme, each answer corrected and explained. Your mastery grows with them.",
        "Des katas de dix questions au plus, thème par thème, chaque réponse corrigée et expliquée. Ta maîtrise grandit avec eux.");

    public static readonly Text StepGrade = new("2. Take your grade", "2. Passe ton grade");

    public static readonly Text StepGradeText = new(
        "When your readiness reaches the pass mark, the grade exam opens: every family, at the levels of the belt.",
        "Quand ta préparation atteint le seuil, l'examen de grade s'ouvre\u00A0: toutes les familles, aux niveaux de la ceinture.");

    /// <summary>Le lien de « Comment ça marche » vers la section des règles de la page À propos.</summary>
    public static readonly Text SeeTheRules = new("The rules", "Les règles");

    public static readonly Text StepBlack = new("3. Climb to black", "3. Monte jusqu'à la noire");

    public static readonly Text StepBlackText = new(
        "White, yellow, green, blue, brown, black: one belt for you, earned exam after exam.",
        "Blanche, jaune, verte, bleue, marron, noire\u00A0: une ceinture pour toi, gagnée examen après examen.");

    public static readonly Text EmptyBank = new(
        "The question bank is empty: import it with import-questions (see the README).",
        "La banque de questions est vide\u00A0: importe-la avec import-questions (voir le README).");

    // Question of the day.
    public static readonly Text QuestionOfTheDay = new("Question of the day", "Question du jour");

    public static readonly Text QuestionOfTheDayIntro = new(
        "The same question for everyone today, corrected on the spot. Tomorrow, another one.",
        "La même question pour tout le monde aujourd'hui, corrigée sur place. Demain, une autre.");

    /// <summary>Le titre de la page Question du jour ; le menu garde « Question du jour ».</summary>
    public static readonly Text QuestionOfTheDayTitle = new(".NET question of the day", "Question du jour");

    public static readonly Text Today = new("Today", "Aujourd'hui");

    /// <summary>« 1 réponse », « 12 réponses ».</summary>
    public static Text AnswerCount(int count) => count == 1
        ? new("1 answer", "1 réponse")
        : new($"{count} answers", $"{count} réponses");

    /// <summary>
    /// Le même nombre, complété dans le navigateur (wwwroot/question-du-jour.js) : un modèle pour une réponse, un pour
    /// plusieurs.
    /// </summary>
    public static readonly Text AnswerCountOneTemplate = new("{0} answer", "{0} réponse");

    /// <summary>Voir <see cref="AnswerCountOneTemplate"/>.</summary>
    public static readonly Text AnswerCountManyTemplate = new("{0} answers", "{0} réponses");

    public static readonly Text RightAnswers = new("Right answers", "Bonnes réponses");

    /// <summary>Ce qui s'affiche à la place d'un taux tant que personne n'a répondu.</summary>
    public const string NoValue = "—";

    public static readonly Text DetailAfterAnswer = new(
        "The detail by answer and by site shows once you have answered, so as to give nothing away before.",
        "Le détail par réponse et par site s'affiche quand tu as répondu, pour ne rien dévoiler avant.");

    public static readonly Text ByAnswer = new("By answer", "Par réponse");

    public static readonly Text BySite = new("By site", "Par site");

    public static readonly Text GoFurtherTitle = new("Want more?", $"Envie d'aller plus loin{NoBreak}?");

    public static readonly Text GoFurtherText = new(
        "A kata of 10 questions on the same theme is waiting for you.",
        "Un kata de 10 questions sur le même thème t'attend.");

    public static readonly Text TakeAKata = new("Take a kata →", "Faire un kata →");

    public static readonly Text WhoAnswers = new("Who answers, and from where?", $"Qui répond, et d'où{NoBreak}?");

    public static readonly Text WhoAnswersText = new(
        "An anonymous count: for each answer, we keep only the question, the option chosen and the site it comes from. No cookie, no identifier.",
        $"Un comptage anonyme{NoBreak}: pour chaque réponse, on garde seulement la question, l'option choisie et le site d'où elle vient. Ni cookie, ni identifiant.");

    public static readonly Text AnswersLastDays = new("Answers, last 7 days", "Réponses, 7 derniers jours");

    public static readonly Text SitesShowingIt = new("Sites showing it", "Sites qui l'affichent");

    public static readonly Text MostMissed = new("Most missed question", "Question la plus ratée");

    public static readonly Text AnswersPerDay = new("Answers per day", "Réponses par jour");

    /// <summary>Le jour de la semaine, abrégé : « lun », « Mon ».</summary>
    public static Text WeekDay(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => new("Mon", "lun"),
        DayOfWeek.Tuesday => new("Tue", "mar"),
        DayOfWeek.Wednesday => new("Wed", "mer"),
        DayOfWeek.Thursday => new("Thu", "jeu"),
        DayOfWeek.Friday => new("Fri", "ven"),
        DayOfWeek.Saturday => new("Sat", "sam"),
        _ => new("Sun", "dim")
    };

    /// <summary>Le nom accessible d'une barre du graphique : « lun : 12 réponses ».</summary>
    public static Text DayBar(DayOfWeek day, int count) =>
        new($"{WeekDay(day).En}: {AnswerCount(count).En}", $"{WeekDay(day).Fr}{NoBreak}: {AnswerCount(count).Fr}");

    public static readonly Text BySource = new("By source", "Par source");

    public static readonly Text Site = new("Site", "Site");

    public static readonly Text Integration = new("Integration", "Intégration");

    public static readonly Text Answers = new("Answers", "Réponses");

    public static readonly Text Right = new("Right", "Bonnes");

    public static readonly Text NoAnswerYet = new("No answer yet this week.", "Pas encore de réponse cette semaine.");

    /// <summary>La source des réponses venues d'un site inconnu, telle que l'API la renvoie.</summary>
    public const string OtherSource = "autre";

    /// <summary>Le nom d'une source : le site tel quel, sauf « autre » (« other » en anglais).</summary>
    public static Text SourceName(string source) => source == OtherSource
        ? new("other", "autre")
        : new(source, source);

    /// <summary>La façon dont une source affiche la question : la page, le widget, ou un lien venu de l'API JSON.</summary>
    public static Text Channel(string channel) => channel switch
    {
        "Widget" => new("widget", "widget"),
        "Link" => new("API (link)", "API (lien)"),
        _ => new("page", "page")
    };

    public static readonly Text EmbedTitle = new("Put it on your site", "Mets-la sur ton site");

    public static readonly Text WidgetTitle = new("The widget", "Le widget");

    public static readonly Text WidgetPill = new("2 lines, no code", "2 lignes, sans code");

    public static readonly Text WidgetText = new(
        "The card above, with the correction on the spot. You can change a few colours, the font and the corners, not the rest.",
        "La carte ci-dessus, avec la correction sur place. Tu peux changer quelques couleurs, la police et les arrondis, pas le reste.");

    public static readonly Text JsonApiTitle = new("The JSON API", "L'API JSON");

    public static readonly Text JsonApiPill = new("your layout", "ta présentation");

    public static readonly Text JsonApiText = new(
        "Your server reads the question and shows it as it likes, for instance on one line in the footer, like maconsult.ltd. The answer link leads here.",
        "Ton serveur lit la question et l'affiche comme il veut, par exemple sur une ligne en pied de page, comme maconsult.ltd. Le lien de réponse renvoie ici.");

    /// <summary>La phrase des deux façons d'intégrer la question, avant le lien vers M.A CONSULT.</summary>
    public static readonly Text EmbedOriginsLead = new(
        "Two ways, depending on whether you want our card as it is or your own layout. Either way, your site must first be allowed: ask ",
        "Deux façons, selon que tu veux notre carte telle quelle ou ta propre présentation. Dans les deux cas, ton site doit d'abord être autorisé\u00A0: demande-le à ");

    /// <summary>La fin de la même phrase, après le lien.</summary>
    public static readonly Text EmbedOriginsTail = new(", who publishes DotDojo.", ", qui édite DotDojo.");

    // Modes (ADR 0011): Dojo mode counts, free mode opens every level and counts nothing. A label starts with a capital
    // ("Mode libre"), a sentence does not ("repasse en mode Dojo"); Dojo is a name and keeps its capital.
    public static readonly Text DojoMode = new("Dojo mode", "Mode Dojo");

    public static readonly Text FreeMode = new("Free mode", "Mode libre");

    /// <summary>Le nom accessible de l'interrupteur, qui dit ce que fait le clic.</summary>
    public static readonly Text SwitchToFree = new(
        "Switch to free mode: every level open, nothing counted",
        "Passer en mode libre\u00A0: tous les niveaux ouverts, rien de compté");

    public static readonly Text SwitchToDojo = new("Switch back to Dojo mode", "Repasser en mode Dojo");

    public static readonly Text FreeBanner = new(
        "Every level is open, but nothing is counted: no mastery, no progress, no exam.",
        "Tous les niveaux sont ouverts, mais rien n'est compté\u00A0: ni maîtrise, ni progression, ni examen.");

    public static readonly Text FreeCardText = new(
        "Everything is open, from Junior to Expert. Your answers are not recorded: no mastery, no progress, no exam. To earn your belts, switch back to Dojo mode.",
        "Tout est ouvert, de Junior à Expert. Tes réponses ne sont pas enregistrées\u00A0: pas de maîtrise, pas de progression, pas d'examen. Pour gagner tes ceintures, repasse en mode Dojo.");

    public static readonly Text FreeKataNotCounted = new("Free mode, this kata is not counted", "Mode libre, ce kata n'est pas compté");

    // Katas.
    public static readonly Text KatasEyebrow = new("Dojo mode · every kata counts", "Mode Dojo · chaque kata compte");

    public static readonly Text KatasEyebrowFree = new("Free mode · nothing is counted", "Mode libre · rien n'est compté");

    public static readonly Text Play = new("Play", "Jouer");

    /// <summary>Le nom accessible d'une carte en mode libre : « Jouer le kata EF Core ».</summary>
    public static Text PlayKata(Text theme) => new($"Play the {theme.En} kata", $"Jouer le kata {theme.Fr}");

    /// <summary>Le filtre « tous les niveaux » quand certains sont fermés : « Tous (Junior + Medior) ».</summary>
    public static Text AllOpenLevels(IReadOnlyCollection<string> open) => open.Count == Levels.Count
        ? AllLevels
        : new($"All ({string.Join(" + ", open)})", $"Tous ({string.Join(" + ", open)})");

    /// <summary>Le modèle du même filtre, complété dans le navigateur (wwwroot/progress.js) : « Tous ({0}) ».</summary>
    public static readonly Text AllOpenLevelsTemplate = new("All ({0})", "Tous ({0})");

    /// <summary>Le titre d'un niveau fermé : « Se débloque à la ceinture verte ».</summary>
    public static Text UnlocksAt(string grade) =>
        new($"Unlocks at the {BeltColor(grade).En} belt", $"Se débloque à la ceinture {BeltColor(grade).Fr}");

    /// <summary>La note sous les niveaux : « Senior se débloque à la ceinture verte ».</summary>
    public static Text LevelUnlocksAt(string level, string grade) =>
        new($"{level} unlocks at the {BeltColor(grade).En} belt", $"{level} se débloque à la ceinture {BeltColor(grade).Fr}");

    public static readonly Text KatasIntro = new(
        "A kata = up to 10 questions on one theme. Choose your level, then your theme. Katas raise your mastery; your belt is earned at the exam.",
        "Un kata = jusqu'à 10 questions sur un thème. Choisis ton niveau, puis ton thème. Les katas font monter ta maîtrise\u00A0; ta ceinture se gagne à l'examen.");

    public static readonly Text NextGradeLabel = new("Next grade", "Prochain grade");

    public static readonly Text NotEnoughAnswers = new("not enough answers yet", "pas encore assez de réponses");

    /// <summary>« Préparation : {0} % », complété dans le navigateur (wwwroot/progress.js).</summary>
    public static readonly Text ReadinessTemplate = new("Readiness: {0}%", "Préparation\u00A0: {0}\u00A0%");

    /// <summary>« seuil {0} % », complété dans le navigateur (wwwroot/progress.js).</summary>
    public static readonly Text ThresholdTemplate = new("pass mark {0}%", "seuil {0}\u00A0%");

    /// <summary>« {0} % », la maîtrise d'une carte de thème complétée dans le navigateur (wwwroot/progress.js).</summary>
    public static readonly Text PercentTemplate = new("{0}%", "{0}\u00A0%");

    public static readonly Text Begin = new("Start", "Débuter");

    public static readonly Text Continue = new("Continue", "Continuer");

    /// <summary>Le nom accessible d'une carte de thème : « Débuter le kata EF Core ».</summary>
    public static Text BeginKata(Text theme) => new($"Start the {theme.En} kata", $"Débuter le kata {theme.Fr}");

    /// <summary>Le même, quand le thème est entamé : « Continuer le kata EF Core ».</summary>
    public static Text ContinueKata(Text theme) => new($"Continue the {theme.En} kata", $"Continuer le kata {theme.Fr}");

    /// <summary>Le nom du bouton de thème de l'en-tête, qui passe au thème suivant.</summary>
    public static Text ThemeButton(Text theme) => new(
        $"Theme: {theme.En}, click to change",
        $"Thème : {theme.Fr}, cliquer pour changer");

    public static readonly Text Level = new("Level", "Niveau");

    public static readonly Text AllLevels = new("All", "Tous");

    public static readonly Text Family = new("Family", "Famille");

    public static readonly Text AllFamilies = new("All", "Toutes");

    public static readonly Text Kata = new("Kata", "Kata");

    public static readonly Text NoThemeAtLevel = new(
        "No theme has questions at this level yet.",
        "Aucun thème n'a encore de question à ce niveau.");

    // Kata.
    public static readonly Text Preparing = new("Preparing your kata…", "Préparation de ton kata…");

    public static readonly Text BackToKatas = new("Back to the katas", "Retour aux katas");

    public static readonly Text Question = new("Question", "Question");

    public static readonly Text ChooseOne = new("One answer", "Une réponse");

    // The number of right answers of a question with several: "2 answers", "2 réponses".
    public static readonly Text ChooseSeveralTemplate = new("{0} answers", "{0} réponses");

    public static readonly Text Skip = new("Skip", "Passer");

    public static readonly Text Validate = new("Check", "Valider");

    public static readonly Text Next = new("Next question", "Question suivante");

    public static readonly Text SeeResult = new("See my result", "Voir mon résultat");

    public static readonly Text Correct = new("Correct", "Correct");

    public static readonly Text ToReview = new("To review", "À revoir");

    public static readonly Text Why = new("why?", "pourquoi\u00A0?");

    public static readonly Text StampValid = new("RIGHT", "VALIDÉ");

    public static readonly Text StampReview = new("REVIEW", "À REVOIR");

    public static readonly Text RightAnswer = new("Right answer", "Bonne réponse");

    public static readonly Text YourAnswer = new("Your answer", "Ta réponse");

    // Result.
    public static readonly Text YourAnswers = new("Your answers", "Tes réponses");

    public static readonly Text WhatNow = new("What now?", "Et maintenant\u00A0?");

    public static readonly Text AnotherKata = new("Another kata", "Autre kata");

    public static readonly Text SeeProgress = new("See my progress", "Voir ma progression");

    public static readonly Text ShareOnLinkedIn = new("Share on LinkedIn", "Partager sur LinkedIn");

    // Grade exam: the only exam (ADR 0011), one per belt.
    public static readonly Text Exam = new("Exam", "Examen");

    public static readonly Text CorrectedAtTheEnd = new("corrected at the end", "correction à la fin");

    /// <summary>Le bouton de la page Progression, au seuil : « Passer ma ceinture jaune ».</summary>
    public static Text TakeMyBelt(string grade) =>
        new($"Take my {BeltColor(grade).En} belt", $"Passer ma ceinture {BeltColor(grade).Fr}");

    /// <summary>Le bouton de l'accueil, au seuil : « Passe ton examen : ceinture jaune ».</summary>
    public static Text TakeYourExam(string grade) =>
        new($"Take your exam: {BeltColor(grade).En} belt", $"Passe ton examen\u00A0: ceinture {BeltColor(grade).Fr}");

    /// <summary>« Passe ton examen : ceinture {0} », complété dans le navigateur (wwwroot/progress.js).</summary>
    public static readonly Text TakeYourExamTemplate = new("Take your exam: {0} belt", "Passe ton examen\u00A0: ceinture {0}");

    /// <summary>La fin d'un examen réussi : « Ceinture jaune obtenue ».</summary>
    public static Text BeltEarned(string grade) =>
        new($"{char.ToUpperInvariant(BeltColor(grade).En[0])}{BeltColor(grade).En[1..]} belt earned", $"Ceinture {BeltColor(grade).Fr} obtenue");

    public static readonly Text ExamFailed = new("Exam failed, retake in 24 h", "Examen échoué, repassage dans 24 h");

    public static readonly Text ByFamily = new("By family", "Par famille");

    public static readonly Text Navigation = new("Navigation", "Navigation");

    public static readonly Text AnsweredLegend = new("answered", "répondue");

    public static readonly Text MarkedLegend = new("to review", "à revoir");

    public static readonly Text Mark = new("Mark for review", "Marquer pour revoir");

    public static readonly Text Unmark = new("Remove the mark", "Retirer la marque");

    public static readonly Text Previous = new("Previous", "Précédente");

    public static readonly Text NextShort = new("Next", "Suivante");

    public static readonly Text FinishExam = new("Finish the exam", "Terminer l'examen");

    public static readonly Text ConfirmFinishExam = new("Yes, finish now", "Oui, terminer maintenant");

    public static readonly Text TimeLeft = new("Time left", "Temps restant");

    public static readonly Text TimerNote = new(
        "The timer reflects the end time kept by the server.",
        "Le minuteur affiché reflète l'heure de fin stockée côté serveur.");

    public static readonly Text ExamDone = new("Exam completed", "Examen terminé");

    public static readonly Text NoAnswer = new("No answer", "Sans réponse");

    public static readonly Text Corrections = new("The correction", "La correction");

    public static Text Unanswered(int count) => count == 1
        ? new("One question has no answer yet.", "Une question n'a pas encore de réponse.")
        : new($"{count} questions have no answer yet.", $"{count} questions n'ont pas encore de réponse.");

    // Progress.

    /// <summary>« 1 question maîtrisée sur 14 », « 5 questions maîtrisées sur 14 ».</summary>
    public static Text MasteredQuestions(int mastered, int questions) => new(
        $"{mastered} of {questions} {(questions == 1 ? "question" : "questions")} mastered",
        mastered <= 1
            ? $"{mastered} question maîtrisée sur {questions}"
            : $"{mastered} questions maîtrisées sur {questions}");

    /// <summary>Les réponses qu'il faut à une famille, aux niveaux de l'examen, avant que sa préparation compte (ADR 0011).</summary>
    public const int ReadinessMinimumAnswers = DotDojo.Common.Domain.Grades.GradeReadiness.MinimumAnswers;

    public static readonly Text Readiness = new("Readiness", "Préparation");

    public static readonly Text ReadinessHelp = new(
        "Success rate over your 20 latest answers of the theme.",
        "Taux de réussite sur tes 20 dernières réponses du thème.");

    public static readonly Text Mastery = new("Mastery", "Maîtrise");

    public static readonly Text MasteryHelp = new(
        "A question counts its points (junior 1 to expert 4) when your latest answer to it is right.",
        "Une question compte ses points (junior 1 à expert 4) quand ta dernière réponse est juste.");

    public static readonly Text MasteryByFamily = new("Mastery by family", "Maîtrise par famille");

    public static readonly Text Themes = new("Themes", "Thèmes");

    public static readonly Text YourBelt = new("Your belt", "Ta ceinture");

    public static readonly Text Grades = new("Grades", "Grades");

    public static readonly Text Soon = new("soon", "bientôt");

    public static readonly Text Earned = new("earned", "acquise");

    public static readonly Text Locked = new("locked", "verrouillée");

    public static readonly Text NextGrade = new("next", "prochaine");

    public static readonly Text WorkOnFirst = new("Work on first", "À travailler en priorité");

    public static readonly Text GradeReadinessHelp = new(
        "Success rate of your 20 latest answers in each family, at the levels of the exam, weighted like the exam.",
        "Taux de réussite de tes 20 dernières réponses de chaque famille, aux niveaux de l'examen, pondéré comme l'examen.");

    public static readonly Text AnswerAFewKatas = new(
        "Answer a few katas of these families",
        "Réponds à quelques katas de ces familles");

    /// <summary>« Préparation 25 % sur 70 % requis ».</summary>
    public static Text ReadinessOutOf(int readiness, int passPercent) =>
        new($"Readiness {readiness}% of the {passPercent}% required", $"Préparation {readiness}\u00A0% sur {passPercent}\u00A0% requis");

    /// <summary>Une famille sous 5 réponses aux niveaux de l'examen : « 2 réponses sur 5 minimum ».</summary>
    public static Text AnswersOutOfMinimum(int answers) => new(
        $"{answers} of the 5 answers needed",
        $"{answers} {(answers <= 1 ? "réponse" : "réponses")} sur 5 minimum");

    public static readonly Text AllGradesPassed = new(
        "Black belt: every grade passed.",
        "Ceinture noire\u00A0: tous les grades sont passés.");

    /// <summary>La couleur d'une ceinture, seule (« jaune »), pour l'insérer dans une phrase.</summary>
    public static Text BeltColor(string belt) => belt switch
    {
        "Yellow" => new("yellow", "jaune"),
        "Green" => new("green", "verte"),
        "Blue" => new("blue", "bleue"),
        "Brown" => new("brown", "marron"),
        "Black" => new("black", "noire"),
        _ => new("white", "blanche")
    };

    /// <summary>La classe CSS qui donne sa couleur à une icône de ceinture : <c>belt-yellow</c>.</summary>
    public static string BeltClass(string? belt) => $"belt-{BeltColor(belt ?? "White").En}";

    /// <summary>Le nom d'une ceinture (White, Yellow, Green, Blue, Brown, Black), avec le mot « ceinture ».</summary>
    public static Text BeltName(string belt)
    {
        Text color = BeltColor(belt);
        return new($"{char.ToUpperInvariant(color.En[0])}{color.En[1..]} belt", $"Ceinture {color.Fr}");
    }

    /// <summary>Le titre et le bouton d'un examen de grade : « Passage de grade : ceinture jaune ».</summary>
    public static Text GradeExamTitle(string grade) =>
        new($"Grade exam: {BeltColor(grade).En} belt", $"Passage de grade\u00A0: ceinture {BeltColor(grade).Fr}");

    /// <summary>Le délai avant de repasser un examen raté, en heures entières (arrondi au-dessus).</summary>
    public static Text RetakeIn(int hours) =>
        new($"You can take this exam again in {hours} h.", $"Tu pourras repasser cet examen dans {hours} h.");

    /// <summary>Le message de fin d'un examen de grade.</summary>
    public static Text GradeOutcome(string grade, bool passed) => passed
        ? new($"Well done: you earn the {BeltColor(grade).En} belt!", $"Bravo\u00A0: tu obtiens la ceinture {BeltColor(grade).Fr}\u00A0!")
        : new(
            "Not this time. Train on the themes to work on first, then take it again in 24 h.",
            "Pas cette fois. Entraîne-toi sur les thèmes à travailler en priorité, puis repasse-le dans 24 h.");

    /// <summary>Le fichier de l'illustration d'une ceinture, dans wwwroot ; la blanche par défaut.</summary>
    public static string BeltImage(string? belt) => belt switch
    {
        "Yellow" => "dotdojo-ceinture-jaune.svg",
        "Green" => "dotdojo-ceinture-verte.svg",
        "Blue" => "dotdojo-ceinture-bleue.svg",
        "Brown" => "dotdojo-ceinture-marron.svg",
        "Black" => "dotdojo-ceinture-noire.svg",
        _ => "dotdojo-ceinture-blanche.svg"
    };

    public static readonly Text QuestionsToReview = new("Questions to review", "Questions à revoir");

    public static readonly Text NothingToReview = new("Nothing to review: well done.", "Rien à revoir\u00A0: bravo.");

    public static readonly Text NoProgressYet = new(
        "No kata yet. Your progress is kept in this browser, without an account.",
        "Pas encore de kata. Ta progression est gardée dans ce navigateur, sans compte.");

    public static readonly Text KatasCompleted = new("Katas completed", "Katas terminés");

    // Privacy: the cookies as the code sets them (Browser/Preference.cs for the theme, the mode and the language,
    // ASP.NET Core for the antiforgery token, with its default options: a session cookie).
    public static readonly Text PrivacyTitle = new("Privacy", "Confidentialité");

    public static readonly Text PrivacyNoAccount = new(
        "DotDojo asks for no account, no e-mail address and no name. There is no advertising and no tracker.",
        "DotDojo ne demande ni compte, ni adresse mail, ni nom. Il n'y a ni publicité, ni traceur.");

    public static readonly Text PrivacyCookies = new(
        "Four cookies at most, none for advertising or for measuring your visits:",
        "Quatre cookies au plus, aucun pour la publicité ni pour mesurer tes visites\u00A0:");

    public static readonly Text PrivacyThemeCookie = new(
        "set only when you change the colour theme in the header: it keeps that choice for a year, and nothing else.",
        "posé seulement quand tu changes de thème de couleurs dans l'en-tête\u00A0: il retient ce choix pendant un an, rien d'autre.");

    public static readonly Text PrivacyModeCookie = new(
        "set only when you switch between Dojo mode and free mode: it keeps that choice for a year, and nothing else.",
        "posé seulement quand tu passes du mode Dojo au mode libre ou l'inverse\u00A0: il retient ce choix pendant un an, rien d'autre.");

    public static readonly Text PrivacyLanguageCookie = new(
        "set only when you choose FR or EN in the header: it keeps that choice for a year, so that the address of the site opens in your language, and nothing else.",
        $"posé seulement quand tu choisis FR ou EN dans l'en-tête{NoBreak}: il retient ce choix pendant un an, pour que l'adresse du site s'ouvre dans ta langue, rien d'autre.");

    public static readonly Text PrivacyPreferenceCookies = new(
        "The theme, mode and language cookies are preference cookies, strictly functional: they track nothing and go to no one else.",
        $"Les cookies de thème, de mode et de langue sont des cookies de préférences, strictement fonctionnels{NoBreak}: ils ne servent à aucun suivi et ne sont transmis à personne.");

    public static readonly Text PrivacyAntiforgeryCookie = new(
        "set by ASP.NET Core, which runs the site, from the first page you open: a random token that protects the site against requests forged by another site. It says nothing about you and is deleted when you close your browser.",
        "posé par ASP.NET Core, sur lequel tourne le site, dès la première page ouverte\u00A0: un jeton tiré au hasard qui protège le site contre les requêtes forgées par un autre site. Il ne dit rien de toi et s'efface quand tu fermes ton navigateur.");

    public static readonly Text PrivacyLearnerId = new(
        "To keep your progress, your browser draws a random identifier on your first kata and keeps it in its local storage. Your answers are recorded on the server under this identifier only, which says nothing about you.",
        "Pour garder ta progression, ton navigateur tire un identifiant au hasard à ton premier kata et le garde dans son stockage local. Tes réponses sont enregistrées sur le serveur sous ce seul identifiant, qui ne dit rien de toi.");

    public static readonly Text PrivacyErase = new(
        "Clearing the data of this site in your browser cuts the link: your next kata starts a new progression.",
        "Effacer les données de ce site dans ton navigateur coupe le lien\u00A0: ton prochain kata démarre une nouvelle progression.");

    public static readonly Text PrivacyAnonymousCount = new(
        "The question of the day counts its answers anonymously: for each answer, DotDojo keeps only the day, the question, the option chosen, whether it is right and the site it comes from, added up per day. Nothing else: no IP address, no cookie, no identifier. To limit abuse, the address of a call stays in memory for the time of that limit, about a minute; it is never recorded or logged.",
        $"La question du jour compte ses réponses de façon anonyme{NoBreak}: pour chaque réponse, DotDojo garde seulement le jour, la question, l'option choisie, si elle est juste et le site d'où elle vient, additionnés par jour. Rien d'autre{NoBreak}: ni adresse IP, ni cookie, ni identifiant. Pour limiter les abus, l'adresse d'un appel reste en mémoire le temps de cette limite, une minute environ{NoBreak}; elle n'est jamais enregistrée ni journalisée.");

    /// <summary>
    /// Le code d'erreur de l'écran, pas de l'application, quand l'adresse d'un kata nomme un thème qui n'existe pas.
    /// </summary>
    public const string UnknownThemeError = "Web.UnknownTheme";

    /// <summary>Le titre de la page qui démarre un kata, quand son thème n'existe pas.</summary>
    public static readonly Text UnknownTheme = new("Unknown theme", "Thème inconnu");

    // Errors, by the codes the application returns.
    public static Text Error(string? code) => code switch
    {
        "Katas.NoQuestions" => new(
            "This theme has no question at this level yet.",
            "Ce thème n'a pas encore de question à ce niveau."),
        "Katas.NotFound" => new("This kata does not exist.", "Ce kata n'existe pas."),
        UnknownThemeError => new("This theme does not exist.", "Ce thème n'existe pas."),
        "Katas.AlreadyCompleted" => new("This kata is already completed.", "Ce kata est déjà terminé."),
        "Katas.AlreadyAnswered" => new("This question already has an answer.", "Cette question a déjà sa réponse."),
        "Katas.ConcurrentAnswer" => new(
            "Another answer crossed yours: reload the page.",
            "Une autre réponse a croisé la tienne\u00A0: recharge la page."),
        "Katas.NothingToReview" => new("Nothing left to review in this kata.", "Plus rien à revoir dans ce kata."),
        "Katas.Expired" => new("Time is up: the exam is closed.", "Le temps est écoulé\u00A0: l'examen est clos."),
        "Grades.RetakeTooSoon" => new(
            "A failed grade exam can be taken again after 24 hours.",
            "Un examen de grade raté se repasse après 24 heures."),
        "Grades.AlreadyEarned" => new("You already have this belt.", "Tu as déjà cette ceinture."),
        "Grades.NotNext" => new("Belts are earned in order.", "Les ceintures se passent dans l'ordre."),
        "Grades.NotOpen" => new("This grade exam opens soon.", "Cet examen de grade ouvre bientôt."),
        "Grades.FreeMode" => new(
            "No grade exam in free mode: switch back to Dojo mode.",
            "Pas d'examen de grade en mode libre\u00A0: repasse en mode Dojo."),
        "Katas.LevelLocked" => new(
            "This level is not open at your belt yet.",
            "Ce niveau n'est pas encore ouvert à ta ceinture."),
        _ => new("Something went wrong. Try again in a moment.", "Un souci est survenu. Réessaie dans un instant.")
    };

    /// <summary>Nombre de points de la pastille ; les niveaux gardent leur nom anglais dans les deux langues.</summary>
    public static int LevelDots(string level) => level switch
    {
        "Junior" => 1,
        "Medior" => 2,
        "Senior" => 3,
        "Expert" => 4,
        _ => 0
    };

    /// <summary>Les niveaux, du plus simple au plus difficile, tels que les filtres les proposent.</summary>
    public static IReadOnlyList<string> Levels { get; } = ["Junior", "Medior", "Senior", "Expert"];

    public static Text FamilyName(ThemeFamily family) => family switch
    {
        ThemeFamily.Language => new("C# and the language", "C# et langage"),
        ThemeFamily.Data => new("Data", "Données"),
        ThemeFamily.Architecture => new("Architecture and web", "Architecture et web"),
        ThemeFamily.Practices => new("Practices", "Pratiques"),
        _ => new("Scrum", "Scrum")
    };

    public static Text FamilyTopics(ThemeFamily family) => family switch
    {
        ThemeFamily.Language => new("C#, async, LINQ, performance", "C#, async, LINQ, performance"),
        ThemeFamily.Data => new("EF Core, SQL, caching", "EF Core, SQL, cache"),
        ThemeFamily.Architecture => new("ASP.NET Core, Blazor, DI, messaging…", "ASP.NET Core, Blazor, DI, messaging…"),
        ThemeFamily.Practices => new("Testing, DevOps, AI", "Tests, DevOps, IA"),
        _ => new("Theory, roles, events, artifacts", "Théorie, rôles, événements, artefacts")
    };

    /// <summary>Le message sous le score d'un kata terminé.</summary>
    public static Text ResultMessage(int correct, int total)
    {
        int missed = total - correct;
        if (missed == 0)
        {
            return new("Flawless. Nothing to review on this kata.", "Sans faute. Rien à revoir sur ce kata.");
        }

        string notions = missed == 1 ? "One notion" : $"{missed} notions";
        string notionsFr = missed == 1 ? "Une notion" : $"{missed} notions";
        return correct * 100 / total >= 70
            ? new($"Well done. {notions} to review before your next interview.", $"Bien joué. {notionsFr} à revoir avant ton prochain entretien.")
            : new($"Keep going. {notions} to review: the explanations are there for that.", $"Continue. {notionsFr} à revoir\u00A0: les explications sont là pour ça.");
    }

    /// <summary>Le libellé du bouton qui relance les questions ratées.</summary>
    public static Text RedoMissed(int missed) => missed == 1
        ? new("Redo the missed question", "Refaire la question ratée")
        : new($"Redo the {missed} missed questions", $"Refaire les {missed} questions ratées");
}
