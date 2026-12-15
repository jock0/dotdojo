namespace DotDojo.Modules.Questions.Domain.Answers;

/// <summary>
/// Ce que la page Question du jour montre des totaux du compteur : par jour, par source, par option, et la question la
/// plus ratée.
/// </summary>
public static class AnswerStatistics
{
    /// <summary>Les réponses de chaque jour de <paramref name="from"/> à <paramref name="to"/>, un jour sans réponse compris.</summary>
    public static IReadOnlyList<DayTally> ByDay(IReadOnlyCollection<DailyAnswerCount> counts, DateOnly from, DateOnly to)
    {
        ArgumentNullException.ThrowIfNull(counts);

        List<DayTally> days = [];
        for (DateOnly day = from; day <= to; day = day.AddDays(1))
        {
            days.Add(new DayTally(day, AnswerTally.Of(counts.Where(c => c.Day == day))));
        }

        return days;
    }

    /// <summary>
    /// Les réponses par source et par canal, de la plus active à la moins active. <c>autre</c> est toujours un widget
    /// posé sur un site non autorisé : ses lignes comptées par un lien avant le 15/12/2026, quand une source inconnue
    /// de <c>?src=</c> la donnait encore, rejoignent celles du widget.
    /// </summary>
    public static IReadOnlyList<SourceTally> BySource(IReadOnlyCollection<DailyAnswerCount> counts)
    {
        ArgumentNullException.ThrowIfNull(counts);

        return [.. counts
            .GroupBy(c => (c.Source, Channel: c.Source == AnswerSources.Other ? AnswerChannel.Widget : c.Channel))
            .Select(g => new SourceTally(g.Key.Source, g.Key.Channel, AnswerTally.Of(g)))
            .OrderByDescending(s => s.Tally.Answers)
            .ThenBy(s => s.Source, StringComparer.Ordinal)
            .ThenBy(s => s.Channel)];
    }

    /// <summary>Les réponses par site, tous canaux confondus, du plus actif au moins actif.</summary>
    public static IReadOnlyList<SiteTally> BySite(IReadOnlyCollection<DailyAnswerCount> counts)
    {
        ArgumentNullException.ThrowIfNull(counts);

        return [.. counts
            .GroupBy(c => c.Source, StringComparer.Ordinal)
            .Select(g => new SiteTally(g.Key, AnswerTally.Of(g)))
            .OrderByDescending(s => s.Tally.Answers)
            .ThenBy(s => s.Source, StringComparer.Ordinal)];
    }

    /// <summary>
    /// Combien de réponses ont choisi chaque lettre ; une réponse multiple (<c>A,C</c>) compte pour chacune de ses
    /// lettres.
    /// </summary>
    public static IReadOnlyDictionary<string, int> ByKey(IReadOnlyCollection<DailyAnswerCount> counts)
    {
        ArgumentNullException.ThrowIfNull(counts);

        Dictionary<string, int> keys = new(StringComparer.Ordinal);
        foreach (DailyAnswerCount count in counts)
        {
            foreach (string key in count.Option.Split(AnsweredOption.Separator))
            {
                keys[key] = keys.GetValueOrDefault(key) + count.Count;
            }
        }

        return keys;
    }

    /// <summary>
    /// Le nombre de sources externes : toutes les sources sauf la page de DotDojo elle-même, soit les sites autorisés,
    /// les liens nommés (<c>linkedin</c>) et <c>autre</c>.
    /// </summary>
    public static int Sites(IReadOnlyCollection<DailyAnswerCount> counts)
    {
        ArgumentNullException.ThrowIfNull(counts);

        return counts.Select(c => c.Source).Where(s => s != AnswerSources.Site).Distinct(StringComparer.Ordinal).Count();
    }

    /// <summary>
    /// La question au plus faible taux de bonnes réponses ; à égalité, celle qui a le plus de réponses. Nulle sans
    /// réponse.
    /// </summary>
    public static QuestionTally? MostMissed(IReadOnlyCollection<DailyAnswerCount> counts)
    {
        ArgumentNullException.ThrowIfNull(counts);

        return counts
            .GroupBy(c => c.QuestionId, StringComparer.Ordinal)
            .Select(g => new QuestionTally(g.Key, AnswerTally.Of(g)))
            .Where(q => q.Tally.Answers > 0)
            .OrderBy(q => (double)q.Tally.Correct / q.Tally.Answers)
            .ThenByDescending(q => q.Tally.Answers)
            .ThenBy(q => q.QuestionId, StringComparer.Ordinal)
            .FirstOrDefault();
    }
}
