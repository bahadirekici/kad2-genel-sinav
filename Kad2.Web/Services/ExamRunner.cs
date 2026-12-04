using Kad2.Core;
using Kad2.Core.Exam;
using Kad2.Core.Models;
using Kad2.Core.Stats;

namespace Kad2.Web.Services;

/// <summary>
/// Devam eden sınavı ve son sonucu tutar. Sınav durumu her cevap değişiminde
/// localStorage'a yazılır; sayfa kapanırsa girişte "Devam et" sunulur.
/// </summary>
public sealed class ExamRunner(
    QuestionRepository repository,
    StatsStore stats,
    LocalStore store)
{
    private readonly Random _random = new();
    private List<string?> _answers = new();
    private List<bool> _locked = new();

    public ExamPaper? Paper { get; private set; }

    public DateTimeOffset StartedAt { get; private set; }

    public int CurrentIndex { get; private set; }

    public ExamScore? LastScore { get; private set; }

    public IReadOnlyList<AnsweredQuestion> LastAnswered { get; private set; } = Array.Empty<AnsweredQuestion>();

    public ExamRecord? LastRecord { get; private set; }

    public bool HasExam => Paper is not null;

    public bool HasResult => LastScore is not null && LastRecord is not null;

    public IReadOnlyList<string?> Answers => _answers;

    public TimeSpan Elapsed => DateTimeOffset.Now - StartedAt;

    public string? SelectedAt(int index)
        => index >= 0 && index < _answers.Count ? _answers[index] : null;

    public bool IsLockedAt(int index)
        => index >= 0 && index < _locked.Count && _locked[index];

    public int AnsweredCount => _answers.Count(a => a is not null);

    public int BlankCount => _answers.Count(a => a is null);

    public async Task<ExamPaper> StartAsync(ExamMode mode)
    {
        var library = await repository.GetLibraryAsync();
        await stats.EnsureLoadedAsync();

        Paper = ExamBuilder.Build(library, stats.Questions, _random, mode);
        _answers = Enumerable.Repeat<string?>(null, Paper.Count).ToList();
        _locked = Enumerable.Repeat(false, Paper.Count).ToList();
        StartedAt = DateTimeOffset.Now;
        CurrentIndex = 0;
        LastScore = null;
        LastRecord = null;
        LastAnswered = Array.Empty<AnsweredQuestion>();

        await SaveProgressAsync();
        return Paper;
    }

    /// <summary>Yarım kalmış sınavı localStorage'dan okur.</summary>
    public async Task<ExamSessionState?> PeekSavedAsync()
    {
        var dto = await store.GetAsync<ExamSessionDto>(ExamSettings.ExamInProgressKey);
        return dto?.Items.Count > 0 ? dto.ToModel() : null;
    }

    public async Task<bool> ResumeAsync()
    {
        var state = await PeekSavedAsync();
        if (state is null)
        {
            return false;
        }

        var library = await repository.GetLibraryAsync();
        await stats.EnsureLoadedAsync();

        var restored = ExamSessionCodec.Restore(state, library);
        if (restored is null)
        {
            await DiscardSavedAsync();
            return false;
        }

        Paper = restored.Paper;
        _answers = restored.Answers.ToList();
        _locked = restored.Locked.ToList();
        StartedAt = restored.StartedAt;
        CurrentIndex = restored.CurrentIndex;
        LastScore = null;
        LastRecord = null;

        return true;
    }

    public async Task SelectAsync(int index, string originalKey)
    {
        if (Paper is null || index < 0 || index >= Paper.Count || _locked[index])
        {
            return;
        }

        _answers[index] = originalKey;

        // Cevaplı modda şık işaretlenince kilitlenir ve cevap hemen gösterilir.
        if (Paper.Mode == ExamMode.Answered)
        {
            _locked[index] = true;
        }

        await SaveProgressAsync();
    }

    public async Task ClearAsync(int index)
    {
        if (Paper is null || index < 0 || index >= Paper.Count || _locked[index])
        {
            return;
        }

        _answers[index] = null;
        await SaveProgressAsync();
    }

    public async Task GoToAsync(int index)
    {
        if (Paper is null)
        {
            return;
        }

        CurrentIndex = Math.Clamp(index, 0, Paper.Count - 1);
        await SaveProgressAsync();
    }

    public async Task<ExamRecord?> FinishAsync()
    {
        if (Paper is null)
        {
            return null;
        }

        var duration = DateTimeOffset.Now - StartedAt;
        var answered = Scoring.Combine(Paper, _answers);
        var score = Scoring.Score(answered, Paper, duration);
        var record = ExamRecord.FromScore(
            Guid.NewGuid().ToString("N"),
            DateTimeOffset.Now,
            Paper.Mode,
            score,
            answered);

        await stats.RecordExamAsync(record, answered);
        await DiscardSavedAsync();

        LastScore = score;
        LastAnswered = answered;
        LastRecord = record;
        Paper = null;

        return record;
    }

    /// <summary>Sonuç ekranından yeni sınav: aynı modda açılır.</summary>
    public ExamMode LastMode => LastRecord?.Mode ?? ExamMode.Normal;

    public async Task DiscardSavedAsync()
    {
        await store.RemoveAsync(ExamSettings.ExamInProgressKey);
    }

    public async Task AbandonAsync()
    {
        Paper = null;
        _answers = new List<string?>();
        _locked = new List<bool>();
        await DiscardSavedAsync();
    }

    private async Task SaveProgressAsync()
    {
        if (Paper is null)
        {
            return;
        }

        var state = ExamSessionCodec.Capture(Paper, _answers, _locked, StartedAt, CurrentIndex);
        await store.SetAsync(ExamSettings.ExamInProgressKey, ExamSessionDto.From(state));
    }
}
