using System.Globalization;
using System.Net;
using System.Text.Json;

namespace DotCast.Infrastructure.BookInfoProvider.Base;

public sealed record BookInfoSchema(string? Title, string? Author, string? ImgUrl, string? Description, int? PercentageRating, IReadOnlyList<string> Genres)
{
    public static BookInfoSchema? Extract(IEnumerable<string> scripts)
    {
        foreach (var script in scripts)
        {
            try
            {
                using var document = JsonDocument.Parse(script);
                foreach (var book in FindBooks(document.RootElement))
                {
                    var authors = Strings(book, "author", "name");
                    var image = Strings(book, "image", "url").FirstOrDefault();
                    int? percentage = null;
                    if (book.TryGetProperty("aggregateRating", out var rating) && rating.ValueKind == JsonValueKind.Object)
                    {
                        var value = Number(rating, "ratingValue");
                        var best = Number(rating, "bestRating") ?? 5;
                        if (value is >= 0 && best > 0) percentage = (int)Math.Round(Math.Clamp(value.Value / best * 100, 0, 100));
                    }
                    return new(Text(book, "name"), authors.FirstOrDefault(), image,
                        WebUtility.HtmlDecode(Text(book, "description")), percentage, Strings(book, "genre", "name").ToArray());
                }
            }
            catch (JsonException) { /* Another script or the visible page can still supply metadata. */ }
        }
        return null;
    }

    private static IEnumerable<JsonElement> FindBooks(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
                foreach (var book in FindBooks(item)) yield return book;
        }
        else if (element.ValueKind == JsonValueKind.Object)
        {
            if (Strings(element, "@type", "name").Any(type => type is "Book" or "Audiobook" or "https://schema.org/Book" or "https://schema.org/Audiobook"))
                yield return element;
            if (element.TryGetProperty("@graph", out var graph))
                foreach (var book in FindBooks(graph)) yield return book;
        }
    }

    private static IEnumerable<string> Strings(JsonElement element, string property, string objectProperty)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value)) yield break;
        var values = value.ValueKind == JsonValueKind.Array ? value.EnumerateArray().ToArray() : [value];
        foreach (var item in values)
        {
            var text = item.ValueKind == JsonValueKind.String ? item.GetString() : Text(item, objectProperty);
            if (!string.IsNullOrWhiteSpace(text)) yield return text.Trim();
        }
    }

    private static string? Text(JsonElement element, string property) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() : null;

    private static double? Number(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) &&
        double.TryParse(value.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number) ? number : null;
}
