using System.Text.Json.Serialization;

namespace ViberEat.CheckoutSystem.Gateways.Api.Dtos;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Error : CheckoutPayload
{
    [JsonPropertyName("code")]
    public required CheckoutErrorCode Code { get; init; }

    [JsonPropertyName("message")]
    public required string Message { get; init; }

    protected override void Validate()
    {
        CheckName(Message, nameof(Message));
    }
}

[JsonConverter(typeof(CheckoutErrorCodeConverter))]
public enum CheckoutErrorCode
{
    [JsonStringEnumMemberName("invalid_request")] InvalidRequest,
    [JsonStringEnumMemberName("unknown_system")] UnknownSystem,
    [JsonStringEnumMemberName("unknown_account")] UnknownAccount,
    [JsonStringEnumMemberName("identity_conflict")] IdentityConflict,
    [JsonStringEnumMemberName("idempotency_conflict")] IdempotencyConflict,
    [JsonStringEnumMemberName("revision_conflict")] RevisionConflict,
    [JsonStringEnumMemberName("invalid_challenge")] InvalidChallenge,
    [JsonStringEnumMemberName("unavailable")] Unavailable
}

internal sealed class CheckoutErrorCodeConverter() : JsonStringEnumConverter<CheckoutErrorCode>(allowIntegerValues: false);
