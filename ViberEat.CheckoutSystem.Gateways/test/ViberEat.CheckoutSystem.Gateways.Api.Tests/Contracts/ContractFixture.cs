using System.Text.Json;
using System.Text.Json.Nodes;
using ViberEat.CheckoutSystem.Gateways.Api.Dtos;

namespace CheckoutContracts.Tests;

internal static class ContractFixture
{
    private static readonly JsonSerializerOptions Options = CheckoutJson.CreateOptions();

    private static readonly JsonNode Examples =
        JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "examples.json")))!;

    public static JsonArray Messages(string name) => Examples[name]!.AsArray();

    public static JsonNode Http(string route, string body) => Examples["http"]![route]![body]!;

    public static JsonObject Errors => Examples["errors"]!.AsObject();

    public static T RoundTrip<T>(JsonNode fixture) where T : class
    {
        var value = Assert.IsAssignableFrom<T>(fixture.Deserialize<T>(Options));
        var serialized = JsonSerializer.SerializeToNode(value, Options);
        Assert.True(JsonNode.DeepEquals(fixture, serialized), $"Expected {fixture}, got {serialized}");
        return value;
    }

    public static void Reject<T>(JsonNode fixture, Action<JsonObject> change)
    {
        var payload = fixture.DeepClone().AsObject();
        change(payload);
        Assert.Throws<JsonException>(() => payload.Deserialize<T>(Options));
    }
}
