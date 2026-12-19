using System.Text.Json;
using Bookly.Api.Books.Import;

namespace Bookly.Api.Tests.Books.Import;

public class NationalLibraryParserTests
{
    private const string Isbn = "9788375780635";

    // Skrócona prawdziwa odpowiedź BN: najpierw ukraiński przekład, potem właściwa książka
    private const string Response = """
        {
          "bibs": [
            { "marc": { "fields": [
              { "008": "200728s2020    un           |000 j ukroc" },
              { "020": { "subfields": [{ "a": "9786171204997" }] } },
              { "020": { "subfields": [{ "z": "9788375780635" }, { "q": "(oryginał)" }] } },
              { "245": { "subfields": [{ "a": "Ostannê bažannâ :" }, { "b": "roman /" }] } }
            ] } },
            { "marc": { "fields": [
              { "008": "170103s2014    pl           |000 j pol  " },
              { "020": { "subfields": [{ "a": "9788375780635" }, { "q": "(oprawa miękka)" }] } },
              { "100": { "subfields": [{ "a": "Sapkowski, Andrzej" }, { "d": "(1948- )" }, { "e": "Autor" }] } },
              { "245": { "subfields": [{ "a": "Ostatnie życzenie /" }, { "c": "Andrzej Sapkowski." }] } },
              { "260": { "subfields": [{ "a": "Warszawa :" }, { "b": "SuperNOWA," }] } },
              { "300": { "subfields": [{ "a": "330, [6] stron ;" }, { "c": "20 cm." }] } }
            ] } }
          ]
        }
        """;

    private static BookMetadata? Parse(string json) =>
        NationalLibraryParser.Parse(JsonDocument.Parse(json).RootElement, Isbn);

    [Fact]
    public void Parse_SkipsTranslationsAndReadsMatchingRecord()
    {
        var expected = new BookMetadata(
            Isbn, Title: "Ostatnie życzenie", Authors: "Andrzej Sapkowski", Publisher: "SuperNOWA",
            PublishedYear: 2014, PageCount: 330, Language: "pl");

        Assert.Equal(expected, Parse(Response));
    }

    [Fact]
    public void Parse_IncludesCoAuthorsButNotTranslators()
    {
        var book = Parse("""
            { "bibs": [{ "marc": { "fields": [
              { "020": { "subfields": [{ "a": "9788375780635" }] } },
              { "100": { "subfields": [{ "a": "Veysset, Frédérique" }] } },
              { "700": { "subfields": [{ "a": "Łapiński, Paweł" }, { "e": "Tłumaczenie" }] } },
              { "700": { "subfields": [{ "a": "Thomas, Isabelle" }] } }
            ] } }] }
            """);

        Assert.Equal("Frédérique Veysset, Isabelle Thomas", book?.Authors);
    }

    [Fact]
    public void Parse_NoResults_ReturnsNull()
    {
        Assert.Null(Parse("""{ "bibs": [] }"""));
    }
}
