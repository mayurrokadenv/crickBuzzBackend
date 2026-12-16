using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MatchApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRacquetMatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RacquetMatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FixtureId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RacquetMatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RacquetMatches_Fixtures_FixtureId",
                        column: x => x.FixtureId,
                        principalTable: "Fixtures",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RacquetPlayerPoints",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RacquetMatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SetNumber = table.Column<int>(type: "int", nullable: false),
                    Points = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RacquetPlayerPoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RacquetPlayerPoints_RacquetMatches_RacquetMatchId",
                        column: x => x.RacquetMatchId,
                        principalTable: "RacquetMatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RacquetSets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RacquetMatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SetNumber = table.Column<int>(type: "int", nullable: false),
                    TeamA = table.Column<int>(type: "int", nullable: false),
                    TeamB = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RacquetSets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RacquetSets_RacquetMatches_RacquetMatchId",
                        column: x => x.RacquetMatchId,
                        principalTable: "RacquetMatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RacquetMatches_FixtureId",
                table: "RacquetMatches",
                column: "FixtureId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RacquetPlayerPoints_RacquetMatchId_PlayerId_SetNumber",
                table: "RacquetPlayerPoints",
                columns: new[] { "RacquetMatchId", "PlayerId", "SetNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RacquetSets_RacquetMatchId_SetNumber",
                table: "RacquetSets",
                columns: new[] { "RacquetMatchId", "SetNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RacquetPlayerPoints");

            migrationBuilder.DropTable(
                name: "RacquetSets");

            migrationBuilder.DropTable(
                name: "RacquetMatches");
        }
    }
}
