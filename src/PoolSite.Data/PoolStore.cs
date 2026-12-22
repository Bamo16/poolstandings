using Microsoft.EntityFrameworkCore;
using PoolSite.Core.Pools;

namespace PoolSite.Data;

/// <summary>Reads and writes pools with their entries and picks.</summary>
public sealed class PoolStore(PoolDb db)
{
    private const string PickWinners = "pick-winners";

    /// <summary>A group's pool, or its current one when no pool is named; null when there is none.</summary>
    public async Task<StoredPool?> FindAsync(
        string groupSlug,
        string? poolSlug,
        CancellationToken ct
    )
    {
        var row = await db
            .Pools.AsNoTracking()
            .Where(pool => pool.GroupSlug == groupSlug)
            .Where(pool =>
                poolSlug == null ? pool.Group!.CurrentPoolId == pool.Id : pool.Slug == poolSlug
            )
            .Include(pool => pool.Group)
            .Include(pool => pool.Games)
            .Include(pool => pool.Entries)
                .ThenInclude(entry => entry.Picks)
            .AsSplitQuery()
            .SingleOrDefaultAsync(ct);
        if (row is not { Group.Name: { } groupName })
            return null;

        if (row.Format != PickWinners)
            throw new InvalidDataException($"Pool {row.Id} has the unknown format '{row.Format}'");

        return new(
            groupSlug,
            groupName,
            row.SlateSlug,
            new(
                row.Slug,
                row.Name,
                row.PaidPlaces,
                row.Games.ToDictionary(game => game.GameNumber, game => game.Points),
                [.. row.Tiebreakers.Select(Enum.Parse<Tiebreaker>)],
                [
                    .. row.Entries.Select(entry => new Entry(
                        entry.Slug,
                        entry.DisplayName,
                        entry.Picks.ToDictionary(pick => pick.GameNumber, pick => pick.TeamId)
                    )),
                ]
            )
        );
    }

    /// <summary>Saves a pool whole, replacing the entries it had, and makes it its group's current one.</summary>
    public async Task SaveAsync(StoredPool stored, CancellationToken ct)
    {
        var (groupSlug, groupName, slateSlug, pool) = stored;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var group = await db.Groups.SingleOrDefaultAsync(row => row.Slug == groupSlug, ct);
        if (group is null)
        {
            group = new() { Slug = groupSlug, Name = groupName };
            db.Groups.Add(group);
        }

        var row = await db.Pools.SingleOrDefaultAsync(
            row => row.GroupSlug == groupSlug && row.Slug == pool.Slug,
            ct
        );
        if (row is null)
        {
            row = new()
            {
                GroupSlug = groupSlug,
                Slug = pool.Slug,
                Name = pool.Name,
                SlateSlug = slateSlug,
                Format = PickWinners,
                Tiebreakers = [],
            };
            db.Pools.Add(row);
        }
        else
        {
            // Picks go with their entry.
            await db.Set<EntryRow>().Where(entry => entry.PoolId == row.Id).ExecuteDeleteAsync(ct);
            await db.Set<PoolGameRow>().Where(game => game.PoolId == row.Id).ExecuteDeleteAsync(ct);
        }

        group.Name = groupName;
        row.Name = pool.Name;
        row.SlateSlug = slateSlug;
        row.PaidPlaces = pool.PaidPlaces;
        row.Tiebreakers = [.. pool.Tiebreakers.Select(tiebreaker => tiebreaker.ToString())];
        row.Games.AddRange(
            pool.Points.Select(game => new PoolGameRow
            {
                GameNumber = game.Key,
                Points = game.Value,
            })
        );
        foreach (var entry in pool.Entries)
        {
            var added = new EntryRow { DisplayName = entry.Name, Slug = entry.Slug };
            added.Picks.AddRange(
                entry.Picks.Select(pick => new PickRow
                {
                    GameNumber = pick.Key,
                    TeamId = pick.Value,
                })
            );
            row.Entries.Add(added);
        }

        await db.SaveChangesAsync(ct);
        group.CurrentPoolId = row.Id;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}

public sealed record StoredPool(string GroupSlug, string GroupName, string SlateSlug, Pool Pool);
