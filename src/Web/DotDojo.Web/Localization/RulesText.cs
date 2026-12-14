using System.Globalization;
using DotDojo.Web.Api;
using DotDojo.Web.Catalog;

namespace DotDojo.Web.Localization;

/// <summary>
/// Les textes de la page des règles (À propos), en français et en anglais. Chaque nombre vient de
/// <see cref="DojoRules"/>, donc des constantes du domaine : aucun chiffre n'est écrit ici. En français, une espace
/// insécable (<c>\u00A0</c>, voir <see cref="Typography"/>) précède <c>? ! ; :</c> et <c>%</c>.
/// </summary>
internal static class RulesText
{
    public static readonly Text Title = new("The rules of the dojo", "Les règles du dojo");

    // The summary, in five pieces: the second and the fourth are in bold.
    public static readonly Text SummaryLead = new("In two sentences: ", "En deux phrases\u00A0: ");
    public static readonly Text SummaryTrain = new("you train with katas", "tu t'entraînes avec les katas");
    public static readonly Text SummaryMiddle = new(", and when you are ready, ", ", et quand tu es prêt, ");
    public static readonly Text SummaryExam = new("you take an exam to earn your belt", "tu passes un examen pour gagner ta ceinture");

    public static readonly Text SummaryTail = new(
        ". Everything below explains how we know you are ready.",
        ". Tout le reste ci-dessous explique comment on sait que tu es prêt.");

    // The path, in four steps.
    public static readonly Text PathLabel = new("Your path, in four steps", "Ton parcours, en quatre étapes");
    public static readonly Text StepTrain = new("1. Train", "1. Entraîne-toi");

    public static Text StepTrainText(int questions) => new(
        $"Katas of {questions} questions at most, on the theme of your choice",
        $"Des katas de {questions} questions maximum, sur le thème de ton choix");

    public static readonly Text StepGauge = new("2. Fill your gauge", "2. Remplis ta jauge");
    public static readonly Text StepGaugeLead = new("Your right answers raise your ", "Tes bonnes réponses font monter ta ");
    public static readonly Text Readiness = new("readiness", "préparation");
    public static readonly Text StepOpen = new("3. The exam opens", "3. L'examen s'ouvre");

    public static readonly Text StepOpenText = new(
        "The button appears when the gauge reaches the line",
        "Le bouton apparaît quand la jauge atteint la ligne");

    public static readonly Text StepBelt = new("4. Earn your belt", "4. Gagne ta ceinture");

    public static readonly Text StepBeltText = new(
        "Pass the exam, and your new belt is yours for good",
        "Réussis l'examen, et ta nouvelle ceinture est à toi pour toujours");

    // The belts.
    public static Text BeltsTitle(int belts) => new(
        $"{Capitalize(Number(belts).En)} belts, one at a time",
        $"{Capitalize(Number(belts).Fr)} ceintures, une seule à la fois");

    public static readonly Text BeltsStart = new("You start at ", "Tu commences en ");
    public static readonly Text BeltsThen = new(", then you go up in order: ", ", puis tu montes dans l'ordre\u00A0: ");
    public static readonly Text BeltsEachLead = new(". Each belt is earned by ", ". Chaque ceinture se gagne par ");
    public static readonly Text BeltsOneExam = new("one exam", "un seul examen");
    public static readonly Text BeltsEachTail = new(", which mixes every family of questions.", ", qui mélange toutes les familles de questions.");

    // The readiness.
    public static readonly Text ReadinessTitle = new("Readiness", "La préparation");
    public static readonly Text ReadinessQuestion = new(": are you ready for the exam?", "\u00A0: es-tu prêt pour l'examen\u00A0?");
    public static readonly Text GaugeLead = new("It is ", "C'est ");
    public static readonly Text GaugeRange = new("a gauge from 0 to 100%", "une jauge de 0 à 100\u00A0%");
    public static readonly Text GaugeTail = new(", like an average at school. It is worked out in two steps.", ", comme une moyenne à l'école. Elle se calcule en deux temps.");
    public static readonly Text MarkTitle = new("One mark per family.", "Une note par famille.");
    public static readonly Text MarkLead = new(" We look at your ", " On regarde tes ");

    public static Text LatestAnswers(int window) => new($"{window} latest answers", $"{window} dernières réponses");

    public static readonly Text MarkTail = new(
        " in the family, keeping only the questions at the levels of your next exam.",
        " dans la famille, en ne gardant que les questions du niveau de ton prochain examen.");

    public static Text MarkExample(int correct, int window) => new(
        $" For example, {correct} right out of {window}: your mark is ",
        $" Exemple\u00A0: {correct} bonnes sur {window}, ta note est de ");

    public static readonly Text WeightsTitle = new("An average with weights.", "Une moyenne avec coefficients.");
    public static readonly Text WeightsLead = new(" Some families count more than others: ", " Certaines familles comptent plus que d'autres\u00A0: ");

    public static Text ExampleTitle(string belt, string next) => new(
        $"Example: {UiText.BeltColor(belt).En} belt, next exam the {UiText.BeltColor(next).En} one",
        $"Exemple\u00A0: ceinture {UiText.BeltColor(belt).Fr}, prochain examen la {UiText.BeltColor(next).Fr}");

    public static readonly Text ColumnFamily = new("Family", "Famille");
    public static readonly Text ColumnMark = new("Your mark", "Ta note");
    public static readonly Text ColumnWeight = new("Weight", "Coefficient");
    public static readonly Text ColumnPoints = new("Points earned", "Points gagnés");

    public static Text RowMark(RulesExampleRow row) => row.Answers < DojoRules.MinimumAnswers
        ? new($"Only {row.Answers} answers = 0%", $"{row.Answers} réponses seulement = 0\u00A0%")
        : new($"{row.Correct} right out of {row.Answers} = {row.Percent}%", $"{row.Correct} bonnes sur {row.Answers} = {row.Percent}\u00A0%");

    public static Text Points(decimal points) => new(
        points.ToString("0.##", CultureInfo.InvariantCulture),
        points.ToString("0.##", CultureInfo.GetCultureInfo("fr-FR")));

    public static readonly Text YourReadiness = new("Your readiness", "Ta préparation");

    public static Text GaugeLine(string belt, int percent) => new(
        $"{Capitalize(UiText.BeltColor(belt).En)} line: {percent}%",
        $"Ligne de la {UiText.BeltColor(belt).Fr}\u00A0: {percent}\u00A0%");

    public static Text GaugeLabel(int readiness, string belt, int line) => new(
        $"Readiness of the example: {readiness}%, for a {UiText.BeltColor(belt).En} line at {line}%",
        $"Préparation de l'exemple\u00A0: {readiness}\u00A0%, pour une ligne de la {UiText.BeltColor(belt).Fr} à {line}\u00A0%");

    public static Text Missing(int percent) => new($"{percent}% short.", $"Il manque {percent}\u00A0%.");
    public static readonly Text WhyLead = new(" Why does ", " Pourquoi ");
    public static readonly Text WhyTail = new(" give 0? A family needs ", " donne 0\u00A0? Il faut ");

    public static Text AtLeastAnswers(int minimum) => new($"at least {minimum} answers", $"au moins {minimum} réponses");

    public static Text FixText(RulesExampleRow fixedRow, string family, int readiness, bool opens) => new(
        $" to count. One more answer in {family} is enough: with {fixedRow.Correct} right out of {fixedRow.Answers} ({fixedRow.Percent}%), it brings {Points(fixedRow.Points).En} points, the gauge goes to {readiness}%{(opens ? " and the button appears" : "")}.",
        $" dans une famille pour qu'elle compte. Une seule réponse de plus en {family} suffit\u00A0: avec {fixedRow.Correct} bonnes sur {fixedRow.Answers} ({fixedRow.Percent}\u00A0%), elle rapporte {Points(fixedRow.Points).Fr} points, la jauge passe à {readiness}\u00A0%{(opens ? " et le bouton apparaît" : "")}.");

    public static readonly Text RecentOnly = new(
        "Only your recent answers count: as you improve, your old mistakes drop out of the calculation little by little.",
        "Seules tes réponses récentes comptent\u00A0: si tu progresses, tes anciennes erreurs sortent peu à peu du calcul.");

    // The pass marks.
    public static readonly Text LineTitle = new("The line to reach for each exam", "La ligne à atteindre pour chaque examen");
    public static readonly Text LineLead = new("It is the same mark you will need to ", "C'est la même note que celle qu'il faudra pour ");
    public static readonly Text LinePass = new("pass", "réussir");

    public static readonly Text LineTail = new(
        " the exam: if you reach it in training, you stand a good chance on the day.",
        " l'examen\u00A0: si tu l'atteins à l'entraînement, tu as de bonnes chances le jour J.");

    // The exams.
    public static readonly Text ExamsTitle = new("The exams: longer and longer, harder and harder", "Les examens\u00A0: de plus en plus longs, de plus en plus durs");

    public static Text ExamsText(int families) => new(
        $"Each exam mixes the {Number(families).En} families with the same weights as the gauge. The higher the belt, the harder the questions:",
        $"Chaque examen mélange les {Number(families).Fr} familles avec les mêmes coefficients que la jauge. Plus la ceinture est haute, plus les questions sont difficiles\u00A0:");

    public static readonly Text ColumnBelt = new("Belt", "Ceinture");
    public static readonly Text ColumnQuestions = new("Questions", "Questions");
    public static readonly Text ColumnDifficulty = new("Difficulty of the questions", "Difficulté des questions");
    public static readonly Text ColumnPass = new("To pass", "Pour réussir");
    public static readonly Text ColumnExtra = new("Also", "En plus");

    public static Text RightAnswers(int percent) => new($"{percent}% right answers", $"{percent}\u00A0% de bonnes réponses");

    public static Text Difficulty(RulesExam exam) => new(
        string.Join(", ", exam.Levels.Select(l => $"{l.Level} {l.Percent}%")),
        string.Join(", ", exam.Levels.Select(l => $"{l.Level} {l.Percent}\u00A0%")));

    public static Text Extra(RulesExam exam)
    {
        List<Text> parts = [];
        if (exam.SecondsPerQuestion is { } seconds)
        {
            parts.Add(new($"⏱ {seconds} s per question", $"⏱ {seconds} s par question"));
        }

        if (exam.FamilyMinimumPercent is { } minimum)
        {
            parts.Add(new($"at least {minimum}% in every family", $"au moins {minimum}\u00A0% dans chaque famille"));
        }

        return new(string.Join(" · ", parts.Select(p => p.En)), string.Join(" · ", parts.Select(p => p.Fr)));
    }

    public static Text StrictTitle(string belt) => new(
        $"The {UiText.BeltColor(belt).En} belt, a true {UiText.BeltColor(belt).En} belt:",
        $"La {UiText.BeltColor(belt).Fr}, une vraie ceinture {UiText.BeltColor(belt).Fr}\u00A0:");

    public static readonly Text StrictLead = new(" you must be good ", " il faut être bon ");
    public static readonly Text StrictEverywhere = new("everywhere", "partout");

    public static Text StrictTail(int minimum, int questions, int pass) => new(
        $", not only on average. A family of {questions} questions or more under {minimum}% fails the exam, even with {pass}% overall.",
        $", pas seulement en moyenne. Une famille de {questions} questions ou plus sous {minimum}\u00A0% fait échouer l'examen, même avec {pass}\u00A0% au total.");

    // Good to know.
    public static readonly Text GoodToKnow = new("Good to know", "Bon à savoir");
    public static readonly Text RetakeTitle = new("⏳ Failed an exam?", "⏳ Examen raté\u00A0?");
    public static readonly Text RetakeLead = new("You can take it again ", "Tu peux le repasser ");

    public static Text Hours(int hours) => new($"{hours} hours", $"{hours} heures");

    public static readonly Text RetakeMiddle = new(" later. A belt once earned ", " plus tard. Une ceinture gagnée ");
    public static readonly Text NeverLost = new("is never lost", "ne se perd jamais");
    public static readonly Text UnlockTitle = new("🔒 Levels to unlock", "🔒 Niveaux à débloquer");

    public static Text UnlockFrom(bool first) => first ? new(string.Empty, string.Empty) : new("From ", "Dès la ");

    public static Text UnlockLevels(IReadOnlyList<string> levels, bool first) => new(
        $": {Join(levels, "and")}{(first ? "" : " as well")}.",
        $"\u00A0: {Join(levels, "et")}{(first ? "" : " en plus")}.");

    public static readonly Text And = new(" and ", " et ");
    public static readonly Text MasteryTitle = new("🎯 Your mastery per theme", "🎯 Ta maîtrise par thème");

    public static readonly Text MasteryLead = new(
        "On each theme, the share of the questions you got right the last time you saw them. Harder questions count more. It helps you choose your katas, but ",
        "Sur chaque thème, le pourcentage des questions que tu as réussies la dernière fois que tu les as vues. Les questions difficiles comptent plus. Elle t'aide à choisir tes katas, mais ");

    public static readonly Text MasteryNoExam = new("does not open the exam", "n'ouvre pas l'examen");
    public static readonly Text FreeTitle = new("🕊️ Free mode", "🕊️ Mode libre");
    public static readonly Text FreeLead = new("Every level is open, but ", "Tous les niveaux sont ouverts, mais ");
    public static readonly Text NothingCounted = new("nothing is counted", "rien n'est compté");

    public static readonly Text FreeTail = new(
        ": no gauge, no mastery, no exam. Handy to explore without pressure.",
        "\u00A0: ni jauge, ni maîtrise, ni examen. Pratique pour explorer sans pression.");

    /// <summary>Un nombre en toutes lettres, de un à douze ; au-delà, en chiffres.</summary>
    public static Text Number(int n) => n switch
    {
        1 => new("one", "une"),
        2 => new("two", "deux"),
        3 => new("three", "trois"),
        4 => new("four", "quatre"),
        5 => new("five", "cinq"),
        6 => new("six", "six"),
        7 => new("seven", "sept"),
        8 => new("eight", "huit"),
        9 => new("nine", "neuf"),
        10 => new("ten", "dix"),
        11 => new("eleven", "onze"),
        12 => new("twelve", "douze"),
        _ => new(n.ToString(CultureInfo.InvariantCulture), n.ToString(CultureInfo.InvariantCulture))
    };

    /// <summary>Le nom d'une ceinture avec sa majuscule : « Jaune », « Yellow ».</summary>
    public static Text BeltTitle(string belt) => new(
        Capitalize(UiText.BeltColor(belt).En), Capitalize(UiText.BeltColor(belt).Fr));

    private static string Capitalize(string text) =>
        text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    private static string Join(IReadOnlyList<string> items, string and) => items.Count switch
    {
        0 => string.Empty,
        1 => items[0],
        _ => $"{string.Join(", ", items.Take(items.Count - 1))} {and} {items[^1]}"
    };
}
