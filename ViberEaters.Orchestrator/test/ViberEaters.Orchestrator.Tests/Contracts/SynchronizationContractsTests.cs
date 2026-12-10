using ViberEaters.Orchestrator.Dtos;
using static CheckoutContracts.Tests.ContractFixture;

namespace ViberEaters.Orchestrator.Tests.Contracts;

public sealed class SynchronizationContractsTests
{
    [Fact]
    public void ReadsServiceBusMessagesAndTheSharedHttpApplyRequest()
    {
        var imports = Messages("importedAccounts").Select(fixture => RoundTrip<ImportedAccount>(fixture!)).ToArray();
        var replacement = Assert.IsType<ImportReplacement>(imports[2]);
        Assert.Equal(20.00m, replacement.Account.CashBalance);
        Assert.Equal("debit-8", Assert.Single(replacement.Account.Transactions).TransactionId);
        Assert.Equal("42", Assert.Single(replacement.Account.BadgeIds));
        var deletion = Assert.IsType<ImportDeletion>(imports[3]);
        Assert.Equal(replacement.AccountId, deletion.AccountId);
        Assert.True(deletion.Revision > replacement.Revision);

        var checkpoint = RoundTrip<SyncCheckpoint>(Assert.Single(Messages("checkpoints"))!);
        Assert.All(imports.Where(import => import.CheckoutSystemId == checkpoint.CheckoutSystemId),
            import => Assert.InRange(import.Revision, 1, checkpoint.Watermark));
        var apply = Assert.IsType<ImportDeletion>(RoundTrip<ImportedAccount>(Http("apply", "request")));
        Assert.Equal(deletion, apply);
    }

    [Fact]
    public void RejectsInvalidImportVariantsAndCheckpoint()
    {
        var replacement = Messages("importedAccounts")[0]!;
        var deletion = Messages("importedAccounts")[3]!;
        Reject<ImportedAccount>(replacement, payload => payload.Remove("account"));
        Reject<ImportedAccount>(replacement, payload => payload["accountId"] = "other");
        Reject<ImportedAccount>(replacement, payload => payload["operation"] = "patch");
        Reject<ImportedAccount>(deletion, payload => payload["account"] = replacement["account"]!.DeepClone());
        Reject<SyncCheckpoint>(Messages("checkpoints")[0]!, payload => payload["watermark"] = -1);
    }
}
