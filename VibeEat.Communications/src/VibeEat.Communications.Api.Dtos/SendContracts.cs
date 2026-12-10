using System.Text.Json.Serialization;
using static VibeEat.Communications.Api.Dtos.MailContractValues;

namespace VibeEat.Communications.Api.Dtos;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SendAccepted(
    [property: JsonPropertyName("messageId"), JsonRequired] string MessageId,
    [property: JsonPropertyName("status"), JsonRequired] string Status = "accepted")
    : IJsonOnDeserialized, IJsonOnSerializing
{
    private void Validate()
    {
        Require(IsMessageId(MessageId), "messageId");
        Require(Status == "accepted", "status");
    }

    void IJsonOnDeserialized.OnDeserialized() => Validate();
    void IJsonOnSerializing.OnSerializing() => Validate();
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MailError([property: JsonPropertyName("code"), JsonRequired] string Code)
    : IJsonOnDeserialized, IJsonOnSerializing
{
    private void Validate() => Require(Code is "invalid_request" or "unknown_template" or
        "expired_notification" or "unauthenticated" or "forbidden" or "message_id_conflict" or
        "unsupported_media_type" or "rate_limited" or "temporarily_unavailable", "code");

    void IJsonOnDeserialized.OnDeserialized() => Validate();
    void IJsonOnSerializing.OnSerializing() => Validate();
}
