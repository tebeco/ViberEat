using ViberEaters.Orchestrator.Dtos;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ViberEaters.Orchestrator.Tests.Contracts;

public sealed class NotificationCommandTests
{
    private const string Valid = """{"command":"SendNotification","commandVersion":1,"notification":{"template":"AdminInviteDecided"}}""";

    [Fact]
    public void RoundTripsEnvelopeWithoutOwningTemplateData()
    {
        var command = JsonSerializer.Deserialize<SendNotification<JsonObject>>(Valid)!;
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(Valid), JsonSerializer.SerializeToNode(command)));
    }

    [Theory]
    [InlineData("command", "\"OtherCommand\"")]
    [InlineData("commandVersion", "2")]
    [InlineData("commandVersion", "\"1\"")]
    [InlineData("notification", "null")]
    public void RejectsWrongOrMissingEnvelopeFields(string field, string invalid)
    {
        var message = JsonNode.Parse(Valid)!.AsObject();
        message[field] = JsonNode.Parse(invalid);
        Assert.Throws<JsonException>(() => message.Deserialize<SendNotification<JsonObject>>(JsonSerializerOptions.Web));
        message.Remove(field);
        Assert.Throws<JsonException>(() => message.Deserialize<SendNotification<JsonObject>>(JsonSerializerOptions.Web));
    }
}
