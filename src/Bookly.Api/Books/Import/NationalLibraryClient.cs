using System.Text.Json;

namespace Bookly.Api.Books.Import;

public class NationalLibraryClient(HttpClient http): IBookSource
{
    public const string SourceName = "Biblioteka Narodowa";

    public string Name => SourceName;

    
    public async Task<BookMetadata?> FindAsync(string isbn13, CancellationToken ct)
    {
        var root = await http.GetFromJsonAsync<JsonElement>(
            $"api/institutions/bibs.json?isbnIssn={isbn13}&limit=20", ct);

        return NationalLibraryParser.Parse(root, isbn13);
    }
}
