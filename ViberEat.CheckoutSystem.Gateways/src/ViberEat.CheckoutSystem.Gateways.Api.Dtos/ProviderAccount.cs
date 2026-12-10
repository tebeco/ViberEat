using System.Text.Json;
using System.Text.Json.Serialization;

namespace ViberEat.CheckoutSystem.Gateways.Api.Dtos;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ProviderAccount : CheckoutPayload
{
    [JsonPropertyName("accountId")]
    public required string AccountId { get; init; }

    [JsonPropertyName("email")]
    public required string Email { get; init; }

    [JsonPropertyName("consumerFirstName")]
    public required string ConsumerFirstName { get; init; }

    [JsonPropertyName("consumerLastName")]
    public required string ConsumerLastName { get; init; }

    [JsonPropertyName("currency")]
    public required string Currency { get; init; }

    [JsonPropertyName("cashBalance")]
    [JsonConverter(typeof(CheckoutAmountConverter))]
    public required decimal CashBalance { get; init; }

    [JsonPropertyName("transactions")]
    public required IReadOnlyList<Transaction> Transactions { get; init; }

    [JsonPropertyName("badgeIds")]
    public required IReadOnlyList<string> BadgeIds { get; init; }

    protected override void Validate()
    {
        CheckId(AccountId, nameof(AccountId));
        CheckPattern(Email, @"\A[^\s@]+@[^\s@]+\z", nameof(Email));
        CheckName(ConsumerFirstName, nameof(ConsumerFirstName));
        CheckName(ConsumerLastName, nameof(ConsumerLastName));
        CheckPattern(Currency, @"\A[A-Z]{3}\z", nameof(Currency));

        if (BadgeIds.Distinct(StringComparer.Ordinal).Count() != BadgeIds.Count)
            throw new JsonException("Duplicate badge ID.");
        foreach (var badge in BadgeIds)
            CheckId(badge, nameof(BadgeIds));

        if (Transactions.Any(transaction => transaction is null) ||
            Transactions.Select(transaction => transaction.TransactionId).Distinct(StringComparer.Ordinal).Count() != Transactions.Count)
            throw new JsonException("Transactions must have unique transaction IDs.");
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Transaction : CheckoutValue
{
    [JsonPropertyName("transactionId")]
    public required string TransactionId { get; init; }

    [JsonPropertyName("amount")]
    [JsonConverter(typeof(CheckoutAmountConverter))]
    public required decimal Amount { get; init; }

    [JsonPropertyName("ticket")]
    public required Ticket Ticket { get; init; }

    protected override void Validate()
    {
        CheckId(TransactionId, nameof(TransactionId));
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Ticket : CheckoutValue
{
    [JsonPropertyName("ticketId")]
    public required string TicketId { get; init; }

    protected override void Validate()
    {
        CheckId(TicketId, nameof(TicketId));
    }
}
