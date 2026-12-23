using System.Net;
using Microsoft.EntityFrameworkCore;

namespace PoolSite.Web.Tests;

public sealed class SiteTests(PostgresServer postgres)
{
    private static readonly string[] PoolPaths =
    [
        "/pals",
        "/pals/bowls",
        "/pals/bowls/games",
        "/pals/bowls/entries/ada",
        "/pals/bowls/me",
    ];

    [Fact]
    public async Task A_result_is_stored_the_first_time_and_never_replaced()
    {
        await using var site = await TestSite.StartAsync(postgres);
        await site.SavePoolAsync("pals", TestSite.Entry("Ada"));
        site.Espn.Final(1, "2026-12-18T19:30Z", ("alabama", 37), ("cincinnati", 27));
        await site.GetAsync("/pals");

        site.Espn.Final(1, "2026-12-18T19:30Z", ("cincinnati", 99), ("alabama", 37));
        site.Clock.Advance(TimeSpan.FromHours(7));
        var page = await site.GetAsync("/pals");

        Assert.Equal(2, site.Espn.Fetches);
        Assert.Contains("""<td class="points">10</td>""", page);
        await site.WithDbAsync(async db =>
        {
            var result = await db.Results.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(("alabama", 37, 27), (result.WinnerId, result.ScoreA, result.ScoreB));
        });
    }

    [Fact]
    public async Task ESPN_is_asked_every_30_seconds_during_a_game_and_every_6_hours_otherwise()
    {
        await using var site = await TestSite.StartAsync(postgres);
        await site.SavePoolAsync("pals", TestSite.Entry("Ada"));
        site.Espn.Kickoff(1, "2026-12-18T19:30Z");

        await site.GetAsync("/pals"); // 12:00, the first ever
        site.Clock.Advance(TimeSpan.FromHours(5));
        await site.GetAsync("/pals"); // 17:00, nothing on
        Assert.Equal(1, site.Espn.Fetches);

        site.Clock.Advance(TimeSpan.FromHours(2)); // 19:00, kickoffs are 7 hours old
        await site.GetAsync("/pals");
        Assert.Equal(2, site.Espn.Fetches);

        site.Clock.Advance(TimeSpan.FromMinutes(31)); // 19:31, game 1 is on
        await site.GetAsync("/pals");
        await site.GetAsync("/pals");
        Assert.Equal(3, site.Espn.Fetches);

        site.Clock.Advance(TimeSpan.FromSeconds(31));
        await site.GetAsync("/pals");
        Assert.Equal(4, site.Espn.Fetches);
    }

    [Fact]
    public async Task With_ESPN_down_pages_show_what_is_stored_and_when_it_was_updated()
    {
        await using var site = await TestSite.StartAsync(postgres);
        await site.SavePoolAsync("pals", TestSite.Entry("Ada"));
        site.Espn.Final(1, "2026-12-18T19:30Z", ("alabama", 37), ("cincinnati", 27));
        await site.GetAsync("/pals");

        site.Espn.IsDown = true;
        site.Clock.Advance(TimeSpan.FromDays(1));

        foreach (var path in PoolPaths)
        {
            Assert.Contains(
                """<time datetime="2026-12-18T12:00:00Z">""",
                await site.GetAsync(path)
            );
        }

        Assert.Contains("""<td class="points">10</td>""", await site.GetAsync("/pals"));
    }

    [Fact]
    public async Task Two_groups_share_a_slate_and_never_mention_each_other()
    {
        await using var site = await TestSite.StartAsync(postgres);
        await site.SavePoolAsync("pals", TestSite.Entry("Ada"));
        await site.SavePoolAsync("crew", TestSite.Entry("Omar"));
        site.Espn.Final(1, "2026-12-18T19:30Z", ("alabama", 37), ("cincinnati", 27));

        foreach (var path in PoolPaths)
        {
            var page = await site.GetAsync(path);
            Assert.DoesNotContain("crew", page, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Omar", page, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("""<td class="points">10</td>""", await site.GetAsync("/crew"));
        Assert.Equal(1, site.Espn.Fetches);
        var home = await site.GetAsync("/");
        Assert.DoesNotContain("pals", home, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("crew", home, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Pool_pages_can_be_cached_set_no_cookie_and_only_the_demo_is_indexed()
    {
        await using var site = await TestSite.StartAsync(postgres);
        await site.SavePoolAsync("pals", TestSite.Entry("Ada"));
        await site.SavePoolAsync("demo", TestSite.Entry("Ada"));
        using var client = site.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        foreach (var path in (string[])[.. PoolPaths, "/demo", "/demo/bowls/games"])
        {
            using var response = await client.GetAsync(path, ct);
            Assert.False(response.Headers.Contains("Set-Cookie"));
            Assert.Equal(
                "public, max-age=0, s-maxage=30, stale-while-revalidate=86400",
                response.Headers.CacheControl?.ToString()
            );
            Assert.Equal(!path.StartsWith("/demo"), response.Headers.Contains("X-Robots-Tag"));
        }
    }

    [Theory]
    [InlineData("/nobody")]
    [InlineData("/pals/2019")]
    [InlineData("/pals/bowls/entries/nobody")]
    [InlineData("/pals/2019/me")]
    public async Task An_unknown_address_is_not_found_and_is_not_cached(string path)
    {
        await using var site = await TestSite.StartAsync(postgres);
        await site.SavePoolAsync("pals", TestSite.Entry("Ada"));

        using var response = await site.CreateClient()
            .GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Null(response.Headers.CacheControl);
    }

    [Fact]
    public async Task Entries_that_are_level_are_marked_as_sharing_their_place()
    {
        await using var site = await TestSite.StartAsync(postgres);
        await site.SavePoolAsync("pals", TestSite.Entry("Ada"), TestSite.Entry("Omar"));

        Assert.Contains(">T1</td>", await site.GetAsync("/pals"));
        Assert.Contains("<dd>T1</dd>", await site.GetAsync("/pals/bowls/entries/omar"));
    }

    [Fact]
    public async Task My_picks_leads_from_every_page_to_the_names_and_each_name_to_its_picks()
    {
        await using var site = await TestSite.StartAsync(postgres);
        await site.SavePoolAsync("pals", TestSite.Entry("Omar"), TestSite.Entry("Ada"));

        foreach (var path in PoolPaths)
            Assert.Contains("data-mine href=\"/pals/bowls/me\"", await site.GetAsync(path));

        var names = await site.GetAsync("/pals/bowls/me");
        var ada = names.IndexOf("""<a href="/pals/bowls/entries/ada" """, StringComparison.Ordinal);
        var omar = names.IndexOf(
            """<a href="/pals/bowls/entries/omar" """,
            StringComparison.Ordinal
        );
        Assert.InRange(ada, 0, omar);
    }

    [Fact]
    public async Task Saving_a_pool_again_replaces_its_entries()
    {
        await using var site = await TestSite.StartAsync(postgres);
        await site.SavePoolAsync("pals", TestSite.Entry("Ada"), TestSite.Entry("Omar"));
        await site.SavePoolAsync("pals", TestSite.Entry("Ada"), TestSite.Entry("Wren"));

        var page = await site.GetAsync("/pals");

        Assert.Contains("Wren", page);
        Assert.DoesNotContain("Omar", page);
    }

    [Fact]
    public async Task The_games_page_shows_live_scores_and_picks_of_teams_that_did_not_get_there()
    {
        await using var site = await TestSite.StartAsync(postgres);
        await site.SavePoolAsync("pals", TestSite.Entry("Ada"));
        site.Clock.Advance(TimeSpan.FromDays(14));
        site.Espn.Final(28, "2026-12-20T00:30Z", ("texas-tech", 35), ("miami-fl", 33));
        site.Espn.Final(29, "2026-12-31T00:30Z", ("texas-tech", 24), ("utah", 10));
        site.Espn.Playing(30, "2027-01-01T17:00Z", "3rd 5:21", ("notre-dame", 17), ("iowa", 14));

        var page = await site.GetAsync("/pals/bowls/games");

        Assert.Contains("3rd 5:21", page);
        // Ada has Notre Dame in game 34, and Georgia winning it all; Texas Tech got to game 34.
        var semiFinal = page[page.IndexOf("id=\"game-34\"", StringComparison.Ordinal)..];
        Assert.Contains(
            "Texas Tech",
            semiFinal[..semiFinal.IndexOf("</details>", StringComparison.Ordinal)]
        );
    }
}
