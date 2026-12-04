using Kad2.Core.Models;

namespace Kad2.Core.Stats;

/// <summary>"Antrenman 54/80" satırı için bir kitabın ilerlemesi.</summary>
public sealed record BookProgress(BookInfo Book, int Seen, int Total)
{
    public double Ratio => Total == 0 ? 0 : (double)Seen / Total;
}

/// <summary>Kitap ya da bölüm bazında başarı yüzdesi.</summary>
public sealed record AccuracyRow(string Id, string Title, int Correct, int Answered)
{
    public double Percent => Answered == 0 ? 0 : 100.0 * Correct / Answered;
}

/// <summary>Giriş ekranındaki ilerleme ve istatistik ekranındaki yüzdeler.</summary>
public static class ProgressStats
{
    public static bool IsSeen(IReadOnlyDictionary<string, QuestionStat> stats, string questionId)
        => stats.TryGetValue(questionId, out var stat) && stat.TotalCount > 0;

    public static int SeenCount(
        IEnumerable<Question> questions,
        IReadOnlyDictionary<string, QuestionStat> stats)
        => questions.Count(q => IsSeen(stats, q.Id));

    public static IReadOnlyList<BookProgress> ByBook(
        QuestionLibrary library,
        IReadOnlyDictionary<string, QuestionStat> stats)
        => library.Books
            .Select(b => new BookProgress(b.Book, SeenCount(b.Questions, stats), b.QuestionCount))
            .ToList();

    public static IReadOnlyList<AccuracyRow> BookAccuracy(
        QuestionLibrary library,
        IReadOnlyDictionary<string, QuestionStat> stats)
        => library.Books
            .Select(b => Accuracy(b.Book.Id, b.Book.Title, b.Questions, stats))
            .ToList();

    public static IReadOnlyList<AccuracyRow> ChapterAccuracy(
        BookLibrary book,
        IReadOnlyDictionary<string, QuestionStat> stats)
        => book.Chapters
            .Select(c => Accuracy(c.ChapterId, $"{c.Number}. {c.Title}", c.Questions, stats))
            .ToList();

    private static AccuracyRow Accuracy(
        string id,
        string title,
        IEnumerable<Question> questions,
        IReadOnlyDictionary<string, QuestionStat> stats)
    {
        var correct = 0;
        var answered = 0;

        foreach (var question in questions)
        {
            if (!stats.TryGetValue(question.Id, out var stat) || stat.TotalCount == 0)
            {
                continue;
            }

            correct += stat.CorrectCount;
            answered += stat.TotalCount;
        }

        return new AccuracyRow(id, title, correct, answered);
    }
}
