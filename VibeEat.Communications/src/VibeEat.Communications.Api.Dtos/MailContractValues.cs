using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace VibeEat.Communications.Api.Dtos;

public static partial class MailContractValues
{
    public static bool IsMessageId(string? value) => value is not null && MessageIdPattern().IsMatch(value);

    public static bool IsAddress(string? value) =>
        value is { Length: <= 254 } && AddressPattern().IsMatch(value);

    public static bool IsUtcTimestamp(string? value) => TryParseUtcTimestamp(value, out _);

    internal static bool TryParseUtcTimestamp(string? value, out DateTimeOffset timestamp)
    {
        timestamp = default;
        return value is not null && UtcPattern().IsMatch(value) &&
            DateTimeOffset.TryParseExact(value, "yyyy-MM-dd'T'HH:mm:ss.FFFFFF'Z'",
                CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out timestamp);
    }

    internal static bool IsIdentifier(string? value) => value is not null && IdentifierPattern().IsMatch(value);

    internal static bool IsSecret(string? value) => value is { Length: <= 512 } && SecretPattern().IsMatch(value);

    internal static void Require(bool valid, string property)
    {
        if (!valid)
            throw new JsonException($"Invalid contract field '{property}'.");
    }

    [GeneratedRegex(@"\A[0-9a-f]{8}-[0-9a-f]{4}-[47][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}\z")]
    private static partial Regex MessageIdPattern();

    [GeneratedRegex(@"\A(?=[^@]{1,64}@)[a-z0-9_+%-]+(?:\.[a-z0-9_+%-]+)*@[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?(?:\.[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?)+\z")]
    private static partial Regex AddressPattern();

    [GeneratedRegex(@"\A[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(?:\.[0-9]{1,6})?Z\z")]
    private static partial Regex UtcPattern();

    [GeneratedRegex(@"\A[a-zA-Z0-9][a-zA-Z0-9_-]{0,127}\z")]
    private static partial Regex IdentifierPattern();

    [GeneratedRegex(@"\A[!-~]+\z")]
    private static partial Regex SecretPattern();
}
