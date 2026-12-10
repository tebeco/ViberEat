using ViberEat.CheckoutSystemEvents.Dtos;
using static CheckoutContracts.Tests.ContractFixture;

namespace ViberEat.CheckoutSystemEvents.Tests.Contracts;

public sealed class VendorEventTests
{
    [Fact]
    public void PreservesVendorCoordinatesAndLifecycleVariants()
    {
        var events = Messages("vendorEvents").Select(fixture => RoundTrip<VendorEvent>(fixture!)).ToArray();
        var first = Assert.IsType<VendorCreate>(events[0]);
        var second = Assert.IsType<VendorCreate>(events[1]);
        var update = Assert.IsType<VendorUpdate>(events[2]);
        var deletion = Assert.IsType<VendorDelete>(events[3]);

        Assert.Equal(first.CheckoutSystemVendorId, second.CheckoutSystemVendorId);
        Assert.NotEqual(first.CheckoutSystemVendorType, second.CheckoutSystemVendorType);
        Assert.Equal(first.AccountId, second.AccountId);
        Assert.Equal(first.AccountId, update.Account.AccountId);
        Assert.Equal(update.AccountId, deletion.AccountId);
        Assert.True(first.Revision < update.Revision && update.Revision < deletion.Revision);
    }

    [Fact]
    public void RejectsUnknownTypesMissingCoordinatesAndInvalidSnapshots()
    {
        var creation = Messages("vendorEvents")[0]!;
        var deletion = Messages("vendorEvents")[3]!;
        Reject<VendorEvent>(creation, payload => payload["type"] = "account.changed");
        Reject<VendorEvent>(creation, payload => payload.Remove("checkoutSystemVendorType"));
        Reject<VendorEvent>(creation, payload => payload["revision"] = 0);
        Reject<VendorEvent>(creation, payload => payload["accountId"] = "other");
        Reject<VendorEvent>(creation, payload => payload.Remove("account"));
        Reject<VendorEvent>(deletion, payload => payload["account"] = creation["account"]!.DeepClone());
    }
}
