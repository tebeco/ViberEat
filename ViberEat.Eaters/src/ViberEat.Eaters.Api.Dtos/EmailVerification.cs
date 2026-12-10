using System.Text.Json.Serialization;

namespace ViberEat.Eaters.Api.Dtos;

// Contracts for the authenticated consumer's additional-email flow (#25).
// Identity and vendor account IDs are never accepted from the browser here.
public sealed record AddEmailRequest([property: JsonPropertyName("email")] string Email);
public sealed record AddEmailAccepted([property: JsonPropertyName("challengeId")] Guid ChallengeId);
public sealed record ConfirmEmailRequest([property: JsonPropertyName("code")] string Code);
