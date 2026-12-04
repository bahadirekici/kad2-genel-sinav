using System.Text.Json;
using System.Text.Json.Serialization;
using Kad2.Core.Exam;
using Kad2.Core.Stats;

namespace Kad2.Web.Services;

/// <summary>localStorage'a yazılan biçim. Şema değişirse anahtar sürümü artırılır.</summary>
public sealed record QuestionStatDto
{
    public string QuestionId { get; init; } = string.Empty;

    public int Correct { get; init; }

    public int Wrong { get; init; }

    public bool LastCorrect { get; init; }

    public DateTimeOffset LastAnsweredAt { get; init; }

    public static QuestionStatDto From(QuestionStat stat) => new()
    {
        QuestionId = stat.QuestionId,
        Correct = stat.CorrectCount,
        Wrong = stat.WrongCount,
        LastCorrect = stat.LastCorrect,
        LastAnsweredAt = stat.LastAnsweredAt,
    };

    public QuestionStat ToModel()
        => new(QuestionId, Correct, Wrong, LastCorrect, LastAnsweredAt);
}

public sealed record RecordedBookScoreDto
{
    public string BookId { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public int Correct { get; init; }

    public int Total { get; init; }
}

public sealed record RecordedMistakeDto
{
    public string QuestionId { get; init; } = string.Empty;

    public string? Selected { get; init; }
}

public sealed record ExamRecordDto
{
    public string Id { get; init; } = string.Empty;

    public DateTimeOffset Date { get; init; }

    public ExamMode Mode { get; init; }

    public int Total { get; init; }

    public int Correct { get; init; }

    public int Wrong { get; init; }

    public int Blank { get; init; }

    public List<RecordedBookScoreDto> Books { get; init; } = new();

    public int DurationSeconds { get; init; }

    public bool Passed { get; init; }

    public List<RecordedMistakeDto> Mistakes { get; init; } = new();

    public static ExamRecordDto From(ExamRecord record) => new()
    {
        Id = record.Id,
        Date = record.Date,
        Mode = record.Mode,
        Total = record.Total,
        Correct = record.Correct,
        Wrong = record.Wrong,
        Blank = record.Blank,
        Books = record.Books
            .Select(b => new RecordedBookScoreDto
            {
                BookId = b.BookId,
                Title = b.Title,
                Correct = b.Correct,
                Total = b.Total,
            })
            .ToList(),
        DurationSeconds = record.DurationSeconds,
        Passed = record.Passed,
        Mistakes = record.Mistakes
            .Select(m => new RecordedMistakeDto { QuestionId = m.QuestionId, Selected = m.SelectedOriginalKey })
            .ToList(),
    };

    public ExamRecord ToModel() => new(
        Id,
        Date,
        Mode,
        Total,
        Correct,
        Wrong,
        Blank,
        Books.Select(b => new RecordedBookScore(b.BookId, b.Title, b.Correct, b.Total)).ToList(),
        DurationSeconds,
        Passed,
        Mistakes.Select(m => new RecordedMistake(m.QuestionId, m.Selected)).ToList());
}

public sealed record ExamSessionItemDto
{
    public string QuestionId { get; init; } = string.Empty;

    public List<string> OptionOrder { get; init; } = new();

    public string? Selected { get; init; }

    public bool Locked { get; init; }
}

public sealed record ExamSessionDto
{
    public ExamMode Mode { get; init; }

    public DateTimeOffset StartedAt { get; init; }

    public int CurrentIndex { get; init; }

    public List<ExamSessionItemDto> Items { get; init; } = new();

    public static ExamSessionDto From(ExamSessionState state) => new()
    {
        Mode = state.Mode,
        StartedAt = state.StartedAt,
        CurrentIndex = state.CurrentIndex,
        Items = state.Items
            .Select(i => new ExamSessionItemDto
            {
                QuestionId = i.QuestionId,
                OptionOrder = i.OptionOrder.ToList(),
                Selected = i.SelectedOriginalKey,
                Locked = i.Locked,
            })
            .ToList(),
    };

    public ExamSessionState ToModel() => new(
        Mode,
        StartedAt,
        Items.Select(i => new ExamSessionItem(i.QuestionId, i.OptionOrder, i.Selected, i.Locked)).ToList(),
        CurrentIndex);
}

/// <summary>Dışa/içe aktarma dosyası.</summary>
public sealed record BackupDto
{
    public int Version { get; init; } = 1;

    public DateTimeOffset ExportedAt { get; init; } = DateTimeOffset.Now;

    public List<QuestionStatDto> Questions { get; init; } = new();

    public List<ExamRecordDto> Exams { get; init; } = new();
}

public static class StorageJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
        WriteIndented = false,
    };

    public static readonly JsonSerializerOptions Readable = new(Options) { WriteIndented = true };
}
