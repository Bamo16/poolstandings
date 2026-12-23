using PoolSite.Core.Pools;
using PoolSite.Core.Slates;

namespace PoolSite.Core.Tests.Pools;

public sealed class StandingsTests
{
    private static readonly Dictionary<int, string> Winners = Season.Picks();

    [Fact]
    public void A_perfect_entry_earns_1000_and_one_wrong_bowl_costs_its_points()
    {
        var standings = Calculate(
            Season.Played(Winners),
            Season.Entry("Perfect", Season.Picks()),
            Season.Entry("Miss", Season.Picks(sideB: 1))
        );

        Assert.Equal(
            [("Perfect", 1, 1000, 0, 35, 0), ("Miss", 2, 990, 10, 34, 1)],
            standings.Select(row =>
                (row.Entry.Name, row.Place, row.Points, row.Behind, row.Right, row.Wrong)
            )
        );
    }

    [Fact]
    public void A_wrong_quarter_final_also_loses_the_later_picks_of_that_team()
    {
        // Picking Notre Dame to lose game 30 sends its opponent through games 34 and 35.
        var standing = Assert.Single(
            Calculate(Season.Played(Winners), Season.Entry("Upset", UpsetIn30()))
        );

        Assert.Equal(1000 - 45 - 65 - 80, standing.Points);
    }

    [Fact]
    public void A_later_playoff_pick_is_right_whoever_that_team_beat()
    {
        // Georgia wins game 31 whether or not the other side of it was picked right.
        var winners = Season.Picks(sideB: 25);
        var standing = Assert.Single(
            Calculate(Season.Played(winners), Season.Entry("Chalk", Season.Picks()))
        );

        Assert.Equal(1000 - 35, standing.Points);
    }

    [Theory]
    // Each pair misses the same number of points, and differs on this tiebreaker first.
    [InlineData(new[] { 13, 23, 24 }, new[] { 35 })] // 80 points: the champion
    [InlineData(new[] { 24, 25 }, new[] { 33 })] // 65 points: a semi-final
    [InlineData(new[] { 10, 21 }, new[] { 29 })] // 45 points: a quarter-final
    [InlineData(new[] { 6, 14 }, new[] { 28 })] // 34 or 35 points: evened out below
    [InlineData(new[] { 24 }, new[] { 1, 13 })] // 30 points: right picks in all
    [InlineData(new[] { 23 }, new[] { 24 })] // 30 points: the later game
    public void Entries_level_on_points_are_separated_by_the_tiebreakers_in_order(
        int[] ahead,
        int[] behind
    )
    {
        // Miss exactly these games, whoever else advanced: "nobody" stands for a wrong pick.
        var better = Season.Entry("Zed", Missing(ahead));
        var worse = Season.Entry("Abe", Missing(behind));
        var pool = Season.Pool(better, worse);
        var gap = ahead.Sum(game => pool.Points[game]) - behind.Sum(game => pool.Points[game]);
        if (gap != 0)
            pool = pool with { Points = Adjusted(pool.Points, ahead[0], -gap) };

        var standings = Standings.Calculate(pool, Season.Played(Winners));

        Assert.Equal(standings[0].Points, standings[1].Points);
        Assert.Equal(
            [("Zed", 1), ("Abe", 2)],
            standings.Select(row => (row.Entry.Name, row.Place))
        );
    }

    [Fact]
    public void The_latest_games_count_only_once_every_game_has_a_result()
    {
        Entry[] entries =
        [
            Season.Entry("Missed 23", Season.Picks(sideB: 23)),
            Season.Entry("Missed 24", Season.Picks(sideB: 24)),
        ];

        Assert.Equal([1, 1], Places(Season.Played(Winners, through: 34), entries));
        Assert.Equal([1, 2], Places(Season.Played(Winners), entries));
    }

    [Fact]
    public void Entries_still_level_share_a_place_and_the_next_place_skips_past_them()
    {
        var standings = Calculate(
            Season.Played(Winners),
            Season.Entry("Dot", Season.Picks(sideB: [1, 2])),
            Season.Entry("Cy", Season.Picks(sideB: 1)),
            Season.Entry("Bea", Season.Picks(sideB: 1)),
            Season.Entry("Ann", Season.Picks())
        );

        Assert.Equal(
            [("Ann", 1), ("Bea", 2), ("Cy", 2), ("Dot", 4)],
            standings.Select(row => (row.Entry.Name, row.Place))
        );
    }

    [Fact]
    public void A_cancelled_game_counts_neither_way_and_still_lets_the_season_finish()
    {
        var progress = Season.Played(Winners, cancelled: 24);
        var standings = Calculate(
            progress,
            Season.Entry("Right", Season.Picks()),
            Season.Entry("Wrong", Season.Picks(sideB: 24))
        );

        Assert.True(progress.IsFinished);
        Assert.All(standings, row =>
            Assert.Equal((1, 970, 34, 0), (row.Place, row.Points, row.Right, row.Wrong))
        );
    }

    [Fact]
    public void Potential_points_leave_out_picks_that_are_wrong_cancelled_or_of_a_team_already_out()
    {
        // Notre Dame loses game 30, and the picks of it in games 34 and 35 go with it.
        var picks = Season.Picks();
        picks[34] = picks[35] = picks[30];
        var progress = Season.Played(Season.Picks(sideB: 30), through: 30, cancelled: 1);

        var standing = Assert.Single(Calculate(progress, Season.Entry("Ann", picks)));

        Assert.Equal(1000 - 10 - 45 - 65 - 80, standing.Potential);
        Assert.Equal(standing.Potential - 45 - 45 - 65, standing.Points);
    }

    [Fact]
    public void Nothing_played_puts_everyone_level_in_first()
    {
        Assert.Equal(
            [1, 1],
            Places(
                new SlateProgress(Season.Slate, []),
                Season.Entry("Ann", Season.Picks()),
                Season.Entry("Bea", Season.Picks(sideB: 35))
            )
        );
    }

    [Fact]
    public void Random_seasons_match_a_separate_calculation()
    {
        var random = new Random(20261226);
        for (var season = 0; season < 300; season++)
        {
            var winners = RandomPicks(random);
            var through = random.Next(36);
            int[] cancelled = random.Next(3) == 0 ? [random.Next(1, 25)] : [];
            var progress = Season.Played(winners, through, cancelled);
            // Few enough differences that ties are common.
            Entry[] entries =
            [
                .. Enumerable
                    .Range(0, 12)
                    .Select(i =>
                        Season.Entry(
                            $"Entry {i:00}",
                            Season.Picks([random.Next(1, 36), random.Next(22, 36)])
                        )
                    ),
            ];

            var actual = Calculate(progress, entries);
            foreach (var row in actual)
            {
                var ahead = entries.Count(other => IsAhead(other, row.Entry));
                Assert.Equal(ahead + 1, row.Place);
                Assert.Equal(Measures(winners, through, cancelled).First()(row.Entry), row.Points);
            }

            bool IsAhead(Entry one, Entry other)
            {
                foreach (var measure in Measures(winners, through, cancelled))
                {
                    var (a, b) = (measure(one), measure(other));
                    if (a != b)
                        return a > b;
                }

                return false;
            }
        }
    }

    // The rules written out again, straight from docs/phase-1.md and without the scorer's types.
    private static IEnumerable<Func<Entry, int>> Measures(
        Dictionary<int, string> winners,
        int through,
        int[] cancelled
    )
    {
        yield return entry =>
            Enumerable.Range(1, 35).Sum(n => IsRight(entry, n) ? Season.Bowls.Points[n] : 0);
        yield return entry => Count(entry, 35, 35);
        yield return entry => Count(entry, 33, 34);
        yield return entry => Count(entry, 29, 32);
        yield return entry => Count(entry, 25, 28);
        yield return entry => Count(entry, 1, 35);
        if (through < 35)
            yield break;

        for (var i = 35; i >= 1; i--)
        {
            var number = i;
            yield return entry => IsRight(entry, number) ? Season.Bowls.Points[number] : 0;
        }

        bool IsRight(Entry entry, int number) =>
            number <= through
            && !cancelled.Contains(number)
            && entry.Picks[number] == winners[number];

        int Count(Entry entry, int first, int last) =>
            Enumerable.Range(first, last - first + 1).Count(number => IsRight(entry, number));
    }

    private static Dictionary<int, string> RandomPicks(Random random) =>
        Season.Picks([.. Enumerable.Range(1, 35).Where(_ => random.Next(2) == 0)]);

    private static Dictionary<int, string> UpsetIn30()
    {
        var picks = Season.Picks(sideB: 30);
        picks[34] = picks[35] = picks[30];

        return picks;
    }

    private static Dictionary<int, string> Missing(int[] games)
    {
        var picks = Season.Picks();
        foreach (var number in games)
            picks[number] = "nobody";

        return picks;
    }

    private static Dictionary<int, int> Adjusted(
        IReadOnlyDictionary<int, int> points,
        int gameNumber,
        int change
    ) =>
        points.ToDictionary(
            game => game.Key,
            game => game.Value + (game.Key == gameNumber ? change : 0)
        );

    private static IReadOnlyList<Standing> Calculate(
        SlateProgress progress,
        params Entry[] entries
    ) => Standings.Calculate(Season.Pool(entries), progress);

    private static IEnumerable<int> Places(SlateProgress progress, params Entry[] entries) =>
        Calculate(progress, entries).Select(row => row.Place);
}
