using Kad2.Core.Models;
using Kad2.Core.Stats;

namespace Kad2.Core.Exam;

public enum ExamMode
{
    /// <summary>Gerçek sınav gibi: doğru/yanlış sınav sonunda görülür.</summary>
    Normal,

    /// <summary>Cevaplı: şık işaretlenince kilitlenir ve cevap hemen gösterilir.</summary>
    Answered,
}

/// <summary>Bir kitabın sınavdaki payı.</summary>
public sealed record ExamBookSection(BookInfo Book, int FirstIndex, int Count);

/// <summary>Hazırlanmış sınav: sorular katalog sırasıyla kitap kitap dizilir.</summary>
public sealed record ExamPaper(
    ExamMode Mode,
    IReadOnlyList<PresentedQuestion> Questions,
    IReadOnlyList<ExamBookSection> Sections)
{
    public int Count => Questions.Count;

    public BookInfo BookOf(int index)
        => Sections.First(s => index >= s.FirstIndex && index < s.FirstIndex + s.Count).Book;
}

/// <summary>
/// Sınavı kurar: verisi olan her kitaptan <see cref="QuestionsPerBook"/> soru seçilir.
/// Eksik kitapların payı başka kitaptan tamamlanmaz; 20'den az sorusu olan kitaptan
/// olanların hepsi gelir.
/// </summary>
public static class ExamBuilder
{
    public const int QuestionsPerBook = 20;

    public static ExamPaper Build(
        QuestionLibrary library,
        IReadOnlyDictionary<string, QuestionStat> stats,
        Random random,
        ExamMode mode = ExamMode.Normal,
        int questionsPerBook = QuestionsPerBook)
    {
        var questions = new List<PresentedQuestion>();
        var sections = new List<ExamBookSection>();

        foreach (var book in library.Books)
        {
            var pool = book.Questions.ToList();
            if (pool.Count == 0)
            {
                // Verisi olmayan kitap sınava girmez, hata da üretmez.
                continue;
            }

            var selected = QuestionSelector.Select(pool, stats, questionsPerBook, random);
            if (selected.Count == 0)
            {
                continue;
            }

            // Kitabın soruları kendi içinde karışır, kitaplar katalog sırasıyla art arda gelir.
            var ordered = selected.ToList();
            for (var i = ordered.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (ordered[i], ordered[j]) = (ordered[j], ordered[i]);
            }

            sections.Add(new ExamBookSection(book.Book, questions.Count, ordered.Count));
            questions.AddRange(ordered.Select(q => OptionShuffler.Present(q, random)));
        }

        return new ExamPaper(mode, questions, sections);
    }
}
