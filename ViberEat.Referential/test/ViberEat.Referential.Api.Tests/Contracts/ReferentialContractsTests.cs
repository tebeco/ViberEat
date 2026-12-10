using ViberEat.Referential.Api.Dtos;
using static CheckoutContracts.Tests.ContractFixture;

namespace ViberEat.Referential.Api.Tests.Contracts;

public sealed class ReferentialContractsTests
{
    [Fact]
    public void ReadsLookupResponsesAndRetainsScopedAccountAndBadgeIdentities()
    {
        var query = RoundTrip<AccountQuery>(Http("query", "request"));
        Assert.Equal("alex@example.test", query.NormalizedEmail);
        var profiles = RoundTrip<AccountQueryResult>(Http("query", "response")).Accounts;
        var scans = Messages("scans").Select(fixture => RoundTrip<AccountQuery>(fixture!)).ToArray();

        Assert.Equal(profiles.Count, scans.Length);
        Assert.Single(profiles.Select(profile => profile.AccountId).Distinct());
        Assert.Single(scans.Select(scan => scan.BadgeId).Distinct());
        Assert.Equal(profiles.Count, profiles.Select(profile =>
            (profile.CheckoutSystemId, profile.AccountId)).Distinct().Count());
        foreach (var scan in scans)
        {
            var profile = Assert.Single(profiles, profile => profile.CheckoutSystemId == scan.CheckoutSystemId);
            Assert.Contains(scan.BadgeId!, profile.Account.BadgeIds);
        }

        RoundTrip<Profile>(Http("profile", "response"));
    }

    [Fact]
    public void ReadsApplyResultAndChallengeExchange()
    {
        RoundTrip<ApplyResult>(Http("apply", "response"));
        RoundTrip<VerifiedEmail>(Http("verifiedEmail", "response"));
        var request = RoundTrip<ChallengeRequest>(Http("issueChallenge", "request"));
        RoundTrip<ChallengeIssued>(Http("issueChallenge", "response"));
        RoundTrip<ChallengeProof>(Http("verifyChallenge", "request"));
        var verified = RoundTrip<VerifiedEmail>(Http("verifyChallenge", "response"));
        Assert.True(verified.Verified);
        Assert.Equal(request.NormalizedEmail, verified.NormalizedEmail);
    }

    [Fact]
    public void RejectsMixedIncompleteAndNonNormalizedQueries()
    {
        var email = Http("query", "request");
        Reject<AccountQuery>(email, payload => payload["badgeId"] = "42");
        Reject<AccountQuery>(email, payload => payload["badgeId"] = null);
        Reject<AccountQuery>(email, payload => payload["normalizedEmail"] = "Alex@example.test");
        Reject<AccountQuery>(Messages("scans")[0]!, payload => payload.Remove("checkoutSystemId"));
    }

    [Fact]
    public void RejectsInvalidApplyResultsAndMismatchedProfiles()
    {
        var apply = Http("apply", "response");
        Reject<ApplyResult>(apply, payload => payload["outcome"] = 0);
        Reject<ApplyResult>(apply, payload => payload["outcome"] = "pending");
        Reject<ApplyResult>(apply, payload => payload["outcome"] = "Applied");
        Reject<ApplyResult>(apply, payload => payload["currentRevision"] = 0);
        Reject<Profile>(Http("profile", "response"), payload => payload["accountId"] = "other");
    }
}
