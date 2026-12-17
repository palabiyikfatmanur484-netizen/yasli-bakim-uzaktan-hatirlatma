using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YasliBakim.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class KonumVeBildirim : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Adres",
                table: "Olaylar",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Boylam",
                table: "Olaylar",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Enlem",
                table: "Olaylar",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "KonumDogrulugu",
                table: "Olaylar",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BildirimKonusu",
                table: "Bakicilar",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Bildirimler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OlayId = table.Column<int>(type: "int", nullable: false),
                    BakiciId = table.Column<int>(type: "int", nullable: true),
                    Kanal = table.Column<int>(type: "int", nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    DenemeSayisi = table.Column<int>(type: "int", nullable: false),
                    SonrakiDenemeZamani = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GonderimZamani = table.Column<DateTime>(type: "datetime2", nullable: true),
                    HariciId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Hata = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bildirimler", x => x.Id);
                    table.CheckConstraint("CK_Bildirim_Deneme", "[DenemeSayisi] >= 0");
                    table.CheckConstraint("CK_Bildirim_Gonderim", "[Durum] <> 2 OR [GonderimZamani] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_Bildirimler_Bakicilar_BakiciId",
                        column: x => x.BakiciId,
                        principalTable: "Bakicilar",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Bildirimler_Olaylar_OlayId",
                        column: x => x.OlayId,
                        principalTable: "Olaylar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Olay_Konum",
                table: "Olaylar",
                sql: "([Enlem] IS NULL AND [Boylam] IS NULL) OR ([Enlem] BETWEEN -90 AND 90 AND [Boylam] BETWEEN -180 AND 180)");

            migrationBuilder.CreateIndex(
                name: "IX_Bildirim_Durum_Sonraki",
                table: "Bildirimler",
                columns: new[] { "Durum", "SonrakiDenemeZamani" });

            migrationBuilder.CreateIndex(
                name: "IX_Bildirimler_BakiciId",
                table: "Bildirimler",
                column: "BakiciId");

            migrationBuilder.CreateIndex(
                name: "IX_Bildirimler_OlayId",
                table: "Bildirimler",
                column: "OlayId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Bildirimler");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Olay_Konum",
                table: "Olaylar");

            migrationBuilder.DropColumn(
                name: "Adres",
                table: "Olaylar");

            migrationBuilder.DropColumn(
                name: "Boylam",
                table: "Olaylar");

            migrationBuilder.DropColumn(
                name: "Enlem",
                table: "Olaylar");

            migrationBuilder.DropColumn(
                name: "KonumDogrulugu",
                table: "Olaylar");

            migrationBuilder.DropColumn(
                name: "BildirimKonusu",
                table: "Bakicilar");
        }
    }
}
