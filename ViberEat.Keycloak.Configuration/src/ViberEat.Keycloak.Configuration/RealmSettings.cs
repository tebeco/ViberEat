using System.Text.Json;
using System.Text.RegularExpressions;

namespace ViberEat.Keycloak.Configuration;

internal sealed record RealmSettings(
    Dictionary<string, string> Origins,
    Dictionary<string, string> Callbacks,
    Dictionary<string, string> BarFoodInstances)
{
    internal static RealmSettings Parse(Stream input)
    {
        using var document = JsonDocument.Parse(input);
        var sections = ReadObject(document.RootElement);
        RequireKeys(sections, ["origins", "callbacks", "barfoodInstances"], "settings");
        return new(ReadStrings(sections["origins"]), ReadStrings(sections["callbacks"]),
            ReadStrings(sections["barfoodInstances"]));
    }

    private static Dictionary<string, JsonElement> ReadObject(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Expected a JSON object.");

        var properties = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (!properties.TryAdd(property.Name, property.Value))
                throw new InvalidDataException("Duplicate JSON property.");
        }

        return properties;
    }

    private static Dictionary<string, string> ReadStrings(JsonElement element) =>
        ReadObject(element).ToDictionary(pair => pair.Key, pair =>
            pair.Value.ValueKind == JsonValueKind.String ? pair.Value.GetString()! :
            throw new InvalidDataException("Expected a JSON string."), StringComparer.Ordinal);

    internal static void RequireKeys<T>(Dictionary<string, T> values, IEnumerable<string> expected, string section)
    {
        if (!values.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(expected))
            throw new InvalidDataException($"Missing or unexpected keys in {section}.");
    }

    internal static Uri ValidateUrl(string value, bool local, bool origin)
    {
        // Check the original spelling before Uri normalizes dot segments and escapes.
        var match = Regex.Match(value, @"\A(https?)://([^/]+)(/.*)?\z", RegexOptions.CultureInvariant);
        if (!match.Success || value.Any(c => c <= ' ' || c >= '\x7f' || "*?#\\%@".Contains(c)) ||
            match.Groups[2].Value.EndsWith(':') ||
            !Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Port == 0 ||
            uri.HostNameType is UriHostNameType.Unknown or UriHostNameType.Basic ||
            (uri.Scheme != "https" && !(local && uri.Host is "localhost" or "127.0.0.1" or "[::1]")))
            throw new InvalidDataException("Expected an exact HTTPS URL or an HTTP loopback URL in local mode.");

        var path = match.Groups[3].Value;
        if (origin ? path.Length != 0 :
            !Regex.IsMatch(path, @"\A/[A-Za-z0-9._~/-]+\z", RegexOptions.CultureInvariant) ||
            path.Contains("//", StringComparison.Ordinal) || path.Split('/').Any(part => part is "." or ".."))
            throw new InvalidDataException("Expected an origin without a path or an exact callback path.");

        return uri;
    }
}
