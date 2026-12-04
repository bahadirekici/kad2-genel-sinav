using Kad2.Core.Models;

namespace Kad2.Core.Exam;

/// <summary>
/// Devam eden sınavın tek bir sorusu. <see cref="OptionOrder"/> şıkların gösterim sırasını
/// orijinal harflerle tutar; sayfa kapanıp açılınca şıklar aynı sırada geri gelir.
/// </summary>
public sealed record ExamSessionItem(
    string QuestionId,
    IReadOnlyList<string> OptionOrder,
    string? SelectedOriginalKey,
    bool Locked);

/// <summary>Yarım kalmış sınav (exam_in_progress_v1).</summary>
public sealed record ExamSessionState(
    ExamMode Mode,
    DateTimeOffset StartedAt,
    IReadOnlyList<ExamSessionItem> Items,
    int CurrentIndex)
{
    public int AnsweredCount => Items.Count(i => i.SelectedOriginalKey is not null);
}

/// <summary>Sınav ile kaydedilebilir durum arasındaki saf dönüşümler.</summary>
public static class ExamSessionCodec
{
    public static ExamSessionState Capture(
        ExamPaper paper,
        IReadOnlyList<string?> answers,
        IReadOnlyList<bool> locked,
        DateTimeOffset startedAt,
        int currentIndex)
    {
        var items = paper.Questions
            .Select((q, i) => new ExamSessionItem(
                q.Id,
                q.Options.Select(o => o.OriginalKey).ToList(),
                i < answers.Count ? answers[i] : null,
                i < locked.Count && locked[i]))
            .ToList();

        return new ExamSessionState(paper.Mode, startedAt, items, currentIndex);
    }

    /// <summary>
    /// Kaydı güncel veriyle birleştirir. Veriden çıkmış sorular atlanır; hiç soru kalmazsa
    /// null döner ve kayıt atılmalıdır.
    /// </summary>
    public static RestoredSession? Restore(ExamSessionState state, QuestionLibrary library)
    {
        var questions = new List<PresentedQuestion>();
        var answers = new List<string?>();
        var locked = new List<bool>();

        foreach (var item in state.Items)
        {
            var question = library.FindQuestion(item.QuestionId);
            if (question is null)
            {
                continue;
            }

            var options = new List<PresentedOption>();
            var keys = item.OptionOrder.Count > 0
                ? item.OptionOrder
                : question.Options.Select(o => o.Key).ToList();

            foreach (var key in keys)
            {
                var option = question.OptionByKey(key);
                if (option is not null)
                {
                    options.Add(new PresentedOption(DisplayKeyAt(options.Count), option.Key, option.Text));
                }
            }

            // Kayıttan sonra şık sayısı değiştiyse eksikleri sona ekle.
            foreach (var option in question.Options)
            {
                if (options.All(o => !string.Equals(o.OriginalKey, option.Key, StringComparison.Ordinal)))
                {
                    options.Add(new PresentedOption(DisplayKeyAt(options.Count), option.Key, option.Text));
                }
            }

            questions.Add(new PresentedQuestion(question, options));
            answers.Add(question.OptionByKey(item.SelectedOriginalKey) is null ? null : item.SelectedOriginalKey);
            locked.Add(item.Locked);
        }

        if (questions.Count == 0)
        {
            return null;
        }

        var sections = BuildSections(questions);
        var paper = new ExamPaper(state.Mode, questions, sections);
        var currentIndex = Math.Clamp(state.CurrentIndex, 0, questions.Count - 1);

        return new RestoredSession(paper, answers, locked, state.StartedAt, currentIndex);
    }

    private static IReadOnlyList<ExamBookSection> BuildSections(IReadOnlyList<PresentedQuestion> questions)
    {
        var sections = new List<ExamBookSection>();
        var index = 0;

        while (index < questions.Count)
        {
            var bookId = questions[index].BookId;
            var count = 0;
            while (index + count < questions.Count &&
                   string.Equals(questions[index + count].BookId, bookId, StringComparison.Ordinal))
            {
                count++;
            }

            var book = BookCatalog.FindById(bookId)
                       ?? BookCatalog.Resolve(bookId, bookId, sections.Count);
            sections.Add(new ExamBookSection(book, index, count));
            index += count;
        }

        return sections;
    }

    private static string DisplayKeyAt(int index)
        => index < 10 ? "ABCDEFGHIJ"[index].ToString() : (index + 1).ToString();
}

/// <summary>Geri yüklenmiş sınav durumu.</summary>
public sealed record RestoredSession(
    ExamPaper Paper,
    IReadOnlyList<string?> Answers,
    IReadOnlyList<bool> Locked,
    DateTimeOffset StartedAt,
    int CurrentIndex);
