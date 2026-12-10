using System.Text.Json;
using ViberEat.Eaters.Api.Dtos;

namespace ViberEat.Eaters.Api.Tests;

public sealed class EmailContractTests
{
    [Fact]
    public void AddEmailAcceptsAnAddressNotAnAccountOrIdentityId()
    {
        var request = JsonSerializer.Deserialize<AddEmailRequest>("""{"email":"other@example.test"}""");
        Assert.Equal(new AddEmailRequest("other@example.test"), request);
        var id = Guid.NewGuid();
        Assert.Equal($$"""{"challengeId":"{{id}}"}""", JsonSerializer.Serialize(new AddEmailAccepted(id)));
        Assert.Equal("""{"code":"012345"}""", JsonSerializer.Serialize(new ConfirmEmailRequest("012345")));
    }
}
