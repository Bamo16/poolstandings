namespace PoolSite.Core.Pools;

/// <summary>One running of a pick-the-winner contest: its rules and its entries.</summary>
/// <param name="Points">What a right pick earns, by game number.</param>
public sealed record Pool(
    string Slug,
    string Name,
    int PaidPlaces,
    IReadOnlyDictionary<int, int> Points,
    IReadOnlyList<Tiebreaker> Tiebreakers,
    IReadOnlyList<Entry> Entries
);

/// <param name="Picks">The picked team's id, by game number.</param>
public sealed record Entry(string Slug, string Name, IReadOnlyDictionary<int, string> Picks);

public enum Tiebreaker
{
    ChampionRight,
    SemiFinalsRight,
    QuarterFinalsRight,
    RoundOneRight,
    AllRight,

    /// <summary>The last game's points, then the one before it, and so on; only once every game has a result.</summary>
    LatestGamesRight,
}
