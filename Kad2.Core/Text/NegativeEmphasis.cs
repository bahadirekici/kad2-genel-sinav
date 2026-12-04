using System.Text.RegularExpressions;

namespace Kad2.Core.Text;

/// <summary>Soru metninin bir parçası. <see cref="Emphasised"/> ise kalın, kırmızı ve altı çizili.</summary>
public sealed record QuestionSegment(string Text, bool Emphasised);

/// <summary>
/// <c>negative</c> sorulardaki olumsuz yüklemi bulur ("yer almaz", "değildir", ...).
/// Büyük/küçük harf duyarsız.
/// </summary>
public static class NegativeEmphasis
{
    public const string Pattern = "(yer almaz|sayılmamıştır|sayılmaz|değildir|yanlıştır|yoktur)";

    private static readonly Regex Matcher = new(
        Pattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static IReadOnlyList<QuestionSegment> Split(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Array.Empty<QuestionSegment>();
        }

        var segments = new List<QuestionSegment>();
        var cursor = 0;

        // Eşleşme Türkçe küçük harfe çevrilmiş kopya üzerinde aranır: "SAYILMAZ" ve
        // "DEĞİLDİR" gibi büyük harfli yazımlar da yakalanır. ToLowerTr harf sayısını
        // değiştirmediği için konumlar özgün metinle birebir örtüşür.
        var haystack = TurkishText.ToLowerTr(text);

        foreach (var match in Matcher.Matches(haystack).Cast<Match>())
        {
            if (match.Index > cursor)
            {
                segments.Add(new QuestionSegment(text[cursor..match.Index], Emphasised: false));
            }

            // Gösterilen metin her zaman özgün yazım.
            segments.Add(new QuestionSegment(text.Substring(match.Index, match.Length), Emphasised: true));
            cursor = match.Index + match.Length;
        }

        if (cursor < text.Length)
        {
            segments.Add(new QuestionSegment(text[cursor..], Emphasised: false));
        }

        return segments;
    }
}
