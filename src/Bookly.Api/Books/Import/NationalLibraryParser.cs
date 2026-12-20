using System.Text.Json;
using System.Text.RegularExpressions;

namespace Bookly.Api.Books.Import;

// Czyta rekord MARC 21 z odpowiedzi Biblioteki Narodowej
public static partial class NationalLibraryParser
{
    private static readonly Dictionary<string, string> Languages = new()
    {
        ["pol"] = "pl", ["eng"] = "en", ["ger"] = "de", ["fre"] = "fr", ["spa"] = "es",
        ["ita"] = "it", ["rus"] = "ru", ["ukr"] = "uk", ["cze"] = "cs",
    };

    public static BookMetadata? Parse(JsonElement root, string isbn13)
    {
        foreach (var bib in root.GetProperty("bibs").EnumerateArray())
        {
            var fields = ReadFields(bib.GetProperty("marc").GetProperty("fields"));

            // BN zwraca też rekordy, w których ten ISBN jest tylko wzmianką (podpole z), np. przekłady
            var isOwnIsbn = fields
                .Where(f => f.Tag == "020")
                .SelectMany(f => f.All('a'))
                .Any(value => IsbnNormalizer.Normalize(value) == isbn13);

            if (isOwnIsbn)
                return ToMetadata(fields, isbn13);
        }

        return null;
    }

    private static BookMetadata ToMetadata(List<MarcField> fields, string isbn13)
    {
        var title = fields.FirstOrDefault(f => f.Tag == "245");
        var publication = fields.FirstOrDefault(f => f.Tag is "260" or "264");
        var pages = PagesRegex().Match(fields.FirstOrDefault(f => f.Tag == "300")?.First('a') ?? "");
        var control = fields.FirstOrDefault(f => f.Tag == "008")?.Value ?? "";

        return new BookMetadata(
            isbn13,
            Title: Clean(title is null ? null : string.Join(' ', title.All('a', 'n', 'p'))),
            Subtitle: Clean(title?.First('b')),
            Authors: ReadAuthors(fields),
            Publisher: Clean(publication?.First('b')),
            PublishedYear: control.Length >= 11 && int.TryParse(control[7..11], out var year) ? year : null,
            PageCount: pages.Success ? int.Parse(pages.Groups[1].Value) : null,
            Language: control.Length >= 38 ? ReadLanguage(control[35..38]) : null);
    }

    private static string? ReadAuthors(List<MarcField> fields)
    {
        // 100 = główny autor; 700 = pozostałe osoby: bierzemy autorów, pomijamy tłumaczy, redaktorów i utwory (t)
        var authors = fields
            .Where(f => f.Tag == "100" || (f.Tag == "700" && f.First('t') is null && IsAuthor(f)))
            .Select(f => f.First('a'))
            .OfType<string>()
            .Select(ToDisplayName)
            .Distinct()
            .ToList();

        return authors.Count == 0 ? null : string.Join(", ", authors);
    }

    private static bool IsAuthor(MarcField field)
    {
        var roles = field.All('e').ToList();
        return roles.Count == 0 || roles.Any(r => r.StartsWith("Autor", StringComparison.OrdinalIgnoreCase));
    }

    // "Sapkowski, Andrzej" → "Andrzej Sapkowski"
    private static string ToDisplayName(string name)
    {
        var parts = name.Trim().TrimEnd(',', '.').Split(", ", 2);
        return parts.Length == 2 ? $"{parts[1]} {parts[0]}" : parts[0];
    }

    private static string? ReadLanguage(string code) =>
        string.IsNullOrWhiteSpace(code) || code == "und" ? null : Languages.GetValueOrDefault(code, code);

    // Usuwa interpunkcję katalogową z końca: "Ostatnie życzenie /" → "Ostatnie życzenie"
    private static string? Clean(string? value)
    {
        var cleaned = value?.Trim().TrimEnd(' ', '/', ':', ';', ',', '=', '.');
        return string.IsNullOrEmpty(cleaned) ? null : cleaned;
    }

    // "330, [6] stron ;" → 330
    [GeneratedRegex(@"(\d+)(?:,\s*\[\d+\])?\s*(?:stron|s\.)")]
    private static partial Regex PagesRegex();

    private static List<MarcField> ReadFields(JsonElement fields)
    {
        var result = new List<MarcField>();
        foreach (var field in fields.EnumerateArray())
        {
            // Każde pole to obiekt z jednym kluczem: { "245": { "subfields": [...] } } albo { "008": "..." }
            var property = field.EnumerateObject().First();
            if (property.Value.ValueKind == JsonValueKind.String)
            {
                result.Add(new MarcField(property.Name, property.Value.GetString(), []));
                continue;
            }

            var subfields = property.Value.GetProperty("subfields").EnumerateArray()
                .SelectMany(s => s.EnumerateObject())
                .Select(s => (Code: s.Name[0], Value: s.Value.GetString() ?? ""))
                .ToList();
            result.Add(new MarcField(property.Name, null, subfields));
        }
        return result;
    }

    private sealed record MarcField(string Tag, string? Value, List<(char Code, string Value)> Subfields)
    {
        public IEnumerable<string> All(params char[] codes) =>
            Subfields.Where(s => codes.Contains(s.Code)).Select(s => s.Value);

        public string? First(char code) => All(code).FirstOrDefault();
    }
}
