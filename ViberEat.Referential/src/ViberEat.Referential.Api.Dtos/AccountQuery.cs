using System.Text.Json;
using System.Text.Json.Serialization;
using ViberEat.CheckoutSystem.Gateways.Api.Dtos;

namespace ViberEat.Referential.Api.Dtos;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AccountQuery : CheckoutPayload
{
    private string? normalizedEmail;
    private string? checkoutSystemId;
    private string? badgeId;

    [JsonPropertyName("normalizedEmail")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? NormalizedEmail
    {
        get => normalizedEmail;
        init => normalizedEmail = value ?? throw new JsonException("normalizedEmail cannot be null.");
    }

    [JsonPropertyName("checkoutSystemId")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CheckoutSystemId
    {
        get => checkoutSystemId;
        init => checkoutSystemId = value ?? throw new JsonException("checkoutSystemId cannot be null.");
    }

    [JsonPropertyName("badgeId")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? BadgeId
    {
        get => badgeId;
        init => badgeId = value ?? throw new JsonException("badgeId cannot be null.");
    }

    protected override void Validate()
    {
        if (NormalizedEmail is null)
        {
            CheckId(CheckoutSystemId, nameof(CheckoutSystemId));
            CheckId(BadgeId, nameof(BadgeId));
            return;
        }

        if (CheckoutSystemId is not null || BadgeId is not null)
            throw new JsonException("An email query cannot include badge scan fields.");

        CheckNormalizedEmail(NormalizedEmail);
    }
}
