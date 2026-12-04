namespace Kad2.Core.Stats;

/// <summary>
/// Bir sorunun geçmişi. Boş bırakılan sorular istatistiğe yazılmaz, bu yüzden
/// burada yalnızca cevaplanmış sorular bulunur.
/// </summary>
public sealed record QuestionStat(
    string QuestionId,
    int CorrectCount,
    int WrongCount,
    bool LastCorrect,
    DateTimeOffset LastAnsweredAt)
{
    public int TotalCount => CorrectCount + WrongCount;

    public QuestionStat Record(bool correct, DateTimeOffset at) => this with
    {
        CorrectCount = CorrectCount + (correct ? 1 : 0),
        WrongCount = WrongCount + (correct ? 0 : 1),
        LastCorrect = correct,
        LastAnsweredAt = at,
    };

    public static QuestionStat First(string questionId, bool correct, DateTimeOffset at)
        => new(questionId, correct ? 1 : 0, correct ? 0 : 1, correct, at);
}

/// <summary>Soru istatistiklerinin saf (yan etkisiz) güncellemeleri.</summary>
public static class QuestionStats
{
    /// <summary>Tek bir cevabı işler. Boş cevaplar bu fonksiyona hiç gelmemeli.</summary>
    public static IReadOnlyDictionary<string, QuestionStat> Record(
        IReadOnlyDictionary<string, QuestionStat> stats,
        string questionId,
        bool correct,
        DateTimeOffset at)
        => Record(stats, new[] { (questionId, correct) }, at);

    /// <summary>Bir sınavın cevaplanmış sorularını topluca işler.</summary>
    public static IReadOnlyDictionary<string, QuestionStat> Record(
        IReadOnlyDictionary<string, QuestionStat> stats,
        IEnumerable<(string QuestionId, bool Correct)> answers,
        DateTimeOffset at)
    {
        var next = new Dictionary<string, QuestionStat>(stats, StringComparer.Ordinal);

        foreach (var (questionId, correct) in answers)
        {
            if (string.IsNullOrEmpty(questionId))
            {
                continue;
            }

            next[questionId] = next.TryGetValue(questionId, out var existing)
                ? existing.Record(correct, at)
                : QuestionStat.First(questionId, correct, at);
        }

        return next;
    }

    /// <summary>Son cevabı yanlış olan sorular: "Yanlışlarım" listesi.</summary>
    public static IReadOnlyList<QuestionStat> CurrentMistakes(
        IReadOnlyDictionary<string, QuestionStat> stats)
        => stats.Values
            .Where(s => !s.LastCorrect)
            .OrderByDescending(s => s.LastAnsweredAt)
            .ToList();
}
