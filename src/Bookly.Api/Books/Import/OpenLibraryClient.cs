using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Bookly.Api.Books.Import;

public partial class OpenLibraryClient(HttpClient http) : IBookSource
{
    public string Name => "Open Library";

    public async Task<BookMetadata?> FindAsync(string isbn13, CancellationToken ct)
    {
        var key = $"ISBN:{isbn13}";
        var books = await http.GetFromJsonAsync<Dictionary<string, OpenLibraryBook>>(
            $"api/books?bibkeys={key}&format=json&jscmd=data", ct);

        return books?.GetValueOrDefault(key) is { } book ? ToMetadata(book, isbn13) : null;
    }

    public static BookMetadata ToMetadata(OpenLibraryBook book, string isbn13) => new(
        isbn13,
        Title: Clean(book.Title),
        Subtitle: Clean(book.Subtitle),
        Authors: Clean(string.Join(", ", book.Authors?.Select(a => a.Name) ?? [])),
        Publisher: Clean(book.Publishers?.FirstOrDefault()?.Name),
        PublishedYear: YearRegex().Match(book.PublishDate ?? "") is { Success: true } year ? int.Parse(year.Value) : null,
        PageCount: book.NumberOfPages,
        CoverUrl: book.Cover?.Large ?? book.Cover?.Medium);

    // Open Library zapisuje czasem "ż" jako dwa znaki (z + kropka); FormC skleja je w jeden
    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().Normalize(NormalizationForm.FormC);

    // Data bywa różna: "2014", "August 1, 2008", "9/27/1995"
    [GeneratedRegex(@"\b(1[5-9]|20)\d{2}\b")]
    private static partial Regex YearRegex();
}

public record OpenLibraryBook(
    string? Title,
    string? Subtitle,
    List<OpenLibraryName>? Authors,
    List<OpenLibraryName>? Publishers,
    [property: JsonPropertyName("publish_date")] string? PublishDate,
    [property: JsonPropertyName("number_of_pages")] int? NumberOfPages,
    OpenLibraryCover? Cover);

public record OpenLibraryName(string? Name);

public record OpenLibraryCover(string? Medium, string? Large);
