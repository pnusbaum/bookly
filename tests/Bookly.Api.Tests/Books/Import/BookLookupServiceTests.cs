using Bookly.Api.Books.Import;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bookly.Api.Tests.Books.Import;

public class BookLookupServiceTests
{
    private const string PolishIsbn = "9788375780635";
    private const string ForeignIsbn = "9780345391803";

    private sealed class FakeSource(string name, Func<string, BookMetadata?> find) : IBookSource
    {
        public string Name => name;
        public Task<BookMetadata?> FindAsync(string isbn13, CancellationToken ct) => Task.FromResult(find(isbn13));
    }

    private static FakeSource NationalLibrary(Func<string, BookMetadata?> find) =>
        new(NationalLibraryClient.SourceName, find);

    private static FakeSource Other(Func<string, BookMetadata?> find) => new("Inne", find);

    private static Task<BookLookupResult> Find(string isbn, params IBookSource[] sources) =>
        new BookLookupService(sources, NullLogger<BookLookupService>.Instance).FindAsync(isbn, CancellationToken.None);

    [Theory]
    [InlineData(PolishIsbn, "z BN")]
    [InlineData(ForeignIsbn, "z innego")]
    public async Task FindAsync_PrefersSourceByIsbnPrefix(string isbn, string expectedTitle)
    {
        var result = await Find(isbn,
            NationalLibrary(i => new BookMetadata(i, Title: "z BN")),
            Other(i => new BookMetadata(i, Title: "z innego")));

        Assert.Equal(expectedTitle, result.Book?.Title);
    }

    [Fact]
    public async Task FindAsync_FillsGapsButKeepsTitleAndSubtitleTogether()
    {
        var result = await Find(PolishIsbn,
            NationalLibrary(i => new BookMetadata(i, Title: "Tytuł", PageCount: 330)),
            Other(i => new BookMetadata(i, Title: "Title", Subtitle: "Subtitle", PageCount: 1, CoverUrl: "https://x/c.jpg")));

        Assert.Equal(new BookMetadata(PolishIsbn, Title: "Tytuł", PageCount: 330, CoverUrl: "https://x/c.jpg"), result.Book);
    }

    [Fact]
    public async Task FindAsync_OneSourceFails_ReturnsDataFromOther()
    {
        var result = await Find(PolishIsbn,
            NationalLibrary(_ => throw new HttpRequestException("awaria")),
            Other(i => new BookMetadata(i, Title: "Tytuł")));

        Assert.Equal("Tytuł", result.Book?.Title);
    }

    [Fact]
    public async Task FindAsync_NothingFound_TellsWhetherSourceFailed()
    {
        var notFound = await Find(PolishIsbn, NationalLibrary(_ => null), Other(_ => null));
        var failed = await Find(PolishIsbn, NationalLibrary(_ => throw new HttpRequestException("awaria")), Other(_ => null));

        Assert.Equal(new BookLookupResult(null, SourceFailed: false), notFound);
        Assert.Equal(new BookLookupResult(null, SourceFailed: true), failed);
    }
}
