using System.Text.Json.Serialization;

namespace ViberEat.CheckoutSystem.Gateways.Api.Dtos;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CheckoutSystem : CheckoutPayload
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("checkoutSystemVendorType")]
    public required string CheckoutSystemVendorType { get; init; }

    [JsonPropertyName("checkoutSystemVendorId")]
    public required string CheckoutSystemVendorId { get; init; }

    protected override void Validate()
    {
        CheckId(Id, nameof(Id));
        CheckId(CheckoutSystemVendorType, nameof(CheckoutSystemVendorType));
        CheckId(CheckoutSystemVendorId, nameof(CheckoutSystemVendorId));
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SystemList : CheckoutPayload
{
    [JsonPropertyName("systems")]
    public required IReadOnlyList<CheckoutSystem> Systems { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SyncRequest : CheckoutPayload
{
    [JsonPropertyName("afterWatermark")]
    public required long AfterWatermark { get; init; }

    protected override void Validate()
    {
        CheckPosition(AfterWatermark, nameof(AfterWatermark), minimum: 0);
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SyncAccepted : CheckoutPayload
{
    [JsonPropertyName("checkoutSystemId")]
    public required string CheckoutSystemId { get; init; }

    [JsonPropertyName("synchronizationId")]
    public required string SynchronizationId { get; init; }

    [JsonPropertyName("afterWatermark")]
    public required long AfterWatermark { get; init; }

    protected override void Validate()
    {
        CheckId(CheckoutSystemId, nameof(CheckoutSystemId));
        CheckId(SynchronizationId, nameof(SynchronizationId));
        CheckPosition(AfterWatermark, nameof(AfterWatermark), minimum: 0);
    }
}
