using DotDojo.Web.Api;
using DotDojo.Web.Catalog;

namespace DotDojo.Web.Localization;

/// <summary>Les textes de l'interface, en français et en anglais.</summary>
internal static class UiText
{
    // Shared: header, footer, buttons.
    public static readonly Text Tagline = new(
        "One question, one explanation, no gap at the interview.",
        "Une question, une explication, zéro trou en entretien.");

    public static readonly Text Katas = new("Katas", "Katas");

    public static readonly Text Progress = new("Progress", "Progression");

    public static readonly Text About = new("About", "À propos");

    public static readonly Text Start = new("Start", "Commencer");

    public static readonly Text MainNavigation = new("Main navigation", "Navigation principale");

    public static readonly Text OtherLanguage = new("Lire en français", "Read in English");

    public static readonly Text AProject = new("a project by", "un projet");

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

    public static readonly Text HomeTitle = new("Practise .NET and Scrum like at the dojo.", "Révise .NET et Scrum comme au dojo.");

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
        "Quand ta préparation atteint le seuil, l'examen de grade s'ouvre : toutes les familles, aux niveaux de la ceinture.");

    /// <summary>Le lien de « Comment ça marche » vers la section des règles de la page À propos.</summary>
    public static readonly Text SeeTheRules = new("The rules", "Les règles");

    public static readonly Text StepBlack = new("3. Climb to black", "3. Monte jusqu'à la noire");

    public static readonly Text StepBlackText = new(
        "White, yellow, green, blue, brown, black: one belt for you, earned exam after exam.",
        "Blanche, jaune, verte, bleue, marron, noire : une ceinture pour toi, gagnée examen après examen.");

    public static readonly Text EmptyBank = new(
        "The question bank is empty: import it with import-questions (see the README).",
        "La banque de questions est vide : importe-la avec import-questions (voir le README).");

    // Question of the day.
    public static readonly Text QuestionOfTheDay = new("Question of the day", "Question du jour");

    public static readonly Text QuestionOfTheDayIntro = new(
        "The same question for everyone today, corrected on the spot. Tomorrow, another one.",
        "La même question pour tout le monde aujourd'hui, corrigée sur place. Demain, une autre.");

    public static readonly Text EmbedTitle = new("Put it on your site", "Pose-la sur ton site");

    public static readonly Text EmbedText = new(
        "Two lines in your page, a few kilobytes, no cookie. Your site must be on the list of allowed origins: ask for it.",
        "Deux lignes dans ta page, quelques kilo-octets, aucun cookie. Ton site doit figurer parmi les origines autorisées : demande-le.");

    // Modes (ADR 0011): Dojo mode counts, free mode opens every level and counts nothing.
    public static readonly Text DojoMode = new("Dojo mode", "Mode Dojo");

    public static readonly Text FreeMode = new("Free mode", "Mode libre");

    /// <summary>Le nom accessible de l'interrupteur, qui dit ce que fait le clic.</summary>
    public static readonly Text SwitchToFree = new(
        "Switch to free mode: every level open, nothing counted",
        "Passer en mode libre : tous les niveaux ouverts, rien de compté");

    public static readonly Text SwitchToDojo = new("Switch back to Dojo mode", "Repasser en Mode Dojo");

    public static readonly Text FreeBanner = new(
        "Every level is open, but nothing is counted: no mastery, no progress, no exam.",
        "Tous les niveaux sont ouverts, mais rien n'est compté : ni maîtrise, ni progression, ni examen.");

    public static readonly Text FreeCardText = new(
        "Everything is open, from Junior to Expert. Your answers are not recorded: no mastery, no progress, no exam. To earn your belts, switch back to Dojo mode.",
        "Tout est ouvert, de Junior à Expert. Tes réponses ne sont pas enregistrées : pas de maîtrise, pas de progression, pas d'examen. Pour gagner tes ceintures, repasse en Mode Dojo.");

    public static readonly Text FreeKataNotCounted = new("Free mode, this kata is not counted", "Mode libre, ce kata n'est pas compté");

    // Katas.
    public static readonly Text KatasEyebrow = new("I learn · free training", "J'apprends · entraînement libre");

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
        "Un kata = jusqu'à 10 questions sur un thème. Choisis ton niveau, puis ton thème. Les katas font monter ta maîtrise ; ta ceinture se gagne à l'examen.");

    public static readonly Text NextGradeLabel = new("Next grade", "Prochain grade");

    public static readonly Text NotEnoughAnswers = new("not enough answers yet", "pas encore assez de réponses");

    /// <summary>« Préparation : {0} % », complété dans le navigateur (wwwroot/progress.js).</summary>
    public static readonly Text ReadinessTemplate = new("Readiness: {0} %", "Préparation : {0} %");

    /// <summary>« seuil {0} % », complété dans le navigateur (wwwroot/progress.js).</summary>
    public static readonly Text ThresholdTemplate = new("pass mark {0} %", "seuil {0} %");

    public static readonly Text Begin = new("Start", "Débuter");

    public static readonly Text Continue = new("Continue", "Continuer");

    /// <summary>Le nom accessible d'une carte de thème : « Débuter le kata EF Core ».</summary>
    public static Text BeginKata(Text theme) => new($"Start the {theme.En} kata", $"Débuter le kata {theme.Fr}");

    /// <summary>Le même, quand le thème est entamé : « Continuer le kata EF Core ».</summary>
    public static Text ContinueKata(Text theme) => new($"Continue the {theme.En} kata", $"Continuer le kata {theme.Fr}");

    public static readonly Text ColourTheme = new("Colour theme", "Thème de couleurs");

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

    public static readonly Text Why = new("why?", "pourquoi ?");

    public static readonly Text StampValid = new("RIGHT", "VALIDÉ");

    public static readonly Text StampReview = new("REVIEW", "À REVOIR");

    public static readonly Text RightAnswer = new("Right answer", "Bonne réponse");

    public static readonly Text YourAnswer = new("Your answer", "Ta réponse");

    // Result.
    public static readonly Text YourAnswers = new("Your answers", "Tes réponses");

    public static readonly Text WhatNow = new("What now?", "Et maintenant ?");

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
        new($"Take your exam: {BeltColor(grade).En} belt", $"Passe ton examen : ceinture {BeltColor(grade).Fr}");

    /// <summary>« Passe ton examen : ceinture {0} », complété dans le navigateur (wwwroot/progress.js).</summary>
    public static readonly Text TakeYourExamTemplate = new("Take your exam: {0} belt", "Passe ton examen : ceinture {0}");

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
    public const int ReadinessMinimumAnswers = 5;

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
        new($"Readiness {readiness} % of the {passPercent} % required", $"Préparation {readiness} % sur {passPercent} % requis");

    /// <summary>Une famille sous 5 réponses aux niveaux de l'examen : « 2 réponses sur 5 minimum ».</summary>
    public static Text AnswersOutOfMinimum(int answers) => new(
        $"{answers} of the 5 answers needed",
        $"{answers} {(answers <= 1 ? "réponse" : "réponses")} sur 5 minimum");

    public static readonly Text AllGradesPassed = new(
        "Black belt: every grade passed.",
        "Ceinture noire : tous les grades sont passés.");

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
        new($"Grade exam: {BeltColor(grade).En} belt", $"Passage de grade : ceinture {BeltColor(grade).Fr}");

    /// <summary>Le délai avant de repasser un examen raté, en heures entières (arrondi au-dessus).</summary>
    public static Text RetakeIn(int hours) =>
        new($"You can take this exam again in {hours} h.", $"Tu pourras repasser cet examen dans {hours} h.");

    /// <summary>Le message de fin d'un examen de grade.</summary>
    public static Text GradeOutcome(string grade, bool passed) => passed
        ? new($"Well done: you earn the {BeltColor(grade).En} belt!", $"Bravo : tu obtiens la ceinture {BeltColor(grade).Fr} !")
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

    public static readonly Text NothingToReview = new("Nothing to review: well done.", "Rien à revoir : bravo.");

    public static readonly Text NoProgressYet = new(
        "No kata yet. Your progress is kept in this browser, without an account.",
        "Pas encore de kata. Ta progression est gardée dans ce navigateur, sans compte.");

    public static readonly Text KatasCompleted = new("Katas completed", "Katas terminés");

    // About.
    public static readonly Text AboutTitle = new("A dojo open to all.", "Un dojo ouvert à tous.");

    public static readonly Text AboutIntro = new(
        "DotDojo is free, without ads and without a mandatory account. The questions are original and reviewed; the code is public.",
        "DotDojo est gratuit, sans publicité et sans compte obligatoire. Les questions sont originales et relues ; le code est public.");

    public static readonly Text OpenCode = new("The code is open", "Le code est ouvert");

    public static readonly Text OpenCodeText = new(
        ".NET 10 modular monolith, EF Core, Dapper, messaging with outbox/inbox, Blazor. Every choice is explained in an ADR.",
        "Monolithe modulaire .NET 10, EF Core, Dapper, messagerie avec outbox/inbox, Blazor. Chaque choix est expliqué dans un ADR.");

    public static readonly Text SeeTheCode = new("See the code", "Voir le code");

    public static readonly Text OpenDocs = new("So is the documentation", "La documentation aussi");

    public static readonly Text OpenDocsText = new(
        "The architecture, the modules and the decisions, with diagrams.",
        "L'architecture, les modules et les décisions, avec des schémas.");

    public static readonly Text ReadTheDocs = new("Read the docs", "Lire la doc");

    public static readonly Text WhoIsBehind = new("Who is behind it?", "Qui est derrière ?");

    public static readonly Text WhoIsBehindText = new(
        "M.A CONSULT SRL, .NET architecture and development.",
        "M.A CONSULT SRL, architecture et développement .NET.");

    /// <summary>Les règles du dojo (ADR 0011), dans l'ordre de la section « Les règles » : un titre, un texte.</summary>
    public static IReadOnlyList<(Text Title, Text Body)> Rules { get; } =
    [
        (new("Katas", "Katas"), new(
            "A kata is up to 10 questions on one theme, each answer corrected and explained at once. You choose the level, then the theme. Katas have no effect on your belt.",
            "Un kata, c'est jusqu'à 10 questions sur un thème, chaque réponse corrigée et expliquée aussitôt. Tu choisis le niveau, puis le thème. Les katas n'ont aucun effet sur ta ceinture.")),
        (new("Mastery", "Maîtrise"), new(
            "A question is worth the points of its level: junior 1, medior 2, senior 3, expert 4. It counts when your last answer to it is right. Mastery measures how much of the bank you cover; it does not open the exam.",
            "Une question vaut les points de son niveau : junior 1, medior 2, senior 3, expert 4. Elle compte quand ta dernière réponse est juste. La maîtrise mesure ce que tu couvres de la banque ; elle n'ouvre pas l'examen.")),
        (new("Readiness", "Préparation"), new(
            "In each family, the success rate of your last 20 answers at the levels of the next exam; a family with fewer than 5 answers counts 0 %. Then the mean weighted by family: C# and the language 25 %, Architecture and web 25 %, Data 20 %, Scrum 20 %, Practices 10 %.",
            "Dans chaque famille, le taux de réussite de tes 20 dernières réponses aux niveaux de l'examen visé ; une famille qui en a moins de 5 compte 0 %. Puis la moyenne pondérée par famille : C# et langage 25 %, Architecture et web 25 %, Données 20 %, Scrum 20 %, Pratiques 10 %.")),
        (new("Pass marks", "Seuils"), new(
            "The exam button appears when your readiness reaches the pass mark of the exam: 70 % for yellow, 75 % for green and blue, 80 % for brown, 85 % for black.",
            "Le bouton de l'examen apparaît quand ta préparation atteint le seuil de réussite de l'examen : 70 % pour la jaune, 75 % pour la verte et la bleue, 80 % pour la marron, 85 % pour la noire.")),
        (new("Exam grids", "Grilles d'examen"), new(
            "Yellow: 20 questions, 70 % junior and 30 % medior. Green: 25 questions, 40 % junior and 60 % medior. Blue: 30 questions, half medior, half senior. Brown: 35 questions, 80 % senior and 20 % expert. Black: 40 questions, half senior, half expert, 90 seconds per question, and 70 % needed in every family of at least 4 questions. Every exam mixes the five families with the weights of readiness.",
            "Jaune : 20 questions, 70 % junior et 30 % medior. Verte : 25 questions, 40 % junior et 60 % medior. Bleue : 30 questions, moitié medior, moitié senior. Marron : 35 questions, 80 % senior et 20 % expert. Noire : 40 questions, moitié senior, moitié expert, 90 secondes par question, et 70 % exigés dans chaque famille d'au moins 4 questions. Chaque examen mélange les cinq familles avec les poids de la préparation.")),
        (new("Retake", "Repassage"), new(
            "A failed exam can be taken again after 24 hours. A belt once earned is never lost.",
            "Un examen raté se repasse après 24 heures. Une ceinture acquise ne se perd jamais.")),
        (new("Levels unlocked", "Déblocage des niveaux"), new(
            "In Dojo mode, katas offer the levels of the next exam and the levels below: Junior and Medior at the white and yellow belts, Senior as well from the green belt, Expert as well from the blue belt.",
            "En Mode Dojo, les katas proposent les niveaux de l'examen visé et les niveaux inférieurs : Junior et Medior en ceinture blanche et jaune, Senior en plus dès la verte, Expert en plus dès la bleue.")),
        (new("Free mode", "Mode libre"), new(
            "Every level is open, but nothing is counted: no readiness, no mastery, no questions to review, no exam. Answers given in free mode are not taken back when you return to Dojo mode.",
            "Tous les niveaux sont ouverts, mais rien n'est compté : ni préparation, ni maîtrise, ni questions à revoir, ni examen. Les réponses données en mode libre ne sont pas reprises quand tu repasses en Mode Dojo."))
    ];

    // Privacy.
    public static readonly Text PrivacyTitle = new("Privacy", "Confidentialité");

    public static readonly Text PrivacyNoAccount = new(
        "DotDojo asks for no account, no e-mail address and no name. There is no advertising and no tracker.",
        "DotDojo ne demande ni compte, ni adresse mail, ni nom. Il n'y a ni publicité, ni traceur.");

    public static readonly Text PrivacyCookie = new(
        "One cookie only, set when you choose a colour theme in the header: dotdojo.theme keeps that choice for a year, and nothing else.",
        "Un seul cookie, posé quand tu choisis un thème de couleurs dans l'en-tête : dotdojo.theme retient ce choix pendant un an, rien d'autre.");

    public static readonly Text PrivacyLearnerId = new(
        "To keep your progress, your browser draws a random identifier on your first kata and keeps it in its local storage. Your answers are recorded on the server under this identifier only, which says nothing about you.",
        "Pour garder ta progression, ton navigateur tire un identifiant au hasard à ton premier kata et le garde dans son stockage local. Tes réponses sont enregistrées sur le serveur sous ce seul identifiant, qui ne dit rien de toi.");

    public static readonly Text PrivacyErase = new(
        "Clearing the data of this site in your browser cuts the link: your next kata starts a new progression.",
        "Effacer les données de ce site dans ton navigateur coupe le lien : ton prochain kata démarre une nouvelle progression.");

    // Errors, by the codes the application returns.
    public static Text Error(string? code) => code switch
    {
        "Katas.NoQuestions" => new(
            "This theme has no question at this level yet.",
            "Ce thème n'a pas encore de question à ce niveau."),
        "Katas.NotFound" => new("This kata does not exist.", "Ce kata n'existe pas."),
        "Katas.AlreadyCompleted" => new("This kata is already completed.", "Ce kata est déjà terminé."),
        "Katas.AlreadyAnswered" => new("This question already has an answer.", "Cette question a déjà sa réponse."),
        "Katas.ConcurrentAnswer" => new(
            "Another answer crossed yours: reload the page.",
            "Une autre réponse a croisé la tienne : recharge la page."),
        "Katas.NothingToReview" => new("Nothing left to review in this kata.", "Plus rien à revoir dans ce kata."),
        "Katas.Expired" => new("Time is up: the exam is closed.", "Le temps est écoulé : l'examen est clos."),
        "Grades.RetakeTooSoon" => new(
            "A failed grade exam can be taken again after 24 hours.",
            "Un examen de grade raté se repasse après 24 heures."),
        "Grades.AlreadyEarned" => new("You already have this belt.", "Tu as déjà cette ceinture."),
        "Grades.NotNext" => new("Belts are earned in order.", "Les ceintures se passent dans l'ordre."),
        "Grades.NotOpen" => new("This grade exam opens soon.", "Cet examen de grade ouvre bientôt."),
        "Grades.FreeMode" => new(
            "No grade exam in free mode: switch back to Dojo mode.",
            "Pas d'examen de grade en mode libre : repasse en Mode Dojo."),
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
            : new($"Keep going. {notions} to review: the explanations are there for that.", $"Continue. {notionsFr} à revoir : les explications sont là pour ça.");
    }

    /// <summary>Le libellé du bouton qui relance les questions ratées.</summary>
    public static Text RedoMissed(int missed) => missed == 1
        ? new("Redo the missed question", "Refaire la question ratée")
        : new($"Redo the {missed} missed questions", $"Refaire les {missed} questions ratées");
}
