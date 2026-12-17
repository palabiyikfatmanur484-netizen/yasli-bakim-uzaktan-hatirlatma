using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YasliBakim.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class YakinPaneliVeAcilDurum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "BildirimPlanlandi",
                table: "Olaylar",
                type: "bit",
                nullable: false,
                defaultValue: true);   // elle: mevcut (geçmiş) olaylar planlanmış sayılır; yakınlara eski olaylar için toplu bildirim gitmez

            migrationBuilder.AddColumn<DateTime>(
                name: "YukseltmeZamani",
                table: "Olaylar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "YukseltmeMi",
                table: "Bildirimler",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "EnAzBildirimSeviyesi",
                table: "Bakicilar",
                type: "int",
                nullable: false,
                defaultValue: 3);   // elle: mevcut yakınlar için varsayılan "Yüksek" (CK_Bakici_BildirimSeviyesi 0 kabul etmez)

            migrationBuilder.CreateIndex(
                name: "IX_Olay_BildirimPlanlanmamis",
                table: "Olaylar",
                column: "BildirimPlanlandi",
                filter: "[BildirimPlanlandi] = 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Bakici_BildirimSeviyesi",
                table: "Bakicilar",
                sql: "[EnAzBildirimSeviyesi] BETWEEN 1 AND 4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Olay_BildirimPlanlanmamis",
                table: "Olaylar");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Bakici_BildirimSeviyesi",
                table: "Bakicilar");

            migrationBuilder.DropColumn(
                name: "BildirimPlanlandi",
                table: "Olaylar");

            migrationBuilder.DropColumn(
                name: "YukseltmeZamani",
                table: "Olaylar");

            migrationBuilder.DropColumn(
                name: "YukseltmeMi",
                table: "Bildirimler");

            migrationBuilder.DropColumn(
                name: "EnAzBildirimSeviyesi",
                table: "Bakicilar");
        }
    }
}
