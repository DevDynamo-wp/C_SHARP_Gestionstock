using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionProduits.Migrations
{
    /// <inheritdoc />
    public partial class AjoutSeuilAlerte : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AlerteEnvoyee",
                table: "Produits",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "SeuilAlerte",
                table: "Produits",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AlerteEnvoyee",
                table: "Produits");

            migrationBuilder.DropColumn(
                name: "SeuilAlerte",
                table: "Produits");
        }
    }
}
