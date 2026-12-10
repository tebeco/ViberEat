using System.Text.Json.Serialization;
using ViberEat.CheckoutSystem.Gateways.Api.Dtos;

namespace ViberEat.CheckoutSystemEvents.Dtos;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(VendorCreate), "account.created")]
[JsonDerivedType(typeof(VendorUpdate), "account.updated")]
[JsonDerivedType(typeof(VendorDelete), "account.deleted")]
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public abstract record VendorEvent : CheckoutPayload
{
    [JsonPropertyName("checkoutSystemVendorType")]
    public required string CheckoutSystemVendorType { get; init; }

    [JsonPropertyName("checkoutSystemVendorId")]
    public required string CheckoutSystemVendorId { get; init; }

    [JsonPropertyName("eventId")]
    public required string EventId { get; init; }

    [JsonPropertyName("accountId")]
    public required string AccountId { get; init; }

    [JsonPropertyName("revision")]
    public required long Revision { get; init; }

    protected override void Validate()
    {
        CheckId(CheckoutSystemVendorType, nameof(CheckoutSystemVendorType));
        CheckId(CheckoutSystemVendorId, nameof(CheckoutSystemVendorId));
        CheckId(EventId, nameof(EventId));
        CheckId(AccountId, nameof(AccountId));
        CheckPosition(Revision, nameof(Revision));
    }
}

public abstract record VendorAccountSnapshot : VendorEvent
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
public sealed record VendorCreate : VendorAccountSnapshot;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record VendorUpdate : VendorAccountSnapshot;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record VendorDelete : VendorEvent;
