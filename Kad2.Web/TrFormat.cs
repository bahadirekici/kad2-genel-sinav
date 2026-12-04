namespace Kad2.Web;

/// <summary>
/// Türkçe tarih biçimleri. Uygulama InvariantGlobalization ile derlenir (telefonda
/// gereksiz ~5 MB ICU indirmesi olmasın), bu yüzden ay adları burada duruyor.
/// </summary>
public static class TrFormat
{
    private static readonly string[] Months =
    {
        "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
        "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık",
    };

    /// <summary>"4 Aralık 2026"</summary>
    public static string Date(DateTimeOffset value)
    {
        var local = value.ToLocalTime();
        return $"{local.Day} {Months[local.Month - 1]} {local.Year}";
    }

    /// <summary>"4 Aralık 2026 21:50"</summary>
    public static string DateTime(DateTimeOffset value)
    {
        var local = value.ToLocalTime();
        return $"{Date(value)} {local:HH\\:mm}";
    }

    /// <summary>"4 Aralık 21:50"</summary>
    public static string ShortDateTime(DateTimeOffset value)
    {
        var local = value.ToLocalTime();
        return $"{local.Day} {Months[local.Month - 1]} {local:HH\\:mm}";
    }
}
