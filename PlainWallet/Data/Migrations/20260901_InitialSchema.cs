using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlainWallet.Data.Migrations;

[DbContext(typeof(CardDbContext))]
[Migration("20260901_InitialSchema")]
public partial class InitialSchema : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE IF NOT EXISTS "Cards" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_Cards" PRIMARY KEY,
                "BackgroundColor" TEXT NOT NULL,
                "LogoKind" INTEGER NOT NULL,
                "BarcodeTypeValue" INTEGER NOT NULL,
                "CardNumber" TEXT NOT NULL,
                "LogoData" BLOB,
                "LogoUri" TEXT,
                "LogoUrl" TEXT,
                "Name" TEXT NOT NULL,
                "Notes" TEXT NOT NULL,
                "LastChanged" TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS "Settings" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Settings" PRIMARY KEY AUTOINCREMENT,
                "DummyProperty" TEXT NOT NULL,
                "UseExtendsClass" INTEGER NOT NULL,
                "TwoColumnMode" INTEGER NOT NULL,
                "BucketId" TEXT NOT NULL,
                "Apikey" TEXT NOT NULL,
                "SecurityKey" TEXT NOT NULL
            );
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Cards");
        migrationBuilder.DropTable(name: "Settings");
    }
}
