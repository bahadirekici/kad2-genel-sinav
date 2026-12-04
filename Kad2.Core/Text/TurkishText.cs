namespace Kad2.Core.Text;

/// <summary>
/// Türkçe büyük/küçük harf dönüşümü. Düz <c>ToLowerInvariant</c> "İ" ve "I" harflerinde
/// i/ı hatası yapar; bu yüzden önce bu iki harf elle eşlenir.
/// </summary>
public static class TurkishText
{
    public static string ToLowerTr(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var buffer = new char[value.Length];
        for (var i = 0; i < value.Length; i++)
        {
            buffer[i] = value[i] switch
            {
                'İ' => 'i',
                'I' => 'ı',
                var c => char.ToLowerInvariant(c),
            };
        }

        return new string(buffer);
    }

    public static bool EqualsIgnoreCase(string? left, string? right)
        => string.Equals(ToLowerTr(left?.Trim()), ToLowerTr(right?.Trim()), StringComparison.Ordinal);
}
