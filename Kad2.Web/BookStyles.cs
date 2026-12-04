using Kad2.Core.Models;

namespace Kad2.Web;

/// <summary>Kitap renklerini CSS sınıfına çevirir (ASCII, Türkçe harf yok).</summary>
public static class BookStyles
{
    public static string CssClass(BookInfo? book) => "book-" + Ascii(book?.ColorKey);

    public static string CssClass(string? colorKey) => "book-" + Ascii(colorKey);

    private static string Ascii(string? colorKey) => colorKey switch
    {
        "mavi" => "mavi",
        "mor" => "mor",
        "turuncu" => "turuncu",
        "pembe" => "pembe",
        "camgöbeği" => "camgobegi",
        _ => "gri",
    };

    public static string ClassFor(string? bookId)
        => CssClass(BookCatalog.FindById(bookId)?.ColorKey);
}
