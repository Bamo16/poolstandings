using System.Globalization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using PoolSite.Core.Pools;
using PoolSite.Core.Slates;
using PoolSite.Data;
using PoolSite.Web.Results;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(PoolSite.Web.Tests.PostgresServer))]

namespace PoolSite.Web.Tests;

/// <summary>One Postgres for the whole run; each test makes its own database in it.</summary>
public sealed class PostgresServer : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(
        "postgres:18-alpine"
    ).Build();

    public string ConnectionString(string database) =>
        new Npgsql.NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Database = database,
            Pooling = false,
        }.ConnectionString;

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}

/// <summary>The site on its own database, with a clock and an ESPN the test controls.</summary>
public sealed class TestSite : WebApplicationFactory<Program>
{
    public static readonly SlateFile Bowls = SlateFile.Read(
        Path.Combine(AppContext.BaseDirectory, "slates", "2026-27-bowls"),
        "2026-27 bowls"
    );

    private readonly string _connectionString;

    public FakeTimeProvider Clock { get; } =
        new(DateTimeOffset.Parse("2026-12-18T12:00Z", CultureInfo.InvariantCulture));

    public FakeEspn Espn { get; } = new();

    private TestSite(string connectionString) => _connectionString = connectionString;

    public static async Task<TestSite> StartAsync(PostgresServer postgres)
    {
        var site = new TestSite(postgres.ConnectionString($"site_{Guid.NewGuid():N}"));
        await site.WithDbAsync(async db =>
        {
            await db.Database.MigrateAsync();
            await new SlateStore(db).SaveAsync(Bowls.Slate, CancellationToken.None);
        });

        return site;
    }

    public async Task WithDbAsync(Func<PoolDb, Task> action)
    {
        await using var db = new PoolDb(
            new DbContextOptionsBuilder<PoolDb>().UseNpgsql(_connectionString).Options
        );
        await action(db);
    }

    public Task SavePoolAsync(string group, params Entry[] entries) =>
        WithDbAsync(db =>
            new PoolStore(db).SaveAsync(
                new(
                    group,
                    $"The {group} group",
                    Bowls.Slate.Slug,
                    new("bowls", "Bowls", 1, Bowls.Points, Enum.GetValues<Tiebreaker>(), entries)
                ),
                CancellationToken.None
            )
        );

    /// <summary>An entry with side A in every game.</summary>
    public static Entry Entry(string name)
    {
        Dictionary<int, string> picks = [];
        foreach (var game in Bowls.Slate.Games)
        {
            picks[game.Number] = game.SideA is Side.WinnerOf(var earlier)
                ? picks[earlier]
                : game.SideA.ToString();
        }

        return new(name.ToLowerInvariant(), name, picks);
    }

    public Task<string> GetAsync(string path) =>
        CreateClient().GetStringAsync(path, TestContext.Current.CancellationToken);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:PoolSite", _connectionString);
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);
            services.AddSingleton<IScoreboardSource>(Espn);
        });
    }
}

public sealed class FakeEspn : IScoreboardSource
{
    private readonly Dictionary<int, EspnEvent> _events = [];

    public bool IsDown { get; set; }

    public int Fetches { get; private set; }

    public Task<EspnScoreboard?> FetchAsync(CancellationToken ct)
    {
        Fetches++;

        return Task.FromResult(IsDown ? null : Scoreboard);
    }

    public EspnScoreboard Scoreboard => new() { Events = [.. _events.Values] };

    public void Kickoff(int game, string date) => Set(game, date, "STATUS_SCHEDULED", "pre");

    public void Playing(
        int game,
        string date,
        string detail,
        params (string Team, int Score)[] teams
    ) => Set(game, date, "STATUS_IN_PROGRESS", "in", detail, teams: teams);

    /// <summary>The first team won.</summary>
    public void Final(int game, string date, params (string Team, int Score)[] teams) =>
        Set(game, date, "STATUS_FINAL", "post", "Final", isCompleted: true, teams);

    public void Set(
        int game,
        string date,
        string name,
        string state,
        string detail = "",
        bool isCompleted = false,
        params (string Team, int Score)[] teams
    ) =>
        _events[game] = new()
        {
            Id = TestSite.Bowls.Slate[game].EspnEventId,
            Date = DateTimeOffset.Parse(date, CultureInfo.InvariantCulture),
            Status = new()
            {
                Type = new()
                {
                    Name = name,
                    State = state,
                    Completed = isCompleted,
                    ShortDetail = detail,
                },
            },
            Competitions =
            [
                new()
                {
                    Competitors =
                    [
                        .. teams.Select(
                            (team, index) =>
                                new EspnCompetitor
                                {
                                    Winner = isCompleted ? index == 0 : null,
                                    Score = team.Score.ToString(CultureInfo.InvariantCulture),
                                    Team = new()
                                    {
                                        Id = TestSite.Bowls.Slate.Team(team.Team).EspnTeamId,
                                    },
                                }
                        ),
                    ],
                },
            ],
        };
}
