namespace Bookly.Api.Books.Import;

// Dane z zewnętrznego źródła. Tylko propozycja do formularza, nie zapisujemy jej w bazie.
public record BookMetadata(
    string Isbn13,
    string? Title = null,
    string? Subtitle = null,
    string? Authors = null,
    string? Publisher = null,
    int? PublishedYear = null,
    int? PageCount = null,
    string? Language = null,
    string? CoverUrl = null);
