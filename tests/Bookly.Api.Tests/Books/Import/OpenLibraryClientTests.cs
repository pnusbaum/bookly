using Bookly.Api.Books.Import;

namespace Bookly.Api.Tests.Books.Import;

public class OpenLibraryClientTests
{
    private static OpenLibraryBook Book(string? title = null, string? publishDate = null) =>
        new(title, null, null, null, publishDate, null, null);

    [Theory]
    [InlineData("2014", 2014)]
    [InlineData("August 1, 2008", 2008)]
    [InlineData("9/27/1995", 1995)]
    [InlineData("nieznana", null)]
    [InlineData(null, null)]
    public void ToMetadata_ReadsYearFromVariousFormats(string? publishDate, int? expected)
    {
        Assert.Equal(expected, OpenLibraryClient.ToMetadata(Book(publishDate: publishDate), "x").PublishedYear);
    }

    [Fact]
    public void ToMetadata_ComposesPolishLetters()
    {
        var book = OpenLibraryClient.ToMetadata(Book(title: "z\u0307yczenie"), "x");

        Assert.Equal("\u017Cyczenie", book.Title);
    }
}
