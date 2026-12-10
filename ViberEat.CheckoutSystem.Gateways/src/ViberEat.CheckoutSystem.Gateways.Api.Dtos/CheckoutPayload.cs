using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace ViberEat.CheckoutSystem.Gateways.Api.Dtos;

public abstract record CheckoutPayload : CheckoutValue
{
    [JsonPropertyName("version")]
    [JsonRequired]
    public int Version { get; init; } = 1;

    protected sealed override void ValidateJson()
    {
        if (Version != 1)
            throw new JsonException("Unsupported checkout payload version.");

        base.ValidateJson();
    }
}

public abstract record CheckoutValue : IJsonOnDeserialized, IJsonOnSerializing
{
    void IJsonOnDeserialized.OnDeserialized() => ValidateJson();
    void IJsonOnSerializing.OnSerializing() => ValidateJson();

    protected virtual void ValidateJson() => Validate();

    protected virtual void Validate() { }

    protected static void CheckPosition(long value, string field, long minimum = 1)
    {
        if (value < minimum || value > 9_007_199_254_740_991L)
            throw new JsonException($"Invalid {field}.");
    }

    protected static void CheckId(string? value, string field) =>
        CheckPattern(value, @"\A\S+\z", field);

    protected static void CheckNormalizedEmail(string? value) =>
        CheckPattern(value, @"\A[^\s@A-Z]+@[^\s@A-Z]+\z", "normalizedEmail");

    protected static void CheckName(string? value, string field) =>
        CheckPattern(value, @"\A\S(?:[^\r\n]*\S)?\z", field);

    protected static void CheckPattern(string? value, string pattern, string field)
    {
        if (value is null || !Regex.IsMatch(value, pattern))
            throw new JsonException($"Invalid {field}.");
    }

    protected static void CheckAccount(string accountId, ProviderAccount account)
    {
        if (account is null || !string.Equals(accountId, account.AccountId, StringComparison.Ordinal))
            throw new JsonException("The snapshot accountId must match the envelope accountId.");
    }
}
