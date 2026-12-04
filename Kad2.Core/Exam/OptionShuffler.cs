using System.Text.RegularExpressions;
using Kad2.Core.Models;

namespace Kad2.Core.Exam;

/// <summary>
/// Sınavda gösterilen şık: <see cref="DisplayKey"/> yeniden verilmiş harf (A, B, C, ...),
/// <see cref="OriginalKey"/> ise JSON dosyasındaki harf. Doğruluk her zaman orijinal harf
/// üzerinden takip edilir.
/// </summary>
public sealed record PresentedOption(string DisplayKey, string OriginalKey, string Text);

/// <summary>Sınavda sorulan bir soru: kaynağı ve gösterilecek şık sırası.</summary>
public sealed record PresentedQuestion(Question Question, IReadOnlyList<PresentedOption> Options)
{
    public string Id => Question.Id;

    public string BookId => Question.BookId;

    public bool IsShuffled => Options
        .Any(o => !string.Equals(o.DisplayKey, o.OriginalKey, StringComparison.Ordinal));

    public PresentedOption? ByOriginalKey(string? originalKey)
        => originalKey is null
            ? null
            : Options.FirstOrDefault(o => string.Equals(o.OriginalKey, originalKey, StringComparison.Ordinal));

    public bool IsCorrect(string? originalKey)
        => originalKey is not null &&
           string.Equals(originalKey, Question.CorrectKey, StringComparison.Ordinal);
}

/// <summary>
/// Şıkları karıştırır; harfler ezberlenmesin diye. İki durumda karıştırılmaz:
/// Roma rakamlı sorular ("I ve III" gibi şıklar sabit kalmalı) ve bütün şıkları
/// sayı/yüzde/karşılaştırma ile başlayan sorular.
/// </summary>
public static class OptionShuffler
{
    private const string DisplayKeys = "ABCDEFGHIJ";

    private static readonly Regex NumericStart = new(
        "^[0-9%<>—]",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static bool ShouldShuffle(Question question)
    {
        if (question.Type == QuestionType.RomanNumeral)
        {
            return false;
        }

        if (question.Options.Count < 2)
        {
            return false;
        }

        if (question.Options.All(o => NumericStart.IsMatch(o.Text.Trim())))
        {
            return false;
        }

        return true;
    }

    public static PresentedQuestion Present(Question question, Random random)
    {
        var options = question.Options.ToList();
        if (ShouldShuffle(question))
        {
            Shuffle(options, random);
        }

        var presented = options
            .Select((option, index) => new PresentedOption(DisplayKey(index), option.Key, option.Text))
            .ToList();

        return new PresentedQuestion(question, presented);
    }

    /// <summary>Karıştırmadan, orijinal harflerle gösterim (inceleme ve tekrar ekranları).</summary>
    public static PresentedQuestion PresentOriginal(Question question)
        => new(
            question,
            question.Options.Select(o => new PresentedOption(o.Key, o.Key, o.Text)).ToList());

    private static string DisplayKey(int index)
        => index < DisplayKeys.Length ? DisplayKeys[index].ToString() : (index + 1).ToString();

    private static void Shuffle<T>(IList<T> items, Random random)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
