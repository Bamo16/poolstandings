using Microsoft.EntityFrameworkCore;
using PoolSite.Core.Slates;

namespace PoolSite.Data;

public sealed class SlateWriter(PoolDb db)
{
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
