using PoolSite.Core.Slates;

namespace PoolSite.Core.Tests.Slates;

public sealed class SlateProgressTests
{
    // Game 28 is Miami against Texas Tech; its winner meets Utah in game 29.
    private static readonly SlateProgress MiamiLost = new(
        Season.Slate,
        [new GameResult(28, "texas-tech", 21, 35)]
    );

    [Fact]
    public void A_beaten_teams_later_picks_are_out_before_those_games_are_played()
    {
        Assert.Equal(PickState.Wrong, MiamiLost.State(28, "miami-fl"));
        Assert.Equal(PickState.Out, MiamiLost.State(29, "miami-fl"));
        Assert.Equal(PickState.Out, MiamiLost.State(35, "miami-fl"));
        Assert.Equal(PickState.Open, MiamiLost.State(35, "texas-tech"));
    }

    [Fact]
    public void A_later_games_side_is_known_once_the_game_before_it_is_over()
    {
        Assert.Equal("texas-tech", MiamiLost.TeamOn(Season.Slate[29].SideB)?.Id);
        Assert.Null(MiamiLost.TeamOn(Season.Slate[34].SideB));
        Assert.Equal(
            ["texas-tech", "utah"],
            MiamiLost.PossibleTeams(Season.Slate[34].SideB).Order(StringComparer.Ordinal)
        );
    }

    [Fact]
    public void After_a_cancelled_playoff_game_either_team_may_still_advance()
    {
        var progress = new SlateProgress(Season.Slate, [new GameResult(28, WinnerId: null)]);

        Assert.Equal(PickState.Cancelled, progress.State(28, "miami-fl"));
        Assert.Equal(PickState.Open, progress.State(29, "miami-fl"));
        Assert.Equal(PickState.Open, progress.State(29, "texas-tech"));
    }
}
