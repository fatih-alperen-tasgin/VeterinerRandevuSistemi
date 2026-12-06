using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerRandevuSistemi.Migrations
{
    /// <inheritdoc />
    public partial class RandevuDegisiklikTalebi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DegisiklikTalepAciklamasi",
                table: "Randevular",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DegisiklikTalepDurumu",
                table: "Randevular",
                type: "TEXT",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TalepEdilenBaslangicZamani",
                table: "Randevular",
                type: "datetime",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TalepEdilenHizmetId",
                table: "Randevular",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TalepEdilenVeterinerHekimId",
                table: "Randevular",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_DegisiklikTalepDurumu",
                table: "Randevular",
                column: "DegisiklikTalepDurumu");

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_TalepEdilenHizmetId",
                table: "Randevular",
                column: "TalepEdilenHizmetId");

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_TalepEdilenVeterinerHekimId",
                table: "Randevular",
                column: "TalepEdilenVeterinerHekimId");

            migrationBuilder.AddForeignKey(
                name: "FK_Randevular_Hizmetler_TalepEdilenHizmetId",
                table: "Randevular",
                column: "TalepEdilenHizmetId",
                principalTable: "Hizmetler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Randevular_VeterinerHekimler_TalepEdilenVeterinerHekimId",
                table: "Randevular",
                column: "TalepEdilenVeterinerHekimId",
                principalTable: "VeterinerHekimler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Randevular_Hizmetler_TalepEdilenHizmetId",
                table: "Randevular");

            migrationBuilder.DropForeignKey(
                name: "FK_Randevular_VeterinerHekimler_TalepEdilenVeterinerHekimId",
                table: "Randevular");

            migrationBuilder.DropIndex(
                name: "IX_Randevular_DegisiklikTalepDurumu",
                table: "Randevular");

            migrationBuilder.DropIndex(
                name: "IX_Randevular_TalepEdilenHizmetId",
                table: "Randevular");

            migrationBuilder.DropIndex(
                name: "IX_Randevular_TalepEdilenVeterinerHekimId",
                table: "Randevular");

            migrationBuilder.DropColumn(
                name: "DegisiklikTalepAciklamasi",
                table: "Randevular");

            migrationBuilder.DropColumn(
                name: "DegisiklikTalepDurumu",
                table: "Randevular");

            migrationBuilder.DropColumn(
                name: "TalepEdilenBaslangicZamani",
                table: "Randevular");

            migrationBuilder.DropColumn(
                name: "TalepEdilenHizmetId",
                table: "Randevular");

            migrationBuilder.DropColumn(
                name: "TalepEdilenVeterinerHekimId",
                table: "Randevular");
        }
    }
}
