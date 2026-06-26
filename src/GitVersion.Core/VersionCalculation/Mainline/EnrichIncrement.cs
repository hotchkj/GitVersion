using System.ComponentModel;
using GitVersion.Configuration;
using GitVersion.Core;
using GitVersion.Extensions;
using GitVersion.Git;

namespace GitVersion.VersionCalculation.Mainline;

internal sealed class EnrichIncrement : IContextPreEnricher
{
    public void Enrich(MainlineIteration iteration, MainlineCommit commit, MainlineContext context)
    {
        var effectiveConfiguration = commit.GetEffectiveConfiguration(context.Configuration);

        if (!commit.IsDummy)
        {
            var equalsIncrement = FindEqualsSemverIncrement(commit.Value);
            if (equalsIncrement.HasValue)
            {
                commit.Increment = equalsIncrement.Value;
                context.Increment = equalsIncrement.Value;
            }
            else
            {
                var incrementForcedByBranch = effectiveConfiguration.Increment.ToVersionField();
                var incrementForcedByCommit = GetIncrementForcedByCommit(context, commit.Value, effectiveConfiguration);
                commit.Increment = incrementForcedByCommit;
                context.Increment = context.Increment.Consolidate(incrementForcedByBranch, incrementForcedByCommit);
            }
        }
        else
        {
            var incrementForcedByBranch = effectiveConfiguration.Increment.ToVersionField();
            commit.Increment = VersionField.None;
            context.Increment = context.Increment.Consolidate(incrementForcedByBranch, VersionField.None);
        }

        if (commit.Predecessor is not null && commit.Predecessor.BranchName != commit.BranchName)
            context.Label = null;
        context.Label ??= effectiveConfiguration.GetBranchSpecificLabel(commit.BranchName, null, context.Environment);

        if (effectiveConfiguration.IsMainBranch)
            context.BaseVersionSource = commit.Predecessor?.Value;
        context.ForceIncrement |= effectiveConfiguration.IsMainBranch || commit.IsPredecessorTheLastCommitOnTrunk(context.Configuration);
    }

    private static VersionField? FindEqualsSemverIncrement(ICommit commit)
    {
        // Check for =semver: none (absolute suppression)
        var suppressRegex = RegexPatterns.VersionCalculation.DefaultSuppressIncrementRegex;
        if (suppressRegex.IsMatch(commit.Message))
        {
            return VersionField.None;
        }

        // Check for =semver: patch|minor|major (explicit increment)
        var regex = RegexPatterns.VersionCalculation.DefaultExplicitIncrementRegex;
        var match = regex.Match(commit.Message);
        if (!match.Success)
        {
            return null;
        }

        return match.Groups[1].Value.ToLowerInvariant() switch
        {
            "patch" => VersionField.Patch,
            "minor" => VersionField.Minor,
            "major" => VersionField.Major,
            _ => null
        };
    }

    private static VersionField GetIncrementForcedByCommit(
        MainlineContext context, ICommit commit, EffectiveConfiguration configuration)
    {
        context.NotNull();
        commit.NotNull();
        configuration.NotNull();

        return configuration.CommitMessageIncrementing switch
        {
            CommitMessageIncrementMode.Enabled
                => context.IncrementStrategyFinder.GetIncrementForcedByCommit(commit, context.Configuration),
            CommitMessageIncrementMode.Disabled => VersionField.None,
            CommitMessageIncrementMode.MergeMessageOnly => commit.IsMergeCommit
                ? context.IncrementStrategyFinder.GetIncrementForcedByCommit(commit, context.Configuration) : VersionField.None,
            _ => throw new InvalidEnumArgumentException(
                nameof(configuration.CommitMessageIncrementing), (int)configuration.CommitMessageIncrementing, typeof(CommitMessageIncrementMode)
            )
        };
    }
}
