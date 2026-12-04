using Kad2.Core.Exam;

namespace Kad2.Core.Stats;

/// <summary>Kayıtta soru metni tutulmaz; yalnızca id ve seçilen orijinal harf.</summary>
public sealed record RecordedMistake(string QuestionId, string? SelectedOriginalKey)
{
    public bool WasBlank => SelectedOriginalKey is null;
}

/// <summary>Bir dersin kayıttaki sonucu.</summary>
public sealed record RecordedBookScore(string BookId, string Title, int Correct, int Total);

/// <summary>Bitmiş bir sınavın kaydı (stats_exams_v1).</summary>
public sealed record ExamRecord(
    string Id,
    DateTimeOffset Date,
    ExamMode Mode,
    int Total,
    int Correct,
    int Wrong,
    int Blank,
    IReadOnlyList<RecordedBookScore> Books,
    int DurationSeconds,
    bool Passed,
    IReadOnlyList<RecordedMistake> Mistakes)
{
    public TimeSpan Duration => TimeSpan.FromSeconds(DurationSeconds);

    public double Percent => Total == 0 ? 0 : 100.0 * Correct / Total;

    public static ExamRecord FromScore(
        string id,
        DateTimeOffset date,
        ExamMode mode,
        ExamScore score,
        IReadOnlyList<AnsweredQuestion> answered)
    {
        var mistakes = answered
            .Where(a => !a.IsCorrect)
            .Select(a => new RecordedMistake(a.Question.Id, a.SelectedOriginalKey))
            .ToList();

        return new ExamRecord(
            id,
            date,
            mode,
            score.Total,
            score.Correct,
            score.Wrong,
            score.Blank,
            score.Books.Select(b => new RecordedBookScore(b.Book.Id, b.Book.Title, b.Correct, b.Total)).ToList(),
            (int)Math.Round(score.Duration.TotalSeconds),
            score.Passed,
            mistakes);
    }
}
