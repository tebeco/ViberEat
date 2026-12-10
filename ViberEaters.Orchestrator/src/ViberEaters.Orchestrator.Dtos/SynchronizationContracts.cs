using System.Text.Json.Serialization;
using ViberEat.CheckoutSystem.Gateways.Api.Dtos;

namespace ViberEaters.Orchestrator.Dtos;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "operation")]
[JsonDerivedType(typeof(ImportReplacement), "replace")]
[JsonDerivedType(typeof(ImportDeletion), "delete")]
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public abstract record ImportedAccount : CheckoutPayload
{
    [JsonPropertyName("checkoutSystemId")]
    public required string CheckoutSystemId { get; init; }

    [JsonPropertyName("accountId")]
    public required string AccountId { get; init; }

    [JsonPropertyName("eventId")]
    public required string EventId { get; init; }

    [JsonPropertyName("revision")]
    public required long Revision { get; init; }

    protected override void Validate()
    {
        CheckId(CheckoutSystemId, nameof(CheckoutSystemId));
        CheckId(AccountId, nameof(AccountId));
        CheckId(EventId, nameof(EventId));
        CheckPosition(Revision, nameof(Revision));
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ImportReplacement : ImportedAccount
{
    [JsonPropertyName("account")]
    public required ProviderAccount Account { get; init; }

    protected override void Validate()
    {
        base.Validate();
        CheckAccount(AccountId, Account);
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ImportDeletion : ImportedAccount;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SyncCheckpoint : CheckoutPayload
{
    [JsonPropertyName("checkoutSystemId")]
    public required string CheckoutSystemId { get; init; }

    [JsonPropertyName("synchronizationId")]
    public required string SynchronizationId { get; init; }

    [JsonPropertyName("watermark")]
    public required long Watermark { get; init; }

    protected override void Validate()
    {
        CheckId(CheckoutSystemId, nameof(CheckoutSystemId));
        CheckId(SynchronizationId, nameof(SynchronizationId));
        CheckPosition(Watermark, nameof(Watermark), minimum: 0);
    }
}
