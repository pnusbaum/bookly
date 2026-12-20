using System.Text.Json;

namespace Bookly.Api.Books.Import;

// Book = null i SourceFailed = true oznacza: nie wiemy, czy książka istnieje
public record BookLookupResult(BookMetadata? Book, bool SourceFailed);

public class BookLookupService(IEnumerable<IBookSource> sources, ILogger<BookLookupService> logger)
{
    public async Task<BookLookupResult> FindAsync(string isbn13, CancellationToken ct)
    {
        // Polskie wydania (978-83): najpierw BN. Zagraniczne: BN na końcu.
        var isPolish = isbn13.StartsWith("97883");
        var ordered = sources.OrderBy(s => (s.Name == NationalLibraryClient.SourceName) == isPolish ? 0 : 1);

        // Task.WhenAll zachowuje kolejność, więc wyniki są już ułożone według priorytetu
        var results = await Task.WhenAll(ordered.Select(s => TryFindAsync(s, isbn13, ct)));

        var book = results.Select(r => r.Book).OfType<BookMetadata>()
            .Aggregate((BookMetadata?)null, (merged, next) => merged is null ? next : Merge(merged, next));

        return new BookLookupResult(book, results.Any(r => r.SourceFailed));
    }

    private async Task<BookLookupResult> TryFindAsync(IBookSource source, string isbn13, CancellationToken ct)
    {
        try
        {
            return new BookLookupResult(await source.FindAsync(isbn13, ct), SourceFailed: false);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException || ex.InnerException is TimeoutException)
        {
            logger.LogWarning(ex, "Źródło {Source} zawiodło dla ISBN {Isbn}", source.Name, isbn13);
            return new BookLookupResult(null, SourceFailed: true);
        }
    }

    // Ważniejsze źródło wygrywa, kolejne tylko uzupełnia braki
    private static BookMetadata Merge(BookMetadata first, BookMetadata second) => first with
    {
        Title = first.Title ?? second.Title,
        // Podtytuł bierzemy tylko razem z tytułem, żeby nie łączyć dwóch różnych zapisów
        Subtitle = first.Title is null ? second.Subtitle : first.Subtitle,
        Authors = first.Authors ?? second.Authors,
        Publisher = first.Publisher ?? second.Publisher,
        PublishedYear = first.PublishedYear ?? second.PublishedYear,
        PageCount = first.PageCount ?? second.PageCount,
        Language = first.Language ?? second.Language,
        CoverUrl = first.CoverUrl ?? second.CoverUrl,
    };
}
