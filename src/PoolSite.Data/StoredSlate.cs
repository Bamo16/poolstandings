using PoolSite.Core.Slates;

namespace PoolSite.Data;

/// <summary>A slate as the database has it.</summary>
/// <param name="FetchedAt">When ESPN last answered; null before the first time.</param>
public sealed record StoredSlate(
    Slate Slate,
    IReadOnlyList<GameResult> Results,
    DateTimeOffset? FetchedAt
);
