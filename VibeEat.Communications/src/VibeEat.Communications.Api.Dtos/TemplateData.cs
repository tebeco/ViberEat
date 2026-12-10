using System.Text.Json.Serialization;
using static VibeEat.Communications.Api.Dtos.MailContractValues;

namespace VibeEat.Communications.Api.Dtos;

public abstract record TemplateData : IJsonOnDeserialized, IJsonOnSerializing
{
    internal abstract void Validate();

    void IJsonOnDeserialized.OnDeserialized() => Validate();
    void IJsonOnSerializing.OnSerializing() => Validate();

    public sealed override string ToString() => GetType().Name;
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UserEmailVerificationData(
    [property: JsonPropertyName("code"), JsonRequired] string Code,
    [property: JsonPropertyName("expiresAt"), JsonRequired] string ExpiresAt) : TemplateData
{
    internal override void Validate()
    {
        Require(IsSecret(Code), "code");
        Require(IsUtcTimestamp(ExpiresAt), "expiresAt");
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AdminInviteRequestedData(
    [property: JsonPropertyName("inviteId"), JsonRequired] string InviteId,
    [property: JsonPropertyName("requester"), JsonRequired] string Requester,
    [property: JsonPropertyName("reviewActions"), JsonRequired] ReviewActions ReviewActions) : TemplateData
{
    internal override void Validate()
    {
        Require(IsIdentifier(InviteId), "inviteId");
        Require(IsAddress(Requester), "requester");
        Require(ReviewActions is not null, "reviewActions");
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ReviewActions(
    [property: JsonPropertyName("approve"), JsonRequired] string Approve,
    [property: JsonPropertyName("deny"), JsonRequired] string Deny) : IJsonOnDeserialized, IJsonOnSerializing
{
    private void Validate()
    {
        Require(Approve == "ApproveAdminInvite", "approve");
        Require(Deny == "DenyAdminInvite", "deny");
    }

    void IJsonOnDeserialized.OnDeserialized() => Validate();
    void IJsonOnSerializing.OnSerializing() => Validate();
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AdminInviteDecidedData(
    [property: JsonPropertyName("inviteId"), JsonRequired] string InviteId,
    [property: JsonPropertyName("decision"), JsonRequired] string Decision) : TemplateData
{
    internal override void Validate()
    {
        Require(IsIdentifier(InviteId), "inviteId");
        Require(Decision is "approved" or "denied", "decision");
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record VendorAdminFirstLoginData(
    [property: JsonPropertyName("realm"), JsonRequired] string Realm,
    [property: JsonPropertyName("username"), JsonRequired] string Username,
    [property: JsonPropertyName("loginTarget"), JsonRequired] string LoginTarget,
    [property: JsonPropertyName("credential"), JsonRequired] OneUseCredential Credential) : TemplateData
{
    internal override void Validate()
    {
        Require(IsIdentifier(Realm), "realm");
        Require(IsIdentifier(Username), "username");
        Require(LoginTarget == "VendorAdminLogin", "loginTarget");
        Require(Credential is not null, "credential");
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record OneUseCredential(
    [property: JsonPropertyName("value"), JsonRequired] string Value,
    [property: JsonPropertyName("expiresAt"), JsonRequired] string ExpiresAt,
    [property: JsonPropertyName("oneUse"), JsonRequired] bool OneUse) : IJsonOnDeserialized, IJsonOnSerializing
{
    private void Validate()
    {
        Require(IsSecret(Value), "value");
        Require(IsUtcTimestamp(ExpiresAt), "expiresAt");
        Require(OneUse, "oneUse");
    }

    void IJsonOnDeserialized.OnDeserialized() => Validate();
    void IJsonOnSerializing.OnSerializing() => Validate();

    public override string ToString() => nameof(OneUseCredential);
}
