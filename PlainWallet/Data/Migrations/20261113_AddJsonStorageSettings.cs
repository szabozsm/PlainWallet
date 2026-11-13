using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PlainWallet.Models;

#nullable disable

namespace PlainWallet.Data.Migrations;

[DbContext(typeof(CardDbContext))]
[Migration("20261113_AddJsonStorageSettings")]
public partial class AddJsonStorageSettings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: nameof(Settings.UseJsonStorage),
            table: "Settings",
            type: "INTEGER",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: nameof(Settings.JsonStorageApiKey),
            table: "Settings",
            type: "TEXT",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "JsonStorageUri",
            table: "Settings",
            type: "TEXT",
            nullable: false,
            defaultValue: "");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: nameof(Settings.UseJsonStorage),
            table: "Settings");

        migrationBuilder.DropColumn(
            name: nameof(Settings.JsonStorageApiKey),
            table: "Settings");

        migrationBuilder.DropColumn(
            name: "JsonStorageUri",
            table: "Settings");
    }
}
