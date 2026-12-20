namespace Bookly.Api.Books.Import;

public class GoogleBooksClient(HttpClient http) : IBookSource
{
    public string Name => "Google Books";

    public async Task<BookMetadata?> FindAsync(string isbn13, CancellationToken ct)
    {
        // country: bez niego Google zgaduje kraj po adresie IP, co z serwerów w chmurze bywa zawodne
        var response = await http.GetFromJsonAsync<GoogleBooksResponse>(
            $"books/v1/volumes?q=isbn:{isbn13}&country=PL", ct);

        return response is null ? null : ToMetadata(response, isbn13);
    }

    public static BookMetadata? ToMetadata(GoogleBooksResponse response, string isbn13)
    {
        // Wyszukiwarka potrafi zwrócić inną książkę, więc sprawdzamy, czy ISBN naprawdę się zgadza
        var volume = response.Items?
            .Select(i => i.VolumeInfo)
            .FirstOrDefault(v => v?.IndustryIdentifiers?
                .Any(id => IsbnNormalizer.Normalize(id.Identifier) == isbn13) == true);

        if (volume is null)
            return null;

        return new BookMetadata(
            isbn13,
            Title: volume.Title,
            Subtitle: volume.Subtitle,
            Authors: volume.Authors is { Count: > 0 } authors ? string.Join(", ", authors) : null,
            Publisher: volume.Publisher,
            // "2014" albo "2014-05-01"
            PublishedYear: volume.PublishedDate is { Length: >= 4 } date && int.TryParse(date[..4], out var year) ? year : null,
            PageCount: volume.PageCount is > 0 ? volume.PageCount : null,
            Language: volume.Language,
            // Google podaje adresy http://, a strona działa po https://
            CoverUrl: volume.ImageLinks?.Thumbnail?.Replace("http://", "https://"));
    }
}

public record GoogleBooksResponse(List<GoogleBooksItem>? Items);

public record GoogleBooksItem(GoogleBooksVolume? VolumeInfo);

public record GoogleBooksVolume(
    string? Title = null,
    string? Subtitle = null,
    List<string>? Authors = null,
    string? Publisher = null,
    string? PublishedDate = null,
    int? PageCount = null,
    string? Language = null,
    List<GoogleBooksIdentifier>? IndustryIdentifiers = null,
    GoogleBooksImageLinks? ImageLinks = null);

public record GoogleBooksIdentifier(string? Identifier);

public record GoogleBooksImageLinks(string? Thumbnail);
