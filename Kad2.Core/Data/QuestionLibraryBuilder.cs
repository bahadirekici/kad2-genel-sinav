using Kad2.Core.Models;
using Kad2.Core.Text;

namespace Kad2.Core.Data;

/// <summary>Veri klasöründeki tek bir dosya: adı ve içeriği.</summary>
public sealed record DataFile(string FileName, string Json);

/// <summary>
/// Dosya içeriklerini kitap/bölüm ağacına çevirir. Kitaplar katalog sırasına,
/// bölümler <c>chapter.number</c> sırasına girer; soru dosyası olmayanlar sessizce atlanır.
/// </summary>
public static class QuestionLibraryBuilder
{
    public static QuestionLibrary Build(IEnumerable<DataFile> files)
    {
        var chapters = new List<ChapterData>();
        var skipped = new List<SkippedFile>();

        foreach (var file in files.OrderBy(f => f.FileName, StringComparer.OrdinalIgnoreCase))
        {
            var result = ChapterFileParser.Parse(file.Json);
            if (result.Chapter is null)
            {
                skipped.Add(new SkippedFile(file.FileName, result.SkipReason ?? "Bilinmeyen sebep."));
                continue;
            }

            chapters.Add(result.Chapter);
        }

        return Build(chapters, skipped);
    }

    public static QuestionLibrary Build(
        IReadOnlyList<ChapterData> chapters,
        IReadOnlyList<SkippedFile>? skipped = null)
    {
        var groups = new List<(BookInfo Book, List<ChapterData> Chapters)>();

        foreach (var chapter in chapters)
        {
            var book = BookCatalog.Resolve(chapter.BookId, chapter.BookTitle, groups.Count);
            var existing = groups.FirstOrDefault(g => string.Equals(g.Book.Id, book.Id, StringComparison.Ordinal));
            if (existing.Chapters is null)
            {
                existing = (book, new List<ChapterData>());
                groups.Add(existing);
            }

            existing.Chapters.Add(chapter);
        }

        var books = groups
            .Select(g => new BookLibrary(
                g.Book,
                g.Chapters
                    .OrderBy(c => c.Number)
                    .ThenBy(c => c.ChapterId, StringComparer.Ordinal)
                    .ToList()))
            .OrderBy(b => b.Book.Order)
            .ThenBy(b => TurkishText.ToLowerTr(b.Book.Title), StringComparer.Ordinal)
            .ToList();

        return new QuestionLibrary(books, skipped ?? Array.Empty<SkippedFile>());
    }
}
