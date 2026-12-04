using System.Text.Json;
using Kad2.Core.Models;
using Kad2.Core.Text;

namespace Kad2.Core.Data;

public sealed record ParseResult(ChapterData? Chapter, string? SkipReason)
{
    public static ParseResult Skip(string reason) => new(null, reason);

    public static ParseResult Ok(ChapterData chapter) => new(chapter, null);
}

/// <summary>
/// Tek bir bölüm dosyasını okur. Şema 2.1 / 2.2 / 2.3 birlikte desteklenir; tanımadığı
/// alanlar yok sayılır, yeni alanlar opsiyonel okunur. Yalnızca
/// <c>origin == "book_review"</c> sorular alınır.
/// </summary>
public static class ChapterFileParser
{
    public const string SkipDictionary = "Sözlük dosyası (soru yok).";
    public const string SkipNoBookOrChapter = "book.id ya da chapter alanı yok (eski dosya).";
    public const string SkipNoQuestions = "Bölüm sonu sorusu yok.";

    public static ParseResult Parse(string json)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            return ParseResult.Skip($"Bozuk JSON: {ex.Message}");
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return ParseResult.Skip("Kök bir nesne değil.");
            }

            // Sözlükler: kökte terms ya da kas_agonist_antagonist var.
            if (root.TryGetProperty("terms", out _) ||
                root.TryGetProperty("kas_agonist_antagonist", out _))
            {
                return ParseResult.Skip(SkipDictionary);
            }

            if (!root.TryGetProperty("book", out var book) || book.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("chapter", out var chapter) || chapter.ValueKind != JsonValueKind.Object)
            {
                return ParseResult.Skip(SkipNoBookOrChapter);
            }

            var bookId = ReadString(book, "id");
            if (string.IsNullOrWhiteSpace(bookId))
            {
                return ParseResult.Skip(SkipNoBookOrChapter);
            }

            var bookTitle = ReadString(book, "title");
            var chapterNumber = ReadInt(chapter, "number") ?? 0;
            var chapterId = ReadString(chapter, "id") ?? $"{bookId}-B{chapterNumber}";
            var chapterTitle = ReadString(chapter, "title") ?? $"{chapterNumber}. Bölüm";
            var schemaVersion = ReadString(root, "schema_version") ?? "?";

            var questions = new List<Question>();
            if (root.TryGetProperty("questions", out var questionsElement) &&
                questionsElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in questionsElement.EnumerateArray())
                {
                    var question = ParseQuestion(item, bookId, chapterId, chapterNumber, chapterTitle);
                    if (question is not null)
                    {
                        questions.Add(question);
                    }
                }
            }

            if (questions.Count == 0)
            {
                return ParseResult.Skip(SkipNoQuestions);
            }

            return ParseResult.Ok(new ChapterData(
                bookId.Trim(),
                bookTitle,
                chapterId,
                chapterNumber,
                chapterTitle,
                schemaVersion,
                questions));
        }
    }

    private static Question? ParseQuestion(
        JsonElement element,
        string bookId,
        string chapterId,
        int chapterNumber,
        string chapterTitle)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        // Yalnızca kitabın bölüm sonu soruları. origin yoksa "generated" sayılır, atılır.
        if (ParseOrigin(ReadString(element, "origin")) != QuestionOrigin.BookReview)
        {
            return null;
        }

        var id = ReadString(element, "id");
        var text = ReadString(element, "question");
        var correct = ReadString(element, "correct_answer")?.Trim();
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(correct))
        {
            return null;
        }

        var options = ParseOptions(element);
        if (options.Count == 0 || options.All(o => !string.Equals(o.Key, correct, StringComparison.Ordinal)))
        {
            // Doğru cevabı bulunmayan soru puanlanamaz.
            return null;
        }

        return new Question(
            id.Trim(),
            bookId.Trim(),
            chapterId,
            chapterNumber,
            chapterTitle,
            ParseType(ReadString(element, "type")),
            text.Trim(),
            options,
            correct,
            ReadString(element, "explanation"),
            ReadString(element, "difficulty"),
            ParseSource(element),
            ParseFlags(element));
    }

    private static IReadOnlyList<QuestionOption> ParseOptions(JsonElement element)
    {
        if (!element.TryGetProperty("options", out var options) || options.ValueKind != JsonValueKind.Object)
        {
            return Array.Empty<QuestionOption>();
        }

        var list = new List<QuestionOption>();
        foreach (var property in options.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.String)
            {
                list.Add(new QuestionOption(property.Name, property.Value.GetString() ?? string.Empty));
            }
        }

        return list;
    }

    private static QuestionSource? ParseSource(JsonElement element)
    {
        if (!element.TryGetProperty("source", out var source) || source.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return new QuestionSource(
            ReadInt(source, "page"),
            ReadInt(source, "pdf_page"),
            ReadString(source, "section"),
            ReadString(source, "quote"),
            ReadString(source, "figure_or_table"));
    }

    private static IReadOnlyList<string> ParseFlags(JsonElement element)
    {
        if (!element.TryGetProperty("flags", out var flags) || flags.ValueKind != JsonValueKind.Array)
        {
            return Array.Empty<string>();
        }

        var list = new List<string>();
        foreach (var flag in flags.EnumerateArray())
        {
            var text = flag.ValueKind switch
            {
                JsonValueKind.String => flag.GetString(),
                JsonValueKind.Object => ReadString(flag, "note") ?? ReadString(flag, "message") ?? flag.ToString(),
                _ => null,
            };

            if (!string.IsNullOrWhiteSpace(text))
            {
                list.Add(text.Trim());
            }
        }

        return list;
    }

    public static QuestionType ParseType(string? value) => TurkishText.ToLowerTr(value?.Trim()) switch
    {
        "negative" => QuestionType.Negative,
        "roman_numeral" => QuestionType.RomanNumeral,
        "calculation" => QuestionType.Calculation,
        _ => QuestionType.SingleChoice,
    };

    public static QuestionOrigin ParseOrigin(string? value) => TurkishText.ToLowerTr(value?.Trim()) switch
    {
        "book_review" => QuestionOrigin.BookReview,
        _ => QuestionOrigin.Generated,
    };

    private static string? ReadString(JsonElement element, string name)
        => element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static int? ReadInt(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetInt32(out var number) => number,
            JsonValueKind.String when int.TryParse(value.GetString(), out var parsed) => parsed,
            _ => null,
        };
    }
}
