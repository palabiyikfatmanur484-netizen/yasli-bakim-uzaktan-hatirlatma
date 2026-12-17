using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YasliBakim.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AktiviteAnalizi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AktiviteAnalizleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    YasliId = table.Column<int>(type: "int", nullable: false),
                    AnalizZamani = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DonemBaslangic = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DonemBitis = table.Column<DateTime>(type: "datetime2", nullable: false),
                    KuralDuzeyi = table.Column<int>(type: "int", nullable: false),
                    YapayZekaDuzeyi = table.Column<int>(type: "int", nullable: true),
                    SonucDuzeyi = table.Column<int>(type: "int", nullable: false),
                    Kaynak = table.Column<int>(type: "int", nullable: false),
                    Gerekceler = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Oneri = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OzetJson = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    YapayZekaYaniti = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Hata = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Model = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    OlayId = table.Column<int>(type: "int", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AktiviteAnalizleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AktiviteAnalizleri_Olaylar_OlayId",
                        column: x => x.OlayId,
                        principalTable: "Olaylar",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AktiviteAnalizleri_Yaslilar_YasliId",
                        column: x => x.YasliId,
                        principalTable: "Yaslilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AktiviteAnalizi_Yasli_Zaman",
                table: "AktiviteAnalizleri",
                columns: new[] { "YasliId", "AnalizZamani" });

            migrationBuilder.CreateIndex(
                name: "IX_AktiviteAnalizleri_OlayId",
                table: "AktiviteAnalizleri",
                column: "OlayId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AktiviteAnalizleri");
        }
    }
}
