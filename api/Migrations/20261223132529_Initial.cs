using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace GameVerse.Api.Migrations;

/// <inheritdoc />
public partial class _20261223132529_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Games",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                Thumbnail = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                ShortDescription = table.Column<string>(type: "text", nullable: true),
                Description = table.Column<string>(type: "text", nullable: true),
                Genre = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                Platform = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                Publisher = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Developer = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                ReleaseDate = table.Column<string>(type: "text", nullable: true),
                Status = table.Column<string>(type: "text", nullable: true),
                GameUrl = table.Column<string>(type: "text", nullable: true),
                ProfileUrl = table.Column<string>(type: "text", nullable: true),
                SyncedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Games", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "SyncStates",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                LastSyncedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                GameCount = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SyncStates", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Games_Genre",
            table: "Games",
            column: "Genre");

        migrationBuilder.CreateIndex(
            name: "IX_Games_Title",
            table: "Games",
            column: "Title");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Games");

        migrationBuilder.DropTable(
            name: "SyncStates");
    }
}
