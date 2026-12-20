namespace Bookly.Api.Books;

public static class IsbnNormalizer
{
    // Zwraca poprawny ISBN-13 (same cyfry) albo null, gdy wejście nie jest ISBN-em
    public static string? Normalize(string? input)
    {
        if (input is null)
            return null;

        var isbn = string.Concat(input.Where(c => !char.IsWhiteSpace(c) && c is not ('-' or '–')))
            .ToUpperInvariant();

        return isbn.Length switch
        {
            13 when IsValidIsbn13(isbn) => isbn,
            10 when IsValidIsbn10(isbn) => ToIsbn13(isbn),
            _ => null,
        };
    }

    private static bool IsValidIsbn13(string isbn) =>
        isbn.All(char.IsAsciiDigit)
        && (isbn.StartsWith("978") || isbn.StartsWith("979"))
        && isbn[12] == CheckDigit13(isbn[..12]);

    // ISBN-10: wagi 10, 9, …, 1; suma podzielna przez 11; ostatni znak może być X (= 10)
    private static bool IsValidIsbn10(string isbn)
    {
        if (!isbn[..9].All(char.IsAsciiDigit) || !(char.IsAsciiDigit(isbn[9]) || isbn[9] == 'X'))
            return false;

        var sum = 0;
        for (var i = 0; i < 10; i++)
            sum += (10 - i) * (isbn[i] == 'X' ? 10 : isbn[i] - '0');

        return sum % 11 == 0;
    }
    // Odwrotność ToIsbn13; null dla 979…, bo te numery nie mają wersji 10-cyfrowej
    public static string? ToIsbn10(string isbn13)
    {
        if (!isbn13.StartsWith("978"))
            return null;

        var first9 = isbn13[3..12];
        var sum = 0;
        for (var i = 0; i < 9; i++)
            sum += (10 - i) * (first9[i] - '0');

        var check = (11 - sum % 11) % 11;
        return first9 + (check == 10 ? "X" : check.ToString());
    }
    private static string ToIsbn13(string isbn10)
    {
        var first12 = "978" + isbn10[..9];
        return first12 + CheckDigit13(first12);
    }

    // ISBN-13: wagi na przemian 1 i 3; cyfra kontrolna dopełnia sumę do wielokrotności 10
    private static char CheckDigit13(string first12)
    {
        var sum = 0;
        for (var i = 0; i < 12; i++)
            sum += (first12[i] - '0') * (i % 2 == 0 ? 1 : 3);

        return (char)('0' + (10 - sum % 10) % 10);
    }
}
