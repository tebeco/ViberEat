using System.Text.Json.Serialization;
using ViberEat.CheckoutSystem.Gateways.Api.Dtos;

namespace ViberEat.Referential.Api.Dtos;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record VerifiedEmail : CheckoutPayload
{
    [JsonPropertyName("normalizedEmail")]
    public required string NormalizedEmail { get; init; }

    [JsonPropertyName("verified")]
    public required bool Verified { get; init; }

    protected override void Validate()
    {
        CheckNormalizedEmail(NormalizedEmail);
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ChallengeRequest : CheckoutPayload
{
    [JsonPropertyName("normalizedEmail")]
    public required string NormalizedEmail { get; init; }

    protected override void Validate()
    {
        CheckNormalizedEmail(NormalizedEmail);
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ChallengeIssued : CheckoutPayload
{
    [JsonPropertyName("challengeId")]
    public required string ChallengeId { get; init; }

    protected override void Validate()
    {
        CheckId(ChallengeId, nameof(ChallengeId));
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ChallengeProof : CheckoutPayload
{
    [JsonPropertyName("proof")]
    public required string Proof { get; init; }

    protected override void Validate()
    {
        CheckId(Proof, nameof(Proof));
    }
}
