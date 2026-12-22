using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PoolSite.Data;

public sealed class PoolDb(DbContextOptions<PoolDb> options) : DbContext(options)
{
    public DbSet<GroupRow> Groups => Set<GroupRow>();
    public DbSet<PoolRow> Pools => Set<PoolRow>();
    public DbSet<SlateRow> Slates => Set<SlateRow>();
    public DbSet<GameRow> Games => Set<GameRow>();
    public DbSet<ResultRow> Results => Set<ResultRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GroupRow>(group =>
        {
            group.ToTable("group").HasKey(row => row.Slug);
            group
                .HasOne(row => row.CurrentPool)
                .WithMany()
                .HasForeignKey(row => row.CurrentPoolId)
                .OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<PoolRow>(pool =>
        {
            pool.ToTable("pool").HasIndex(row => new { row.GroupSlug, row.Slug }).IsUnique();
            pool.HasOne(row => row.Group).WithMany().HasForeignKey(row => row.GroupSlug);
            pool.HasOne<SlateRow>().WithMany().HasForeignKey(row => row.SlateSlug);
            pool.HasMany(row => row.Games).WithOne().HasForeignKey(row => row.PoolId);
            pool.HasMany(row => row.Entries).WithOne().HasForeignKey(row => row.PoolId);
        });
        modelBuilder
            .Entity<PoolGameRow>()
            .ToTable("pool_game")
            .HasKey(row => new { row.PoolId, row.GameNumber });
        modelBuilder.Entity<EntryRow>(entry =>
        {
            entry.ToTable("entry").HasIndex(row => new { row.PoolId, row.Slug }).IsUnique();
            entry.HasMany(row => row.Picks).WithOne().HasForeignKey(row => row.EntryId);
        });
        modelBuilder
            .Entity<PickRow>()
            .ToTable("pick")
            .HasKey(row => new { row.EntryId, row.GameNumber });
        modelBuilder.Entity<SlateRow>(slate =>
        {
            slate.ToTable("slate").HasKey(row => row.Slug);
            slate.HasMany(row => row.Teams).WithOne().HasForeignKey(row => row.SlateSlug);
            slate.HasMany(row => row.Games).WithOne().HasForeignKey(row => row.SlateSlug);
            slate.HasMany(row => row.Results).WithOne().HasForeignKey(row => row.SlateSlug);
        });
        modelBuilder.Entity<TeamRow>().ToTable("team").HasKey(row => new { row.SlateSlug, row.Id });
        modelBuilder
            .Entity<GameRow>()
            .ToTable("game")
            .HasKey(row => new { row.SlateSlug, row.Number });
        modelBuilder
            .Entity<ResultRow>()
            .ToTable("result")
            .HasKey(row => new { row.SlateSlug, row.GameNumber });

        // snake_case, so a row can be read and fixed in SQL without quoting every column.
        foreach (
            var property in modelBuilder
                .Model.GetEntityTypes()
                .SelectMany(type => type.GetProperties())
        )
            property.SetColumnName(JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Name));
    }
}

/// <summary>Builds the context for <c>dotnet ef</c>, which writes migrations without connecting.</summary>
internal sealed class PoolDbDesignTimeFactory : IDesignTimeDbContextFactory<PoolDb>
{
    public PoolDb CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PoolDb>().UseNpgsql().Options);
}
