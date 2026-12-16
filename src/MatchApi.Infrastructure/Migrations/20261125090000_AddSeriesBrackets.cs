using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MatchApi.Infrastructure.Migrations;

public partial class AddSeriesBrackets : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "BracketRound", table: "Fixtures", type: "int", nullable: true);
        migrationBuilder.AddColumn<string>(name: "BracketJson", table: "Series", type: "nvarchar(max)", nullable: true);
        migrationBuilder.AddColumn<Guid>(name: "BracketRevision", table: "Series", type: "uniqueidentifier", nullable: true);
        migrationBuilder.AddColumn<DateOnly>(name: "EndDate", table: "Series", type: "date", nullable: true);
        migrationBuilder.AddColumn<string>(name: "Format", table: "Series", type: "nvarchar(max)", nullable: true);
        migrationBuilder.AddColumn<DateOnly>(name: "StartDate", table: "Series", type: "date", nullable: true);
        migrationBuilder.AddColumn<string>(name: "Venue", table: "Series", type: "nvarchar(max)", nullable: true);
        migrationBuilder.AddColumn<string>(name: "Format", table: "Teams", type: "nvarchar(max)", nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "BracketRound", table: "Fixtures");
        migrationBuilder.DropColumn(name: "BracketJson", table: "Series");
        migrationBuilder.DropColumn(name: "BracketRevision", table: "Series");
        migrationBuilder.DropColumn(name: "EndDate", table: "Series");
        migrationBuilder.DropColumn(name: "Format", table: "Series");
        migrationBuilder.DropColumn(name: "StartDate", table: "Series");
        migrationBuilder.DropColumn(name: "Venue", table: "Series");
        migrationBuilder.DropColumn(name: "Format", table: "Teams");
    }
}