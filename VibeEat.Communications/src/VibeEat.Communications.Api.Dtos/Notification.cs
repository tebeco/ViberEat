using System.Text.Json;
using System.Text.Json.Serialization;
using static VibeEat.Communications.Api.Dtos.MailContractValues;

namespace VibeEat.Communications.Api.Dtos;

// Shared HTTP body for send and ingest, and the payload of the queue command.
[JsonConverter(typeof(NotificationJsonConverter))]
public sealed record Notification(string MessageId, string Recipient, TemplateData Data)
{
    public string Template => Data switch
    {
        UserEmailVerificationData => "UserEmailVerification",
        AdminInviteRequestedData => "AdminInviteRequested",
        AdminInviteDecidedData => "AdminInviteDecided",
        VendorAdminFirstLoginData => "VendorAdminFirstLogin",
        _ => throw new JsonException("Invalid notification template data.")
    };

    public int TemplateVersion => 1;

    // Apply this to new submissions after checking for an identical accepted replay.
    public bool IsExpiredAt(DateTimeOffset now)
    {
        var expiresAt = Data switch
        {
            UserEmailVerificationData verification => verification.ExpiresAt,
            VendorAdminFirstLoginData welcome => welcome.Credential.ExpiresAt,
            _ => null
        };
        return TryParseUtcTimestamp(expiresAt, out var expiry) && expiry <= now;
    }

    public override string ToString() => nameof(Notification);
}

public sealed class UnknownTemplateException() : JsonException("Unknown notification template or version.");

internal sealed class NotificationJsonConverter : JsonConverter<Notification>
{
    // Use fixed wire settings even when a host uses case-insensitive web defaults.
    private static readonly JsonSerializerOptions WireOptions = new()
    {
        AllowDuplicateProperties = false
    };

    public override bool HandleNull => true;

    public override Notification Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var envelope = JsonSerializer.Deserialize<Envelope>(ref reader, WireOptions)
            ?? throw new JsonException("Expected a notification object.");

        Require(IsMessageId(envelope.MessageId), "messageId");
        Require(IsAddress(envelope.Recipient), "recipient");
        Require(!string.IsNullOrEmpty(envelope.Template), "template");
        Require(envelope.Data.ValueKind == JsonValueKind.Object, "data");

        var dataType = (envelope.Template, envelope.TemplateVersion) switch
        {
            ("UserEmailVerification", 1) => typeof(UserEmailVerificationData),
            ("AdminInviteRequested", 1) => typeof(AdminInviteRequestedData),
            ("AdminInviteDecided", 1) => typeof(AdminInviteDecidedData),
            ("VendorAdminFirstLogin", 1) => typeof(VendorAdminFirstLoginData),
            _ => throw new UnknownTemplateException()
        };

        var data = (TemplateData)envelope.Data.Deserialize(dataType, WireOptions)!;
        return new Notification(envelope.MessageId, envelope.Recipient, data);
    }

    public override void Write(Utf8JsonWriter writer, Notification value, JsonSerializerOptions options)
    {
        if (value is null)
            throw new JsonException("Expected a notification object.");

        Require(IsMessageId(value.MessageId), "messageId");
        Require(IsAddress(value.Recipient), "recipient");
        var template = value.Template;
        var data = JsonSerializer.SerializeToElement(value.Data, value.Data.GetType(), WireOptions);
        JsonSerializer.Serialize(writer, new Envelope(value.MessageId, value.Recipient, template, value.TemplateVersion, data), WireOptions);
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    private sealed record Envelope(
        [property: JsonPropertyName("messageId"), JsonRequired] string MessageId,
        [property: JsonPropertyName("recipient"), JsonRequired] string Recipient,
        [property: JsonPropertyName("template"), JsonRequired] string Template,
        [property: JsonPropertyName("templateVersion"), JsonRequired] int TemplateVersion,
        [property: JsonPropertyName("data"), JsonRequired] JsonElement Data);
}
