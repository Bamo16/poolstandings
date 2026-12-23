using PoolSite.Core.Pools;
using PoolSite.Core.Slates;
using PoolSite.Data;
using PoolSite.Web.Results;

namespace PoolSite.Web.Pools;

/// <summary>Everything a pool's pages show.</summary>
public sealed record PoolView(StoredPool Stored, CurrentSlate Current)
{
    public Pool Pool => Stored.Pool;

    public SlateProgress Progress => Current.Progress;

    public Slate Slate => Progress.Slate;

    public string Path => $"/{Stored.GroupSlug}/{Pool.Slug}";

    public IReadOnlyList<Standing> Standings { get; } =
        Core.Pools.Standings.Calculate(Stored.Pool, Current.Progress);

    /// <summary>The place as a scoreboard writes it: <c>1</c>, or <c>T2</c> when it is shared.</summary>
    public string PlaceLabel(Standing standing) =>
        Standings.Count(other => other.Place == standing.Place) > 1
            ? $"T{standing.Place}"
            : $"{standing.Place}";

    /// <summary>The team, or every team it could still be when only two are left, or the game that decides it.</summary>
    public string SideName(Side side) =>
        Progress.TeamOn(side) is { Name: var name } ? name
        : Progress.PossibleTeams(side) is { Count: 2 } possible
            ? string.Join(" or ", possible.Select(teamId => Slate.Team(teamId).Name))
        : side is Side.WinnerOf(var earlier) ? $"{Slate[earlier].Name} winner"
        : string.Empty;
}

public sealed class PoolViewLoader(PoolStore pools, SlateRefresher slates)
{
    /// <summary>Null when there is no such pool.</summary>
    public async Task<PoolView?> LoadAsync(string group, string? pool, CancellationToken ct) =>
        await pools.FindAsync(group.ToLowerInvariant(), pool?.ToLowerInvariant(), ct) is { } stored
            ? new(stored, await slates.LoadAsync(stored.SlateSlug, ct))
            : null;
}
