using System.Text.Json;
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
        string? isbn, NationalLibraryClient nationalLibrary, ILogger<NationalLibraryClient> logger, CancellationToken ct)
    {
        var isbn13 = IsbnNormalizer.Normalize(isbn);
        if (isbn13 is null)
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["isbn13"] = ["To nie jest poprawny ISBN. Sprawdź cyfry."],
            });

        try
        {
            var book = await nationalLibrary.FindAsync(isbn13, ct);
            return book is not null
                ? TypedResults.Ok(book)
                : TypedResults.Problem(title: "Nie znaleziono książki", statusCode: StatusCodes.Status404NotFound);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException || ex.InnerException is TimeoutException)
        {
            logger.LogWarning(ex, "Biblioteka Narodowa nie odpowiada poprawnie dla ISBN {Isbn}", isbn13);
            return TypedResults.Problem(title: "Katalog książek jest chwilowo niedostępny", statusCode: StatusCodes.Status502BadGateway);
        }
    }
}
