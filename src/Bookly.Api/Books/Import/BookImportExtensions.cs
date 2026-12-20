namespace Bookly.Api.Books.Import;

public static class BookImportExtensions
{
    // Kolejność rejestracji = priorytet źródeł (BN przesuwa jeszcze BookLookupService)
    public static IServiceCollection AddBookImport(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddBookSource<NationalLibraryClient>("https://data.bn.org.pl/");

        // Bez klucza aplikacja działa normalnie, tylko bez tego źródła
        var googleApiKey = configuration["GoogleBooks:ApiKey"];
        if (!string.IsNullOrWhiteSpace(googleApiKey))
            services.AddBookSource<GoogleBooksClient>("https://www.googleapis.com/")
                .ConfigureHttpClient(client => client.DefaultRequestHeaders.Add("X-Goog-Api-Key", googleApiKey));

        services.AddBookSource<OpenLibraryClient>("https://openlibrary.org/");
        services.AddTransient<BookLookupService>();
        return services;
    }

    private static IHttpClientBuilder AddBookSource<TSource>(this IServiceCollection services, string baseAddress)
        where TSource : class, IBookSource
    {
        services.AddTransient<IBookSource>(sp => sp.GetRequiredService<TSource>());
        return services.AddHttpClient<TSource>(client =>
        {
            client.BaseAddress = new Uri(baseAddress);
            client.Timeout = TimeSpan.FromSeconds(10);
        });
    }
}
