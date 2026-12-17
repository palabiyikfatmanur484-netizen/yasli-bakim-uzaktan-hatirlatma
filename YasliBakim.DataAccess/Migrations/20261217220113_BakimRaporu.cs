using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YasliBakim.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class BakimRaporu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "GorulmeZamani",
                table: "Olaylar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Olay_GorulmeZamani",
                table: "Olaylar",
                sql: "[GorulmeZamani] IS NULL OR [GorulmeZamani] >= [OlusmaZamani]");

            migrationBuilder.CreateIndex(
                name: "IX_Bildirim_Olusturma",
                table: "Bildirimler",
                column: "OlusturmaTarihi");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Olay_GorulmeZamani",
                table: "Olaylar");

            migrationBuilder.DropIndex(
                name: "IX_Bildirim_Olusturma",
                table: "Bildirimler");

            migrationBuilder.DropColumn(
                name: "GorulmeZamani",
                table: "Olaylar");
        }
    }
}
