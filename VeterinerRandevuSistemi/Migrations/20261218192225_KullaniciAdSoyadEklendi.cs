using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerRandevuSistemi.Migrations
{
    /// <inheritdoc />
    public partial class KullaniciAdSoyadEklendi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AdSoyad",
                table: "AspNetUsers",
                type: "TEXT",
                maxLength: 120,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AdSoyad",
                table: "AspNetUsers");
        }
    }
}
