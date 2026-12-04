using Kad2.Core.Text;

namespace Kad2.Core.Models;

/// <summary>Katalogdaki bir kitap: ekranlarda hep aynı sırada ve aynı renkte görünür.</summary>
public sealed record BookInfo(
    string Id,
    string Title,
    string ShortName,
    string ColorKey,
    int Order)
{
    /// <summary>Katalogda olmayan, yalnızca veride görülen kitap.</summary>
    public bool IsUnknown => Order >= BookCatalog.UnknownOrderBase;
}

/// <summary>
/// Kitapların sabit sırası, kısa adları ve renk anahtarları. Veride farklı bir id gelirse
/// kitap başlıktan eşleştirilir; katalogda hiç yoksa sona eklenir.
/// </summary>
public static class BookCatalog
{
    internal const int UnknownOrderBase = 1000;

    public static readonly IReadOnlyList<BookInfo> Books = new[]
    {
        new BookInfo("HAB2", "Hareket ve Antrenman Bilimleri II", "Antrenman", "mavi", 0),
        new BookInfo("SPA2", "Sporda Psikososyal Alanlar II", "Psikososyal", "mor", 1),
        new BookInfo("SSB2", "Spor ve Sağlık Bilimleri II", "Sağlık", "turuncu", 2),
        new BookInfo("SPY2", "Spor Yönetimi II", "Yönetim", "pembe", 3),
        new BookInfo("SOO2", "Sporda Öğrenme ve Öğretme II", "Öğretme", "camgöbeği", 4),
    };

    public static BookInfo? FindById(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        return Books.FirstOrDefault(b => TurkishText.EqualsIgnoreCase(b.Id, id));
    }

    public static BookInfo? FindByTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        return Books.FirstOrDefault(b => TurkishText.EqualsIgnoreCase(b.Title, title));
    }

    /// <summary>
    /// Veri dosyasındaki id/başlık çiftini katalogla eşleştirir. Eşleşme yoksa kataloğun
    /// sonuna eklenecek bir kitap üretir (<paramref name="unknownIndex"/> sırayı korur).
    /// </summary>
    public static BookInfo Resolve(string? dataId, string? dataTitle, int unknownIndex = 0)
    {
        var byId = FindById(dataId);
        if (byId is not null)
        {
            return byId;
        }

        var byTitle = FindByTitle(dataTitle);
        if (byTitle is not null)
        {
            return byTitle;
        }

        var id = string.IsNullOrWhiteSpace(dataId) ? "?" : dataId.Trim();
        var title = string.IsNullOrWhiteSpace(dataTitle) ? id : dataTitle.Trim();
        return new BookInfo(id, title, title, "gri", UnknownOrderBase + unknownIndex);
    }
}
