using GitVersion.Configuration;
using GitVersion.Core.Tests.Helpers;
using GitVersion.Testing.Extensions;

namespace GitVersion.Core.Tests.IntegrationTests;

[TestFixture]
public class SuppressIncrementMessageScenarios : TestBase
{
    [Test]
    public void EqualsSemverNoneSuppressesAllIncrements()
    {
        var config = TrunkBasedConfigurationBuilder.New.Build();
        using var fixture = new EmptyRepositoryFixture();
        fixture.MakeATaggedCommit("1.0.0");
        fixture.MakeACommit("1 =semver: none");
        fixture.AssertFullSemver("1.0.0", config);
    }

    [Test]
    public void EqualsSemverNoneWithMultipleCommits()
    {
        var config = TrunkBasedConfigurationBuilder.New.Build();
        using var fixture = new EmptyRepositoryFixture();
        fixture.MakeATaggedCommit("1.0.0");
        fixture.MakeACommit("1 =semver: none");
        fixture.MakeACommit("2 =semver: none");
        fixture.MakeACommit("3 =semver: none");
        fixture.AssertFullSemver("1.0.0", config);
    }

    [Test]
    public void EqualsSemverMinorOverridesDefault()
    {
        var config = TrunkBasedConfigurationBuilder.New.Build();
        using var fixture = new EmptyRepositoryFixture();
        fixture.MakeATaggedCommit("1.0.0");
        fixture.MakeACommit("1 =semver: minor");
        fixture.AssertFullSemver("1.1.0", config);
    }

    [Test]
    public void EqualsSemverMajorOverridesDefault()
    {
        var config = TrunkBasedConfigurationBuilder.New.Build();
        using var fixture = new EmptyRepositoryFixture();
        fixture.MakeATaggedCommit("1.0.0");
        fixture.MakeACommit("1 =semver: major");
        fixture.AssertFullSemver("2.0.0", config);
    }

    [Test]
    public void MixedEqualsAndPlusSemverPlusSemverApplied()
    {
        // =semver: none only suppresses the branch default increment for that commit
        // It does NOT undo previous +semver increments
        var config = TrunkBasedConfigurationBuilder.New.Build();
        using var fixture = new EmptyRepositoryFixture();
        fixture.MakeATaggedCommit("1.0.0");
        fixture.MakeACommit("1 +semver: major");
        fixture.MakeACommit("2 =semver: none");
        fixture.AssertFullSemver("2.0.0", config);
    }

    [Test]
    public void EqualsSemverNoneOnFeatureBranch()
    {
        var config = TrunkBasedConfigurationBuilder.New.Build();
        using var fixture = new EmptyRepositoryFixture();
        fixture.MakeATaggedCommit("1.0.0");
        fixture.BranchTo("feature/foo");
        fixture.MakeACommit("1 =semver: none");
        fixture.AssertFullSemver("1.0.0-foo.1", config);
    }

    [Test]
    public void EqualsSemverMinorThenNoneNone()
    {
        // #4144 scenario 4: Tag 1.0.0 + +semver: minor + =semver: none × 2 → 1.1.0
        // The +semver: minor sets the increment, =semver: none suppresses branch default
        var config = TrunkBasedConfigurationBuilder.New.Build();
        using var fixture = new EmptyRepositoryFixture();
        fixture.MakeATaggedCommit("1.0.0");
        fixture.MakeACommit("1 +semver: minor");
        fixture.MakeACommit("2 =semver: none");
        fixture.MakeACommit("3 =semver: none");
        fixture.AssertFullSemver("1.1.0", config);
    }

    [Test]
    public void EqualsSemverNoneThenMinorThenNone()
    {
        // #4144 scenario 5: Tag 1.0.0 + =semver: none + +semver: minor + =semver: none → 1.1.0
        var config = TrunkBasedConfigurationBuilder.New.Build();
        using var fixture = new EmptyRepositoryFixture();
        fixture.MakeATaggedCommit("1.0.0");
        fixture.MakeACommit("1 =semver: none");
        fixture.MakeACommit("2 +semver: minor");
        fixture.MakeACommit("3 =semver: none");
        fixture.AssertFullSemver("1.1.0", config);
    }

    [Test]
    public void EqualsSemverNoneNoneThenMinor()
    {
        // #4144 scenario 6: Tag 1.0.0 + =semver: none × 2 + +semver: minor → 1.1.0
        var config = TrunkBasedConfigurationBuilder.New.Build();
        using var fixture = new EmptyRepositoryFixture();
        fixture.MakeATaggedCommit("1.0.0");
        fixture.MakeACommit("1 =semver: none");
        fixture.MakeACommit("2 =semver: none");
        fixture.MakeACommit("3 +semver: minor");
        fixture.AssertFullSemver("1.1.0", config);
    }
}
