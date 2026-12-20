using System.Text.Json;
using Bookly.Api.Books.Import;

namespace Bookly.Api.Tests.Books.Import;

public class GoogleBooksClientTests
{
    private const string Isbn = "9780345391803";

    private static BookMetadata? Parse(string json) => GoogleBooksClient.ToMetadata(
        JsonSerializer.Deserialize<GoogleBooksResponse>(json, JsonSerializerOptions.Web)!, Isbn);

    [Fact]
    public void ToMetadata_MapsMatchingVolume()
    {
        var book = Parse("""
            { "items": [
              { "volumeInfo": { "title": "Inna książka",
                  "industryIdentifiers": [{ "type": "ISBN_13", "identifier": "9788375780635" }] } },
              { "volumeInfo": { "title": "Tytuł", "authors": ["Anna A", "Jan B"],
                  "publishedDate": "1995-09-27", "pageCount": 0, "language": "en",
                  "industryIdentifiers": [{ "type": "ISBN_10", "identifier": "0345391802" }],
                  "imageLinks": { "thumbnail": "http://books.google.com/c?id=1" } } }
            ] }
            """);

        Assert.Equal(new BookMetadata(Isbn, Title: "Tytuł", Authors: "Anna A, Jan B", PublishedYear: 1995,
            Language: "en", CoverUrl: "https://books.google.com/c?id=1"), book);
    }

    [Theory]
    [InlineData("""{ "totalItems": 0 }""")]
    [InlineData("""{ "items": [{ "volumeInfo": { "title": "Bez ISBN" } }] }""")]
    public void ToMetadata_NoMatchingIsbn_ReturnsNull(string json)
    {
        Assert.Null(Parse(json));
    }
}
