using System.Text.Json;
using System.Text.Json.Serialization;

namespace ViberEaters.Orchestrator.Dtos;

/// <summary>Service Bus trigger envelope. In the notification flow the payload is VibeEat.Communications.Api.Dtos.Notification.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SendNotification<TNotification>(
    [property: JsonPropertyName("notification"), JsonRequired] TNotification Notification,
    [property: JsonPropertyName("command"), JsonRequired] string Command = "SendNotification",
    [property: JsonPropertyName("commandVersion"), JsonRequired, JsonNumberHandling(JsonNumberHandling.Strict)] int CommandVersion = 1)
    : IJsonOnDeserialized, IJsonOnSerializing where TNotification : class
{
    private void Validate()
    {
        if (Notification is null || Command != "SendNotification" || CommandVersion != 1)
            throw new JsonException("Invalid notification command header or payload.");
    }

    void IJsonOnDeserialized.OnDeserialized() => Validate();
    void IJsonOnSerializing.OnSerializing() => Validate();
}
