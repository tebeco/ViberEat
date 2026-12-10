using System.Text.Json.Serialization;
using ViberEat.CheckoutSystem.Gateways.Api.Dtos;

namespace ViberEat.Referential.Api.Dtos;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ApplyResult : CheckoutPayload
{
    [JsonPropertyName("outcome")]
    public required ApplyOutcome Outcome { get; init; }

    [JsonPropertyName("checkoutSystemId")]
    public required string CheckoutSystemId { get; init; }

    [JsonPropertyName("accountId")]
    public required string AccountId { get; init; }

    [JsonPropertyName("eventId")]
    public required string EventId { get; init; }

    [JsonPropertyName("currentRevision")]
    public required long CurrentRevision { get; init; }

    protected override void Validate()
    {
        CheckId(CheckoutSystemId, nameof(CheckoutSystemId));
        CheckId(AccountId, nameof(AccountId));
        CheckId(EventId, nameof(EventId));
        CheckPosition(CurrentRevision, nameof(CurrentRevision));
    }
}

[JsonConverter(typeof(ApplyOutcomeConverter))]
public enum ApplyOutcome
{
    [JsonStringEnumMemberName("applied")] Applied,
    [JsonStringEnumMemberName("duplicate")] Duplicate,
    [JsonStringEnumMemberName("stale")] Stale
}

internal sealed class ApplyOutcomeConverter() : JsonStringEnumConverter<ApplyOutcome>(allowIntegerValues: false);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Profile : CheckoutPayload
{
    [JsonPropertyName("checkoutSystemId")]
    public required string CheckoutSystemId { get; init; }

    [JsonPropertyName("accountId")]
    public required string AccountId { get; init; }

    [JsonPropertyName("revision")]
    public required long Revision { get; init; }

    [JsonPropertyName("account")]
    public required ProviderAccount Account { get; init; }

    protected override void Validate()
    {
        CheckId(CheckoutSystemId, nameof(CheckoutSystemId));
        CheckId(AccountId, nameof(AccountId));
        CheckPosition(Revision, nameof(Revision));
        CheckAccount(AccountId, Account);
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AccountQueryResult : CheckoutPayload
{
    [JsonPropertyName("accounts")]
    public required IReadOnlyList<Profile> Accounts { get; init; }
}
