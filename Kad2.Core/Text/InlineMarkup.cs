namespace Kad2.Core.Text;

/// <summary>Açıklama metninin bir parçası. <see cref="Bold"/> ise kalın ve indigo gösterilir.</summary>
public sealed record MarkupSegment(string Text, bool Bold);

/// <summary>
/// Açıklamalardaki <c>**vurgu**</c> işaretlerini ayrıştırır. İç içe vurgu yoktur;
/// bir kelimenin parçasını kapsayabilir (<c>**...**dir</c>). Eşi olmayan tek <c>**</c>
/// düz metin olarak bırakılır.
/// </summary>
public static class InlineMarkup
{
    private const string Marker = "**";

    public static IReadOnlyList<MarkupSegment> Parse(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Array.Empty<MarkupSegment>();
        }

        var segments = new List<MarkupSegment>();
        var cursor = 0;

        while (cursor < text.Length)
        {
            var open = text.IndexOf(Marker, cursor, StringComparison.Ordinal);
            if (open < 0)
            {
                Add(segments, text[cursor..], bold: false);
                break;
            }

            var close = text.IndexOf(Marker, open + Marker.Length, StringComparison.Ordinal);
            if (close < 0)
            {
                // Eşi yok: kalan her şey düz metin.
                Add(segments, text[cursor..], bold: false);
                break;
            }

            Add(segments, text[cursor..open], bold: false);

            var inner = text[(open + Marker.Length)..close];
            if (inner.Length == 0)
            {
                // "****" gibi boş vurgu: işaretleri düz metin say.
                Add(segments, Marker + Marker, bold: false);
            }
            else
            {
                Add(segments, inner, bold: true);
            }

            cursor = close + Marker.Length;
        }

        return segments;
    }

    private static void Add(List<MarkupSegment> segments, string text, bool bold)
    {
        if (text.Length == 0)
        {
            return;
        }

        if (segments.Count > 0 && segments[^1].Bold == bold)
        {
            segments[^1] = segments[^1] with { Text = segments[^1].Text + text };
            return;
        }

        segments.Add(new MarkupSegment(text, bold));
    }
}
