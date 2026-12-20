namespace Bookly.Api.Books.Import;

public interface IBookSource
{
    string Name { get; }

    // null = źródło działa, ale nie zna tej książki; wyjątek = źródło zawiodło
    Task<BookMetadata?> FindAsync(string isbn13, CancellationToken ct);
}
