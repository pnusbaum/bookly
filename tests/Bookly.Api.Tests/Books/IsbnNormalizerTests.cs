using Bookly.Api.Books;

namespace Bookly.Api.Tests.Books;

public class IsbnNormalizerTests
{
    [Theory]
    [InlineData("9788375780635", "9788375780635")]       // już poprawny
    [InlineData("978-83-7578-063-5", "9788375780635")]   // myślniki
    [InlineData(" 978 83 7578 063 5 ", "9788375780635")] // spacje
    [InlineData("0306406152", "9780306406157")]          // ISBN-10
    [InlineData("0-8044-2957-X", "9780804429573")]       // ISBN-10 z X
    [InlineData("080442957x", "9780804429573")]          // małe x
    [InlineData("9791032305690", "9791032305690")]       // prefiks 979
    public void Normalize_ValidIsbn_ReturnsIsbn13(string input, string expected)
    {
        Assert.Equal(expected, IsbnNormalizer.Normalize(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("123")]             // za krótki
    [InlineData("9788375780636")]   // zła cyfra kontrolna (ISBN-13)
    [InlineData("0306406153")]      // zła cyfra kontrolna (ISBN-10)
    [InlineData("X306406152")]      // X poza ostatnią pozycją
    [InlineData("5901234123457")]   // poprawny EAN, ale nie książka
    [InlineData("978837578063A")]   // litera
    public void Normalize_InvalidIsbn_ReturnsNull(string? input)
    {
        Assert.Null(IsbnNormalizer.Normalize(input));
    }
     
    [Theory]
    [InlineData("9788370541538", "8370541534")]
    [InlineData("9780804429573", "080442957X")]
    [InlineData("9791032305690", null)]
    public void ToIsbn10_ConvertsOnly978(string isbn13, string? expected)
    {
        Assert.Equal(expected, IsbnNormalizer.ToIsbn10(isbn13));
    }
}
