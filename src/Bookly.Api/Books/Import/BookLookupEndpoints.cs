using Microsoft.AspNetCore.Http.HttpResults;

namespace Bookly.Api.Books.Import;

public static class BookLookupEndpoints
{
    public static IEndpointRouteBuilder MapBookLookupEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/books/lookup", Lookup);
        return app;
    }

    static async Task<Results<Ok<BookMetadata>, ProblemHttpResult, ValidationProblem>> Lookup(
        string? isbn, BookLookupService lookup, CancellationToken ct)
    {
        var isbn13 = IsbnNormalizer.Normalize(isbn);
        if (isbn13 is null)
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["isbn13"] = ["To nie jest poprawny ISBN. Sprawdź cyfry."],
            });

        var result = await lookup.FindAsync(isbn13, ct);

        if (result.Book is not null)
            return TypedResults.Ok(result.Book);

        return result.SourceFailed
            ? TypedResults.Problem(title: "Katalog książek jest chwilowo niedostępny", statusCode: StatusCodes.Status502BadGateway)
            : TypedResults.Problem(title: "Nie znaleziono książki", statusCode: StatusCodes.Status404NotFound);
    }
}
