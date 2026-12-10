using System.Text.Json;
using System.Text.Json.Nodes;
using VibeEat.Communications.Api.Dtos;

namespace VibeEat.Communications.Api.Tests.Contracts;

public sealed class NotificationTests
{
    private static readonly JsonObject Fixtures =
        JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures.json")))!.AsObject();

    [Theory]
    [InlineData("UserEmailVerification", typeof(UserEmailVerificationData))]
    [InlineData("AdminInviteRequested", typeof(AdminInviteRequestedData))]
    [InlineData("AdminInviteDecided", typeof(AdminInviteDecidedData))]
    [InlineData("VendorAdminFirstLogin", typeof(VendorAdminFirstLoginData))]
    public void SendUsesTheDocumentedWirePayload(string template, Type dataType)
    {
        var fixture = Valid(template);
        var notification = fixture.Deserialize<Notification>()!;
        Assert.IsType(dataType, notification.Data);
        Assert.True(JsonNode.DeepEquals(fixture, JsonSerializer.SerializeToNode(notification)));

    }

    [Theory]
    [InlineData("UserEmailVerification")]
    [InlineData("AdminInviteRequested")]
    [InlineData("AdminInviteDecided")]
    [InlineData("VendorAdminFirstLogin")]
    public void RejectsUnknownAndMissingFields(string template)
    {
        var fixtures = Fixtures[template]!;
        Assert.Throws<UnknownTemplateException>(() => fixtures["unknownTemplate"].Deserialize<Notification>());
        Assert.Throws<JsonException>(() => fixtures["missingRequiredData"].Deserialize<Notification>());

        var fixture = Valid(template);
        foreach (var (field, _) in fixture)
        {
            var missing = fixture.DeepClone().AsObject();
            missing.Remove(field);
            Assert.Throws<JsonException>(() => missing.Deserialize<Notification>());
        }

        foreach (var (field, _) in fixture["data"]!.AsObject())
        {
            var missing = fixture.DeepClone();
            missing["data"]!.AsObject().Remove(field);
            Assert.Throws<JsonException>(() => missing.Deserialize<Notification>());
        }

        fixture["templateVersion"] = 2;
        Assert.Throws<UnknownTemplateException>(() => fixture.Deserialize<Notification>());
    }

    [Theory]
    [InlineData("UserEmailVerification", "data.code", "null")]
    [InlineData("UserEmailVerification", "data.code", "\"\"")]
    [InlineData("UserEmailVerification", "data.expiresAt", "\"2099-02-30T12:15:00Z\"")]
    [InlineData("UserEmailVerification", "data.expiresAt", "\"2099-01-01T12:15:00+00:00\"")]
    [InlineData("UserEmailVerification", "recipient", "\" Recipient@example.invalid\"")]
    [InlineData("UserEmailVerification", "messageId", "\"00000000-0000-1000-8000-000000000001\"")]
    [InlineData("UserEmailVerification", "templateVersion", "\"1\"")]
    [InlineData("UserEmailVerification", "sender", "\"sender@example.invalid\"")]
    [InlineData("AdminInviteRequested", "data.requester", "\"Requester@example.invalid\"")]
    [InlineData("AdminInviteRequested", "data.reviewActions", "{\"approve\":\"ApproveAdminInvite\"}")]
    [InlineData("AdminInviteDecided", "data.decision", "\"pending\"")]
    [InlineData("VendorAdminFirstLogin", "data.loginTarget", "\"https://example.invalid\"")]
    [InlineData("VendorAdminFirstLogin", "data.credential.oneUse", "false")]
    [InlineData("VendorAdminFirstLogin", "data.credential.redirect", "\"example\"")]
    public void RejectsInvalidValues(string template, string path, string value)
    {
        var fixture = Valid(template);
        var fields = path.Split('.');
        JsonNode destination = fixture;
        foreach (var field in fields[..^1])
            destination = destination[field]!;
        destination[fields[^1]] = JsonNode.Parse(value);
        Assert.Throws<JsonException>(() => fixture.Deserialize<Notification>(JsonSerializerOptions.Web));
    }

    [Fact]
    public void ReplayComparisonUsesAllEnvelopeValuesRegardlessOfJsonOrder()
    {
        var fixture = Valid("VendorAdminFirstLogin");
        var original = fixture.Deserialize<Notification>()!;
        var reordered = new JsonObject(fixture.Reverse()
            .Select(property => KeyValuePair.Create(property.Key, property.Value?.DeepClone())));
        var credential = reordered["data"]!["credential"]!.AsObject();
        var value = credential["value"]!.DeepClone();
        credential.Remove("value");
        credential.Add("value", value);
        Assert.Equal(original, reordered.Deserialize<Notification>());

        credential["value"] = "<OTHER_CREDENTIAL>";
        var different = reordered.Deserialize<Notification>()!;
        Assert.Equal(original.MessageId, different.MessageId);
        Assert.NotEqual(original, different);
        Assert.NotEqual(original, original with { Recipient = "different@example.invalid" });
    }

    [Theory]
    [InlineData("UserEmailVerification")]
    [InlineData("VendorAdminFirstLogin")]
    public void ExpiryIsCheckedAtTheSuppliedTime(string template)
    {
        var notification = Valid(template).Deserialize<Notification>()!;
        var expiry = new DateTimeOffset(2099, 1, 1, 12, 15, 0, TimeSpan.Zero);
        Assert.False(notification.IsExpiredAt(expiry.AddTicks(-1)));
        Assert.True(notification.IsExpiredAt(expiry));
    }

    [Fact]
    public void SendResponseValidatesRequiredFieldsAndConstants()
    {
        var fixture = Valid("UserEmailVerification");
        var notification = fixture.Deserialize<Notification>()!;
        var acceptance = JsonSerializer.SerializeToNode(new SendAccepted(notification.MessageId))!;
        Assert.Equal("accepted", acceptance["status"]!.GetValue<string>());
        Assert.Equal(notification.MessageId, acceptance.Deserialize<SendAccepted>()!.MessageId);
        acceptance.AsObject().Remove("status");
        Assert.Throws<JsonException>(() => acceptance.Deserialize<SendAccepted>());
        var error = JsonSerializer.SerializeToNode(new MailError("message_id_conflict"));
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse("""{"code":"message_id_conflict"}"""), error));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<MailError>("""{"code":"unregistered"}"""));
    }

    [Fact]
    public void RejectsDuplicateFieldsAndInvalidProgrammaticValues()
    {
        var fixture = Valid("UserEmailVerification");
        var json = fixture.ToJsonString().Replace("\"code\":", "\"code\":\"other\",\"code\":");
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Notification>(json));

        var notification = fixture.Deserialize<Notification>()!;
        Assert.Throws<JsonException>(() => JsonSerializer.Serialize(notification with
        {
            Data = new UserEmailVerificationData("", "2099-01-01T12:15:00Z")
        }));
    }

    private static JsonObject Valid(string template) => Fixtures[template]!["valid"]!.DeepClone().AsObject();
}
