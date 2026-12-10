using System.Text.Json;
using System.Text.Json.Serialization;
using VibeEat.Communications.Api.Dtos;

namespace ViberEat.Emails.Api.Dtos;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record IngestAccepted(
    [property: JsonPropertyName("messageId"), JsonRequired] string MessageId,
    [property: JsonPropertyName("status"), JsonRequired] string Status = "received")
    : IJsonOnDeserialized, IJsonOnSerializing
{
    private void Validate()
    {
        if (!MailContractValues.IsMessageId(MessageId) || Status != "received")
            throw new JsonException("Invalid ingest acceptance.");
    }

    void IJsonOnDeserialized.OnDeserialized() => Validate();
    void IJsonOnSerializing.OnSerializing() => Validate();
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record InboxResponse(
    [property: JsonPropertyName("messages"), JsonRequired] IReadOnlyList<ReceivedMessage> Messages)
    : IJsonOnDeserialized, IJsonOnSerializing
{
    private void Validate()
    {
        if (Messages is null || Messages.Any(message => message is null))
            throw new JsonException("Expected an array of received messages.");
    }

    void IJsonOnDeserialized.OnDeserialized() => Validate();
    void IJsonOnSerializing.OnSerializing() => Validate();
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ReceivedMessage(
    [property: JsonPropertyName("messageId"), JsonRequired] string MessageId,
    [property: JsonPropertyName("sender"), JsonRequired] string Sender,
    [property: JsonPropertyName("receivedAt"), JsonRequired] string ReceivedAt,
    [property: JsonPropertyName("content"), JsonRequired] MessageContent Content)
    : IJsonOnDeserialized, IJsonOnSerializing
{
    private void Validate()
    {
        if (!MailContractValues.IsMessageId(MessageId) || !MailContractValues.IsAddress(Sender) ||
            !MailContractValues.IsUtcTimestamp(ReceivedAt) || Content is null)
            throw new JsonException("Invalid received message.");
    }

    void IJsonOnDeserialized.OnDeserialized() => Validate();
    void IJsonOnSerializing.OnSerializing() => Validate();

    public override string ToString() => nameof(ReceivedMessage);
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MessageContent(
    [property: JsonPropertyName("subject"), JsonRequired] string Subject,
    [property: JsonPropertyName("text"), JsonRequired] string Text) : IJsonOnDeserialized, IJsonOnSerializing
{
    private void Validate()
    {
        if (string.IsNullOrEmpty(Subject) || string.IsNullOrEmpty(Text))
            throw new JsonException("Expected a subject and text.");
    }

    void IJsonOnDeserialized.OnDeserialized() => Validate();
    void IJsonOnSerializing.OnSerializing() => Validate();

    public override string ToString() => nameof(MessageContent);
}
