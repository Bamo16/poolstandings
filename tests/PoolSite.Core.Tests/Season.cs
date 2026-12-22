using PoolSite.Core.Pools;
using PoolSite.Core.Slates;

namespace PoolSite.Core.Tests;

/// <summary>The real slate with invented seasons and entries, starting from side A winning every game.</summary>
internal static class Season
{
    public static readonly SlateFile Bowls = SlateFile.Read(
        Path.Combine(AppContext.BaseDirectory, "slates", "2026-27-bowls"),
        "2026-27 bowls"
    );

    public static readonly IReadOnlyList<Tiebreaker> Tiebreakers = Enum.GetValues<Tiebreaker>();

    public static Slate Slate => Bowls.Slate;

    /// <summary>The picks of someone who takes side A everywhere, except for side B in these games.</summary>
    public static Dictionary<int, string> Picks(params int[] sideB)
    {
        Dictionary<int, string> picks = [];
        foreach (var game in Slate.Games)
        {
            var side = sideB.Contains(game.Number) ? game.SideB : game.SideA;
            picks[game.Number] = side switch
            {
                Side.Known(var teamId) => teamId,
                Side.WinnerOf(var earlier) => picks[earlier],
                _ => throw new ArgumentOutOfRangeException(nameof(sideB)),
            };
        }

        return picks;
    }

    public static Entry Entry(string name, IReadOnlyDictionary<int, string> picks) =>
        new(name.ToLowerInvariant(), name, picks);

    public static Pool Pool(params Entry[] entries) =>
        new("test", "Test", 3, Bowls.Points, Tiebreakers, entries);

    /// <summary>Results for the first games of the season, with some of them cancelled.</summary>
    public static SlateProgress Played(
        IReadOnlyDictionary<int, string> winners,
        int through = 35,
        params int[] cancelled
    ) =>
        new(
            Slate,
            winners
                .Where(winner => winner.Key <= through)
                .Select(winner => new GameResult(
                    winner.Key,
                    cancelled.Contains(winner.Key) ? null : winner.Value
                ))
        );
}
