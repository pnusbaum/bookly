namespace Bookly.Api.Books.Import;

public static class BookImportExtensions
{
    public static IServiceCollection AddBookImport(this IServiceCollection services)
    {
        services.AddBookSource<NationalLibraryClient>("https://data.bn.org.pl/");
        services.AddBookSource<OpenLibraryClient>("https://openlibrary.org/");
        services.AddTransient<BookLookupService>();
        return services;
    }

    private static void AddBookSource<TSource>(this IServiceCollection services, string baseAddress)
        where TSource : class, IBookSource
    {
        services.AddHttpClient<TSource>(client =>
        {
            client.BaseAddress = new Uri(baseAddress);
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddTransient<IBookSource>(sp => sp.GetRequiredService<TSource>());
    }
}
