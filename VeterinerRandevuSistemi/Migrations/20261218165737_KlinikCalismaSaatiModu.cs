using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerRandevuSistemi.Migrations
{
    /// <inheritdoc />
    public partial class KlinikCalismaSaatiModu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CalismaSaatiModu",
                table: "Klinikler",
                type: "TEXT",
                maxLength: 30,
                nullable: false,
                defaultValue: "Standart");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CalismaSaatiModu",
                table: "Klinikler");
        }
    }
}
