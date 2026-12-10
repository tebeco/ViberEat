using System.Text.Json;
using System.Text.Json.Nodes;
using VibeEat.Communications.Api.Dtos;
using ViberEat.Emails.Api.Dtos;

namespace ViberEat.Emails.Api.Tests.Contracts;

public sealed class EmailContractTests
{
    private const string MessageId = "00000000-0000-4000-8000-000000000003";

    [Theory]
    [InlineData("UserEmailVerification")]
    [InlineData("AdminInviteRequested")]
    [InlineData("AdminInviteDecided")]
    [InlineData("VendorAdminFirstLogin")]
    public void SendNotificationIsAlsoTheRestIngestBody(string template)
    {
        using var fixtures = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures.json")));
        var fixture = fixtures.RootElement.GetProperty(template);
        var original = fixture.GetProperty("valid");
        var notification = original.Deserialize<Notification>()!;
        using var message = JsonSerializer.SerializeToDocument(notification);
        var ingest = message.RootElement;

        Assert.True(JsonElement.DeepEquals(original, ingest));
        Assert.Equal(notification, ingest.Deserialize<Notification>());
        Assert.Throws<JsonException>(() => fixture.GetProperty("missingRequiredData").Deserialize<Notification>());
    }

    [Fact]
    public void IngestAcceptanceUsesTheSameBodyForInitialAndReplayStatuses()
    {
        var expected = JsonNode.Parse($$"""{"messageId":"{{MessageId}}","status":"received"}""");
        Assert.True(JsonNode.DeepEquals(expected, JsonSerializer.SerializeToNode(new IngestAccepted(MessageId))));
        Assert.Equal(new IngestAccepted(MessageId), expected.Deserialize<IngestAccepted>());
        expected!["status"] = "accepted";
        Assert.Throws<JsonException>(() => expected.Deserialize<IngestAccepted>());
    }

    [Fact]
    public void InboxRoundTripsRenderedMessagesAndAnEmptyMailbox()
    {
        var expected = JsonNode.Parse($$$"""
            {"messages":[{"messageId":"{{{MessageId}}}","sender":"notifications@example.invalid",
            "receivedAt":"2099-01-01T12:00:00.123456Z",
            "content":{"subject":"Invitation decision","text":"Your invitation was approved."}}]}
            """);
        var inbox = expected.Deserialize<InboxResponse>()!;
        Assert.Equal("Invitation decision", Assert.Single(inbox.Messages).Content.Subject);
        Assert.True(JsonNode.DeepEquals(expected, JsonSerializer.SerializeToNode(inbox)));

        var empty = JsonSerializer.Deserialize<InboxResponse>("""{"messages":[]}""")!;
        Assert.Empty(empty.Messages);
        Assert.Equal("""{"messages":[]}""", JsonSerializer.Serialize(empty));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"messages":null}""")]
    [InlineData("""{"messages":[null]}""")]
    [InlineData("""{"messages":[{}]}""")]
    [InlineData("""{"messages":[],"recipient":"someone@example.invalid"}""")]
    public void InboxRejectsInvalidObjects(string json) =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<InboxResponse>(json));
}
