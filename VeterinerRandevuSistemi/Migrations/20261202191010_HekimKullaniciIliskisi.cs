using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerRandevuSistemi.Migrations
{
    /// <inheritdoc />
    public partial class HekimKullaniciIliskisi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "KullaniciId",
                table: "VeterinerHekimler",
                type: "TEXT",
                maxLength: 450,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerHekimler_KullaniciId",
                table: "VeterinerHekimler",
                column: "KullaniciId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_VeterinerHekimler_KullaniciId",
                table: "VeterinerHekimler");

            migrationBuilder.DropColumn(
                name: "KullaniciId",
                table: "VeterinerHekimler");
        }
    }
}
