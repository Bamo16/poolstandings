using Microsoft.EntityFrameworkCore;
using PoolSite.Core.Slates;

namespace PoolSite.Data;

/// <summary>Reads and writes slates and their results.</summary>
public sealed class SlateStore(PoolDb db)
{
    public async Task<StoredSlate> LoadAsync(string slug, CancellationToken ct)
    {
        var row = await db
            .Slates.AsNoTracking()
            .Include(slate => slate.Teams)
            .Include(slate => slate.Games)
            .Include(slate => slate.Results)
            .AsSplitQuery()
            .SingleAsync(slate => slate.Slug == slug, ct);

        return new(
            new(
                row.Slug,
                row.Name,
                row.Teams.Select(team => new Team(
                    team.Id,
                    team.Name,
                    team.ShortName,
                    team.EspnTeamId,
                    team.Seed
                )),
                row.Games.Select(game => new Game(
                    game.Number,
                    Enum.Parse<Round>(game.Round),
                    game.Name,
                    Side.Parse(game.SideA),
                    Side.Parse(game.SideB),
                    game.EspnEventId,
                    game.Kickoff
                ))
            ),
            [
                .. row.Results.Select(result => new GameResult(
                    result.GameNumber,
                    result.WinnerId,
                    result.ScoreA,
                    result.ScoreB
                )),
            ],
            row.FetchedAt
        );
    }

    /// <summary>Records what ESPN said: kickoffs may change, but a stored result never does (ADR 0004).</summary>
    public async Task SaveFetchAsync(
        string slug,
        IReadOnlyCollection<GameResult> results,
        IReadOnlyDictionary<int, DateTimeOffset> kickoffs,
        DateTimeOffset fetchedAt,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        foreach (var (number, winnerId, scoreA, scoreB) in results)
        {
            await db.Database.ExecuteSqlAsync(
                $"""
                insert into result (slate_slug, game_number, winner_id, score_a, score_b, stored_at)
                values ({slug}, {number}, {winnerId}, {scoreA}, {scoreB}, {fetchedAt})
                on conflict do nothing
                """,
                ct
            );
        }

        foreach (var (number, kickoff) in kickoffs)
        {
            await db
                .Games.Where(game => game.SlateSlug == slug && game.Number == number)
                .ExecuteUpdateAsync(set => set.SetProperty(game => game.Kickoff, kickoff), ct);
        }

        await db
            .Slates.Where(slate => slate.Slug == slug)
            .ExecuteUpdateAsync(set => set.SetProperty(slate => slate.FetchedAt, fetchedAt), ct);
        await transaction.CommitAsync(ct);
    }

    /// <summary>Adds a slate, or brings its teams and games up to date; kickoffs and results stay.</summary>
    public async Task SaveAsync(Slate slate, CancellationToken ct)
    {
        var row = await db
            .Slates.Include(row => row.Teams)
            .Include(row => row.Games)
            .AsSplitQuery()
            .SingleOrDefaultAsync(row => row.Slug == slate.Slug, ct);
        if (row is null)
        {
            row = new() { Slug = slate.Slug, Name = slate.Name };
            db.Slates.Add(row);
        }

        row.Name = slate.Name;

        var kickoffs = row.Games.ToDictionary(game => game.Number, game => game.Kickoff);
        row.Teams.RemoveAll(team => slate.Teams.All(kept => kept.Id != team.Id));
        row.Games.RemoveAll(game => game.Number > slate.Games.Count);

        foreach (var team in slate.Teams)
        {
            var update = new TeamRow
            {
                SlateSlug = slate.Slug,
                Id = team.Id,
                Name = team.Name,
                ShortName = team.ShortName,
                EspnTeamId = team.EspnTeamId,
                Seed = team.Seed,
            };
            if (row.Teams.Find(existing => existing.Id == team.Id) is { } existing)
                db.Entry(existing).CurrentValues.SetValues(update);
            else
                row.Teams.Add(update);
        }

        foreach (var game in slate.Games)
        {
            var update = new GameRow
            {
                SlateSlug = slate.Slug,
                Number = game.Number,
                Round = game.Round.ToString(),
                Name = game.Name,
                SideA = game.SideA.ToString(),
                SideB = game.SideB.ToString(),
                EspnEventId = game.EspnEventId,
                Kickoff = game.Kickoff ?? kickoffs.GetValueOrDefault(game.Number),
            };
            if (row.Games.Find(existing => existing.Number == game.Number) is { } existing)
                db.Entry(existing).CurrentValues.SetValues(update);
            else
                row.Games.Add(update);
        }

        await db.SaveChangesAsync(ct);
    }
}
