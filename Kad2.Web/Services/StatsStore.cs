using System.Text.Json;
using Kad2.Core;
using Kad2.Core.Exam;
using Kad2.Core.Stats;

namespace Kad2.Web.Services;

/// <summary>Soru istatistikleri ve sınav geçmişi: okuma, yazma, sıfırlama, yedekleme.</summary>
public sealed class StatsStore(LocalStore store)
{
    private Dictionary<string, QuestionStat> _questions = new(StringComparer.Ordinal);
    private List<ExamRecord> _exams = new();
    private bool _loaded;

    public event Action? Changed;

    public IReadOnlyDictionary<string, QuestionStat> Questions => _questions;

    public IReadOnlyList<ExamRecord> Exams => _exams;

    public async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            return;
        }

        var questions = await store.GetAsync<List<QuestionStatDto>>(ExamSettings.QuestionStatsKey);
        _questions = (questions ?? new List<QuestionStatDto>())
            .Where(q => !string.IsNullOrEmpty(q.QuestionId))
            .GroupBy(q => q.QuestionId, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Last().ToModel(), StringComparer.Ordinal);

        var exams = await store.GetAsync<List<ExamRecordDto>>(ExamSettings.ExamRecordsKey);
        _exams = (exams ?? new List<ExamRecordDto>())
            .Select(e => e.ToModel())
            .OrderByDescending(e => e.Date)
            .ToList();

        _loaded = true;
    }

    public ExamRecord? LastExam => _exams.FirstOrDefault();

    public ExamRecord? FindExam(string? id)
        => id is null ? null : _exams.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.Ordinal));

    /// <summary>Sınavın cevaplanmış sorularını istatistiğe yazar; boşlar yazılmaz.</summary>
    public async Task RecordExamAsync(ExamRecord record, IReadOnlyList<AnsweredQuestion> answered)
    {
        var answers = answered
            .Where(a => !a.IsBlank)
            .Select(a => (a.Question.Id, a.IsCorrect));

        _questions = new Dictionary<string, QuestionStat>(
            QuestionStats.Record(_questions, answers, record.Date),
            StringComparer.Ordinal);

        _exams.Insert(0, record);

        await SaveAsync();
    }

    public async Task ResetAsync()
    {
        _questions = new Dictionary<string, QuestionStat>(StringComparer.Ordinal);
        _exams = new List<ExamRecord>();
        await store.RemoveAsync(ExamSettings.QuestionStatsKey);
        await store.RemoveAsync(ExamSettings.ExamRecordsKey);
        await store.RemoveAsync(ExamSettings.ExamInProgressKey);
        Changed?.Invoke();
    }

    public string ExportJson()
    {
        var backup = new BackupDto
        {
            Questions = _questions.Values.Select(QuestionStatDto.From).ToList(),
            Exams = _exams.Select(ExamRecordDto.From).ToList(),
        };

        return JsonSerializer.Serialize(backup, StorageJson.Readable);
    }

    /// <summary>Yedeği içe alır. Çakışan soru kaydında daha yeni olan kalır.</summary>
    public async Task<string> ImportJsonAsync(string json, bool merge = true)
    {
        BackupDto? backup;
        try
        {
            backup = JsonSerializer.Deserialize<BackupDto>(json, StorageJson.Options);
        }
        catch (JsonException ex)
        {
            return $"Dosya okunamadı: {ex.Message}";
        }

        if (backup is null)
        {
            return "Dosya boş.";
        }

        var questions = merge
            ? new Dictionary<string, QuestionStat>(_questions, StringComparer.Ordinal)
            : new Dictionary<string, QuestionStat>(StringComparer.Ordinal);

        foreach (var dto in backup.Questions)
        {
            if (string.IsNullOrEmpty(dto.QuestionId))
            {
                continue;
            }

            var incoming = dto.ToModel();
            if (!questions.TryGetValue(dto.QuestionId, out var existing) ||
                incoming.LastAnsweredAt >= existing.LastAnsweredAt)
            {
                questions[dto.QuestionId] = incoming;
            }
        }

        var exams = merge ? _exams.ToList() : new List<ExamRecord>();
        foreach (var dto in backup.Exams)
        {
            if (exams.Any(e => string.Equals(e.Id, dto.Id, StringComparison.Ordinal)))
            {
                continue;
            }

            exams.Add(dto.ToModel());
        }

        _questions = questions;
        _exams = exams.OrderByDescending(e => e.Date).ToList();
        await SaveAsync();

        return $"{backup.Questions.Count} soru kaydı, {backup.Exams.Count} sınav alındı.";
    }

    private async Task SaveAsync()
    {
        await store.SetAsync(
            ExamSettings.QuestionStatsKey,
            _questions.Values.Select(QuestionStatDto.From).ToList());

        await store.SetAsync(
            ExamSettings.ExamRecordsKey,
            _exams.Select(ExamRecordDto.From).ToList());

        Changed?.Invoke();
    }
}
