namespace Kad2.Core.Models;

public enum QuestionType
{
    SingleChoice,
    Negative,
    RomanNumeral,
    Calculation,
}

public enum QuestionOrigin
{
    /// <summary>Üretilmiş soru. Bu uygulama bunları kullanmaz.</summary>
    Generated,

    /// <summary>Kitabın kendi bölüm sonu sorusu.</summary>
    BookReview,
}

/// <summary>Bir şık: <paramref name="Key"/> JSON'daki orijinal harf (A, B, C, ...).</summary>
public sealed record QuestionOption(string Key, string Text);

/// <summary>Kaynak bilgisi; incelemede "s. 9" etiketi ve dokununca açılan alıntı.</summary>
public sealed record QuestionSource(
    int? Page,
    int? PdfPage,
    string? Section,
    string? Quote,
    string? FigureOrTable)
{
    public string? PageLabel => Page is null ? null : $"s. {Page}";
}

/// <summary>Bölüm sonu sorusu. Şıklar her zaman JSON'daki orijinal sırada tutulur.</summary>
public sealed record Question(
    string Id,
    string BookId,
    string ChapterId,
    int ChapterNumber,
    string ChapterTitle,
    QuestionType Type,
    string Text,
    IReadOnlyList<QuestionOption> Options,
    string CorrectKey,
    string? Explanation,
    string? Difficulty,
    QuestionSource? Source,
    IReadOnlyList<string> Flags)
{
    public QuestionOption? CorrectOption
        => Options.FirstOrDefault(o => string.Equals(o.Key, CorrectKey, StringComparison.Ordinal));

    public QuestionOption? OptionByKey(string? key)
        => key is null ? null : Options.FirstOrDefault(o => string.Equals(o.Key, key, StringComparison.Ordinal));
}

/// <summary>Bir kitabın bir bölümü ve o bölümün bölüm sonu soruları.</summary>
public sealed record ChapterData(
    string BookId,
    string? BookTitle,
    string ChapterId,
    int Number,
    string Title,
    string SchemaVersion,
    IReadOnlyList<Question> Questions);

/// <summary>Bir kitap: bölümleri <c>chapter.number</c>'a göre sıralı.</summary>
public sealed record BookLibrary(BookInfo Book, IReadOnlyList<ChapterData> Chapters)
{
    public IEnumerable<Question> Questions => Chapters.SelectMany(c => c.Questions);

    public int QuestionCount => Chapters.Sum(c => c.Questions.Count);
}

/// <summary>Atlanan dosya ve nedeni (ör. sözlük, eski şema, bozuk JSON).</summary>
public sealed record SkippedFile(string FileName, string Reason);

/// <summary>Bütün veri klasörünün okunmuş hâli.</summary>
public sealed record QuestionLibrary(
    IReadOnlyList<BookLibrary> Books,
    IReadOnlyList<SkippedFile> Skipped)
{
    public static readonly QuestionLibrary Empty =
        new(Array.Empty<BookLibrary>(), Array.Empty<SkippedFile>());

    public IEnumerable<Question> AllQuestions => Books.SelectMany(b => b.Questions);

    public int TotalQuestionCount => Books.Sum(b => b.QuestionCount);

    private Dictionary<string, Question>? _index;

    public Question? FindQuestion(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }

        _index ??= AllQuestions
            .GroupBy(q => q.Id, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

        return _index.TryGetValue(id, out var question) ? question : null;
    }

    public BookLibrary? FindBook(string? bookId)
        => Books.FirstOrDefault(b => string.Equals(b.Book.Id, bookId, StringComparison.Ordinal));
}
