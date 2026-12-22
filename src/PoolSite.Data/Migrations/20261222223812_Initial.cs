using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace PoolSite.Data.Migrations;

/// <inheritdoc />
public partial class _20261222223812_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "slate",
            columns: table => new
            {
                slug = table.Column<string>(type: "text", nullable: false),
                name = table.Column<string>(type: "text", nullable: false),
                fetched_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_slate", x => x.slug);
            }
        );

        migrationBuilder.CreateTable(
            name: "game",
            columns: table => new
            {
                slate_slug = table.Column<string>(type: "text", nullable: false),
                number = table.Column<int>(type: "integer", nullable: false),
                round = table.Column<string>(type: "text", nullable: false),
                name = table.Column<string>(type: "text", nullable: false),
                side_a = table.Column<string>(type: "text", nullable: false),
                side_b = table.Column<string>(type: "text", nullable: false),
                espn_event_id = table.Column<string>(type: "text", nullable: false),
                kickoff = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_game", x => new { x.slate_slug, x.number });
                table.ForeignKey(
                    name: "FK_game_slate_slate_slug",
                    column: x => x.slate_slug,
                    principalTable: "slate",
                    principalColumn: "slug",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "result",
            columns: table => new
            {
                slate_slug = table.Column<string>(type: "text", nullable: false),
                game_number = table.Column<int>(type: "integer", nullable: false),
                winner_id = table.Column<string>(type: "text", nullable: true),
                score_a = table.Column<int>(type: "integer", nullable: true),
                score_b = table.Column<int>(type: "integer", nullable: true),
                stored_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_result", x => new { x.slate_slug, x.game_number });
                table.ForeignKey(
                    name: "FK_result_slate_slate_slug",
                    column: x => x.slate_slug,
                    principalTable: "slate",
                    principalColumn: "slug",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "team",
            columns: table => new
            {
                slate_slug = table.Column<string>(type: "text", nullable: false),
                id = table.Column<string>(type: "text", nullable: false),
                name = table.Column<string>(type: "text", nullable: false),
                short_name = table.Column<string>(type: "text", nullable: false),
                espn_team_id = table.Column<string>(type: "text", nullable: false),
                seed = table.Column<int>(type: "integer", nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_team", x => new { x.slate_slug, x.id });
                table.ForeignKey(
                    name: "FK_team_slate_slate_slug",
                    column: x => x.slate_slug,
                    principalTable: "slate",
                    principalColumn: "slug",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "entry",
            columns: table => new
            {
                id = table
                    .Column<int>(type: "integer", nullable: false)
                    .Annotation(
                        "Npgsql:ValueGenerationStrategy",
                        NpgsqlValueGenerationStrategy.IdentityByDefaultColumn
                    ),
                pool_id = table.Column<int>(type: "integer", nullable: false),
                display_name = table.Column<string>(type: "text", nullable: false),
                slug = table.Column<string>(type: "text", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_entry", x => x.id);
            }
        );

        migrationBuilder.CreateTable(
            name: "pick",
            columns: table => new
            {
                entry_id = table.Column<int>(type: "integer", nullable: false),
                game_number = table.Column<int>(type: "integer", nullable: false),
                team_id = table.Column<string>(type: "text", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_pick", x => new { x.entry_id, x.game_number });
                table.ForeignKey(
                    name: "FK_pick_entry_entry_id",
                    column: x => x.entry_id,
                    principalTable: "entry",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "group",
            columns: table => new
            {
                slug = table.Column<string>(type: "text", nullable: false),
                name = table.Column<string>(type: "text", nullable: false),
                current_pool_id = table.Column<int>(type: "integer", nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_group", x => x.slug);
            }
        );

        migrationBuilder.CreateTable(
            name: "pool",
            columns: table => new
            {
                id = table
                    .Column<int>(type: "integer", nullable: false)
                    .Annotation(
                        "Npgsql:ValueGenerationStrategy",
                        NpgsqlValueGenerationStrategy.IdentityByDefaultColumn
                    ),
                group_slug = table.Column<string>(type: "text", nullable: false),
                slug = table.Column<string>(type: "text", nullable: false),
                name = table.Column<string>(type: "text", nullable: false),
                slate_slug = table.Column<string>(type: "text", nullable: false),
                format = table.Column<string>(type: "text", nullable: false),
                paid_places = table.Column<int>(type: "integer", nullable: false),
                tiebreakers = table.Column<string[]>(type: "text[]", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_pool", x => x.id);
                table.ForeignKey(
                    name: "FK_pool_group_group_slug",
                    column: x => x.group_slug,
                    principalTable: "group",
                    principalColumn: "slug",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "FK_pool_slate_slate_slug",
                    column: x => x.slate_slug,
                    principalTable: "slate",
                    principalColumn: "slug",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "pool_game",
            columns: table => new
            {
                pool_id = table.Column<int>(type: "integer", nullable: false),
                game_number = table.Column<int>(type: "integer", nullable: false),
                points = table.Column<int>(type: "integer", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_pool_game", x => new { x.pool_id, x.game_number });
                table.ForeignKey(
                    name: "FK_pool_game_pool_pool_id",
                    column: x => x.pool_id,
                    principalTable: "pool",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateIndex(
            name: "IX_entry_pool_id_slug",
            table: "entry",
            columns: new[] { "pool_id", "slug" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "IX_group_current_pool_id",
            table: "group",
            column: "current_pool_id"
        );

        migrationBuilder.CreateIndex(
            name: "IX_pool_group_slug_slug",
            table: "pool",
            columns: new[] { "group_slug", "slug" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "IX_pool_slate_slug",
            table: "pool",
            column: "slate_slug"
        );

        migrationBuilder.AddForeignKey(
            name: "FK_entry_pool_pool_id",
            table: "entry",
            column: "pool_id",
            principalTable: "pool",
            principalColumn: "id",
            onDelete: ReferentialAction.Cascade
        );

        migrationBuilder.AddForeignKey(
            name: "FK_group_pool_current_pool_id",
            table: "group",
            column: "current_pool_id",
            principalTable: "pool",
            principalColumn: "id",
            onDelete: ReferentialAction.SetNull
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_group_pool_current_pool_id", table: "group");

        migrationBuilder.DropTable(name: "game");

        migrationBuilder.DropTable(name: "pick");

        migrationBuilder.DropTable(name: "pool_game");

        migrationBuilder.DropTable(name: "result");

        migrationBuilder.DropTable(name: "team");

        migrationBuilder.DropTable(name: "entry");

        migrationBuilder.DropTable(name: "pool");

        migrationBuilder.DropTable(name: "group");

        migrationBuilder.DropTable(name: "slate");
    }
}
