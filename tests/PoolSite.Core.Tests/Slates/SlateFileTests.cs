using PoolSite.Core.Slates;

namespace PoolSite.Core.Tests.Slates;

public sealed class SlateFileTests
{
    private static readonly SlateFile Bowls = SlateFile.Read(
        Path.Combine(AppContext.BaseDirectory, "slates", "2026-27-bowls"),
        "2026-27 bowls"
    );

    [Fact]
    public void The_bowl_slate_has_35_games_worth_1000_points_and_60_teams()
    {
        Assert.Equal("2026-27-bowls", Bowls.Slate.Slug);
        Assert.Equal(35, Bowls.Slate.Games.Count);
        Assert.Equal(60, Bowls.Slate.Teams.Count);
        Assert.Equal(1000, Bowls.Points.Values.Sum());
    }

    [Fact]
    public void Every_team_has_a_fixed_place_in_exactly_one_game()
    {
        var placed = Bowls
            .Slate.Games.SelectMany(game => (Side[])[game.SideA, game.SideB])
            .OfType<Side.Known>()
            .Select(side => side.TeamId);

        Assert.Equal(
            Bowls.Slate.Teams.Select(team => team.Id).Order(StringComparer.Ordinal),
            placed.Order(StringComparer.Ordinal)
        );
    }

    [Fact]
    public void A_game_that_waits_for_a_later_one_is_refused() =>
        Assert.Throws<InvalidDataException>(() =>
            new Slate(
                "loop",
                "Loop",
                [new("a", "A", "A", "1", null)],
                [
                    new(
                        1,
                        Round.Bowl,
                        "Backwards Bowl",
                        new Side.Known("a"),
                        new Side.WinnerOf(1),
                        "1",
                        null
                    ),
                ]
            )
        );
}
