using ViberEat.CheckoutSystem.Gateways.Api.Dtos;
using static CheckoutContracts.Tests.ContractFixture;

namespace ViberEat.CheckoutSystem.Gateways.Api.Tests.Contracts;

public sealed class GatewayContractsTests
{
    [Fact]
    public void ReadsGatewayRequestsResponsesAndScopedVendorKeys()
    {
        var systems = RoundTrip<SystemList>(Http("listSystems", "response")).Systems;
        Assert.Equal(systems.Count, systems.Select(system => system.Id).Distinct().Count());
        Assert.Equal(systems.Count, systems.Select(system =>
            (system.CheckoutSystemVendorType, system.CheckoutSystemVendorId)).Distinct().Count());
        Assert.Single(systems.Select(system => system.CheckoutSystemVendorId).Distinct());

        var request = RoundTrip<SyncRequest>(Http("synchronize", "request"));
        var accepted = RoundTrip<SyncAccepted>(Http("synchronize", "response"));
        Assert.Equal(request.AfterWatermark, accepted.AfterWatermark);
        Assert.Contains(systems, system => system.Id == accepted.CheckoutSystemId);
    }

    [Fact]
    public void PreservesDecimalAmountsTicketsAndAccountFields()
    {
        var accounts = Messages("providerAccounts").Select(fixture => RoundTrip<ProviderAccount>(fixture!)).ToArray();
        Assert.Contains(accounts[0].Transactions, transaction => transaction.Amount < 0);
        Assert.Contains(accounts[0].Transactions, transaction => transaction.Amount > 0);
        Assert.Contains(accounts[0].Transactions.GroupBy(transaction => transaction.Ticket.TicketId),
            ticket => ticket.Count() > 1);
    }

    [Fact]
    public void ReadsHttpErrorsAndRejectsUnknownCodes()
    {
        foreach (var error in Errors)
            RoundTrip<Error>(error.Value!);

        Reject<Error>(Errors["400"]!, payload => payload["code"] = 0);
        Reject<Error>(Errors["400"]!, payload => payload["code"] = "missing");
        Reject<Error>(Errors["400"]!, payload => payload["code"] = "INVALID_REQUEST");
    }

    [Fact]
    public void RejectsWrongKeysVersionAndWatermark()
    {
        var fixture = Http("synchronize", "request");
        Reject<SyncRequest>(fixture, payload => payload.Remove("version"));
        Reject<SyncRequest>(fixture, payload => payload["version"] = 2);
        Reject<SyncRequest>(fixture, payload => payload["afterWatermark"] = -1);
        Reject<SyncRequest>(fixture, payload => payload["afterWatermark"] = 9_007_199_254_740_992L);
        Reject<SyncRequest>(fixture, payload => payload["afterWaterMark"] = 0);
    }

    [Fact]
    public void RejectsNumericOrInvalidAmountsAndDuplicateIdentities()
    {
        var fixture = Messages("providerAccounts")[0]!;
        Reject<ProviderAccount>(fixture, payload => payload["cashBalance"] = 20);
        Reject<ProviderAccount>(fixture, payload => payload["cashBalance"] = "1e2");
        Reject<ProviderAccount>(fixture, payload => payload["currency"] = "eur");
        Reject<ProviderAccount>(fixture, payload => payload["badgeIds"]!.AsArray().Add("42"));
        Reject<ProviderAccount>(fixture, payload =>
        {
            var transactions = payload["transactions"]!.AsArray();
            transactions.Add(transactions[0]!.DeepClone());
        });
    }
}
