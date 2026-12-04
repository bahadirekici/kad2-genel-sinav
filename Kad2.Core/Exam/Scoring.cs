using Kad2.Core.Models;

namespace Kad2.Core.Exam;

/// <summary>Bir sorunun sonucu. <see cref="SelectedOriginalKey"/> null ise boş bırakılmıştır.</summary>
public sealed record AnsweredQuestion(PresentedQuestion Presented, string? SelectedOriginalKey)
{
    public Question Question => Presented.Question;

    public bool IsBlank => SelectedOriginalKey is null;

    public bool IsCorrect => !IsBlank && Presented.IsCorrect(SelectedOriginalKey);

    public bool IsWrong => !IsBlank && !IsCorrect;
}

/// <summary>Bir bölümün sonucu (sonuç ekranında kitabın altında açılır liste).</summary>
public sealed record ChapterScore(
    string ChapterId,
    int ChapterNumber,
    string ChapterTitle,
    int Correct,
    int Total)
{
    public double Percent => Total == 0 ? 0 : 100.0 * Correct / Total;
}

/// <summary>Bir dersin (kitabın) sonucu ve barajı.</summary>
public sealed record BookScore(
    BookInfo Book,
    int Correct,
    int Wrong,
    int Blank,
    int Total,
    IReadOnlyList<ChapterScore> Chapters)
{
    /// <summary>Geçmek için gereken doğru sayısı: <c>ceil(soru x 0.6)</c>.</summary>
    public int RequiredCorrect => Scoring.RequiredCorrect(Total);

    public bool Passed => Correct >= RequiredCorrect;

    public double Percent => Total == 0 ? 0 : 100.0 * Correct / Total;
}

/// <summary>Sınavın tam sonucu.</summary>
public sealed record ExamScore(
    int Total,
    int Correct,
    int Wrong,
    int Blank,
    IReadOnlyList<BookScore> Books,
    TimeSpan Duration)
{
    public double Percent => Total == 0 ? 0 : 100.0 * Correct / Total;

    /// <summary>Her dersten en az %60 gerekir; biri kalırsa sınav kalmıştır.</summary>
    public bool Passed => Books.Count > 0 && Books.All(b => b.Passed);

    public IReadOnlyList<BookScore> FailedBooks => Books.Where(b => !b.Passed).ToList();
}

public static class Scoring
{
    public const double PassRatio = 0.60;

    public static int RequiredCorrect(int total)
        => total <= 0 ? 0 : (int)Math.Ceiling(total * PassRatio);

    public static ExamScore Score(
        ExamPaper paper,
        IReadOnlyList<string?> answers,
        TimeSpan duration)
        => Score(Combine(paper, answers), paper, duration);

    public static ExamScore Score(
        IReadOnlyList<AnsweredQuestion> answered,
        ExamPaper paper,
        TimeSpan duration)
    {
        var books = new List<BookScore>();

        foreach (var section in paper.Sections)
        {
            var items = answered
                .Where(a => string.Equals(a.Question.BookId, section.Book.Id, StringComparison.Ordinal))
                .ToList();

            if (items.Count == 0)
            {
                continue;
            }

            var chapters = items
                .GroupBy(a => (a.Question.ChapterId, a.Question.ChapterNumber, a.Question.ChapterTitle))
                .Select(g => new ChapterScore(
                    g.Key.ChapterId,
                    g.Key.ChapterNumber,
                    g.Key.ChapterTitle,
                    g.Count(a => a.IsCorrect),
                    g.Count()))
                .OrderBy(c => c.ChapterNumber)
                .ToList();

            books.Add(new BookScore(
                section.Book,
                items.Count(a => a.IsCorrect),
                items.Count(a => a.IsWrong),
                items.Count(a => a.IsBlank),
                items.Count,
                chapters));
        }

        return new ExamScore(
            answered.Count,
            answered.Count(a => a.IsCorrect),
            answered.Count(a => a.IsWrong),
            answered.Count(a => a.IsBlank),
            books,
            duration);
    }

    public static IReadOnlyList<AnsweredQuestion> Combine(ExamPaper paper, IReadOnlyList<string?> answers)
        => paper.Questions
            .Select((q, i) => new AnsweredQuestion(q, i < answers.Count ? answers[i] : null))
            .ToList();

    /// <summary>"1 sa 13 dk" biçiminde süre. Bir saatin altında "13 dk 20 sn".</summary>
    public static string FormatDuration(TimeSpan duration)
    {
        if (duration < TimeSpan.Zero)
        {
            duration = TimeSpan.Zero;
        }

        var hours = (int)duration.TotalHours;
        if (hours > 0)
        {
            return $"{hours} sa {duration.Minutes} dk";
        }

        if (duration.Minutes > 0)
        {
            return $"{duration.Minutes} dk {duration.Seconds} sn";
        }

        return $"{duration.Seconds} sn";
    }
}
