using PoolSite.Core.Slates;

namespace PoolSite.Core.Pools;

/// <summary>Scores a pool's entries and puts them in order.</summary>
public static class Standings
{
    // An entry's key is its points and then its value on each tiebreaker, compared in that order.
    private static readonly Comparer<int[]> KeyComparer = Comparer<int[]>.Create(
        (one, other) => one.AsSpan().SequenceCompareTo(other)
    );

    /// <summary>Best first; entries sharing a place are in name order.</summary>
    public static IReadOnlyList<Standing> Calculate(Pool pool, SlateProgress progress)
    {
        var scored = pool
            .Entries.Select(entry => Score(entry, pool, progress))
            .OrderByDescending(scored => scored.Key, KeyComparer)
            .ThenBy(scored => scored.Entry.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        List<Standing> standings = [];
        foreach (var (index, (entry, key, right, wrong, open)) in scored.Index())
        {
            var isShared = index > 0 && KeyComparer.Compare(key, scored[index - 1].Key) == 0;
            standings.Add(
                new(
                    entry,
                    isShared ? standings[^1].Place : index + 1,
                    key[0],
                    scored[0].Key[0] - key[0],
                    right,
                    wrong,
                    key[0] + open
                )
            );
        }

        return standings;
    }

    private static (Entry Entry, int[] Key, int Right, int Wrong, int Open) Score(
        Entry entry,
        Pool pool,
        SlateProgress progress
    )
    {
        var states = entry.Picks.ToDictionary(
            pick => pick.Key,
            pick => progress.State(pick.Key, pick.Value)
        );
        var right = states
            .Where(pick => pick.Value == PickState.Right)
            .Select(pick => pick.Key)
            .ToHashSet();

        return (
            entry,
            [
                right.Sum(gameNumber => pool.Points[gameNumber]),
                .. pool.Tiebreakers.SelectMany(tiebreaker => Values(tiebreaker, right, progress)),
            ],
            right.Count,
            states.Values.Count(state => state == PickState.Wrong),
            states.Where(pick => pick.Value == PickState.Open).Sum(pick => pool.Points[pick.Key])
        );
    }

    private static IEnumerable<int> Values(
        Tiebreaker tiebreaker,
        HashSet<int> right,
        SlateProgress progress
    )
    {
        return tiebreaker switch
        {
            Tiebreaker.ChampionRight => [RightIn(Round.Final)],
            Tiebreaker.SemiFinalsRight => [RightIn(Round.SemiFinal)],
            Tiebreaker.QuarterFinalsRight => [RightIn(Round.QuarterFinal)],
            Tiebreaker.RoundOneRight => [RightIn(Round.RoundOne)],
            Tiebreaker.AllRight => [right.Count],
            Tiebreaker.LatestGamesRight when !progress.IsFinished => [],
            // Everyone who got a game right earned the same for it, so right or wrong is enough.
            Tiebreaker.LatestGamesRight => progress
                .Slate.Games.Reverse()
                .Select(game => right.Contains(game.Number) ? 1 : 0),
            _ => throw new ArgumentOutOfRangeException(nameof(tiebreaker)),
        };

        int RightIn(Round round) =>
            progress.Slate.Games.Count(game => game.Round == round && right.Contains(game.Number));
    }
}

/// <summary>Where one entry stands.</summary>
/// <param name="Behind">Points behind the leader.</param>
/// <param name="Potential">The points if every pick that can still come right does.</param>
public sealed record Standing(
    Entry Entry,
    int Place,
    int Points,
    int Behind,
    int Right,
    int Wrong,
    int Potential
);
