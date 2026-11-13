using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PlainWallet.Models;

#nullable disable

namespace PlainWallet.Data.Migrations;

[DbContext(typeof(CardDbContext))]
[Migration("20261113_SplitJsonStorageSettings")]
public partial class SplitJsonStorageSettings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: nameof(Settings.JsonStorageUserId),
            table: "Settings",
            type: "TEXT",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: nameof(Settings.JsonStorageItemId),
            table: "Settings",
            type: "TEXT",
            nullable: false,
            defaultValue: "");

        migrationBuilder.Sql("""
            UPDATE Settings
            SET JsonStorageUserId = substr(
                    substr(JsonStorageUri, instr(JsonStorageUri, 'json/') + 5),
                    1,
                    instr(substr(JsonStorageUri, instr(JsonStorageUri, 'json/') + 5), '/') - 1
                ),
                JsonStorageItemId = substr(
                    substr(JsonStorageUri, instr(JsonStorageUri, 'json/') + 5),
                    instr(substr(JsonStorageUri, instr(JsonStorageUri, 'json/') + 5), '/') + 1
                )
            WHERE instr(JsonStorageUri, 'json/') > 0
              AND instr(substr(JsonStorageUri, instr(JsonStorageUri, 'json/') + 5), '/') > 0;
            """);

    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE Settings
            SET JsonStorageUri = 'https://api.jsonstorage.net/v1/json/' ||
                                 JsonStorageUserId || '/' || JsonStorageItemId
            WHERE JsonStorageUserId <> '' AND JsonStorageItemId <> '';
            """);
    }
}
