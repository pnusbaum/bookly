using System.Text.Json;

namespace Bookly.Api.Books.Import;

public class NationalLibraryClient(HttpClient http): IBookSource
{
    public const string SourceName = "Biblioteka Narodowa";

    public string Name => SourceName;

    
        public async Task<BookMetadata?> FindAsync(string isbn13, CancellationToken ct)
    {
        var book = await SearchAsync(isbn13, isbn13, ct);
        if (book is not null)
            return book;

        // Książki sprzed 2007 r. BN ma często zapisane tylko pod ISBN-10
        var isbn10 = IsbnNormalizer.ToIsbn10(isbn13);
        return isbn10 is null ? null : await SearchAsync(isbn10, isbn13, ct);
    }

    private async Task<BookMetadata?> SearchAsync(string query, string isbn13, CancellationToken ct)
    {
        var root = await http.GetFromJsonAsync<JsonElement>(
            $"api/institutions/bibs.json?isbnIssn={query}&limit=20", ct);

        return NationalLibraryParser.Parse(root, isbn13);
    }
}
