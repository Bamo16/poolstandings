using System.Text.Json;
using PoolSite.Core.Slates;
using PoolSite.Web.Results;

namespace PoolSite.Web.Tests.Results;

public sealed class ScoreboardReaderTests
{
    private readonly FakeEspn _espn = new();

    [Fact]
    public void A_finished_game_gives_its_winner_with_scores_by_side_not_by_ESPNs_order()
    {
        _espn.Final(1, "2026-12-18T19:30Z", ("cincinnati", 27), ("alabama", 20));

        Assert.Equal([new GameResult(1, "cincinnati", 20, 27)], Read().Results);
    }

    [Fact]
    public void A_later_game_is_read_from_the_same_scoreboard_as_the_game_before_it()
    {
        _espn.Final(28, "2026-12-20T00:30Z", ("texas-tech", 35), ("miami-fl", 33));
        _espn.Final(29, "2026-12-31T00:30Z", ("texas-tech", 24), ("utah", 10));

        Assert.Equal(
            [new GameResult(28, "texas-tech", 33, 35), new GameResult(29, "texas-tech", 10, 24)],
            Read().Results
        );
    }

    [Fact]
    public void A_cancelled_game_has_a_result_with_no_winner()
    {
        _espn.Set(6, "2026-12-25T00:00Z", "STATUS_CANCELED", "post", "Canceled");

        Assert.Equal([new GameResult(6, WinnerId: null)], Read().Results);
    }

    [Fact]
    public void A_postponed_game_stays_unplayed_and_says_so()
    {
        _espn.Set(6, "2026-12-25T00:00Z", "STATUS_POSTPONED", "post", "Postponed");

        var reading = Read();

        Assert.Empty(reading.Results);
        Assert.Equal(new LiveScore(null, null, "Postponed", IsPlaying: false), reading.Live[6]);
    }

    [Fact]
    public void A_completed_game_with_no_winner_yet_is_shown_but_not_stored()
    {
        _espn.Set(
            1,
            "2026-12-18T19:30Z",
            "STATUS_FINAL",
            "post",
            "Final",
            isCompleted: false,
            ("alabama", 20),
            ("cincinnati", 27)
        );
        _espn.Playing(
            3,
            "2026-12-23T19:00Z",
            "Halftime",
            ("louisiana", 7),
            ("jacksonville-state", 3)
        );

        var reading = Read();

        Assert.Empty(reading.Results);
        Assert.Equal(new LiveScore(7, 3, "Halftime", IsPlaying: true), reading.Live[3]);
    }

    [Fact]
    public void A_team_that_is_not_in_the_game_wins_nothing()
    {
        _espn.Final(1, "2026-12-18T19:30Z", ("utah", 27), ("georgia", 20));

        var reading = Read();

        Assert.Empty(reading.Results);
        Assert.Contains("Game 1: ESPN's teams are not the slate's", reading.Warnings);
    }

    [Fact]
    public void ESPNs_own_words_are_understood()
    {
        var scoreboard = JsonSerializer.Deserialize(
            """
            {"events":[{"id":"401874406","date":"2026-12-18T19:30Z","name":"ignored",
              "status":{"period":4,"type":{"id":"3","name":"STATUS_FINAL","state":"post",
                "completed":true,"shortDetail":"Final"}},
              "competitions":[{"competitors":[
                {"homeAway":"home","winner":true,"score":"37","team":{"id":"333"}},
                {"homeAway":"away","winner":false,"score":"27","team":{"id":"2132"}}]}]}]}
            """,
            EspnJsonContext.Default.EspnScoreboard
        );

        var reading = ScoreboardReader.Read(scoreboard!, new(TestSite.Bowls.Slate, []));

        Assert.Equal([new GameResult(1, "alabama", 37, 27)], reading.Results);
        Assert.Equal(
            new DateTimeOffset(2026, 12, 18, 19, 30, 0, TimeSpan.Zero),
            reading.Kickoffs[1]
        );
    }

    private ScoreboardReading Read() =>
        ScoreboardReader.Read(_espn.Scoreboard, new(TestSite.Bowls.Slate, []));
}
