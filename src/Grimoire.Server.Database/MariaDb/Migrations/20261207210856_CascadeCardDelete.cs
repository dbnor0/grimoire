using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Grimoire.Server.Database.MariaDb.Migrations
{
    /// <inheritdoc />
    public partial class CascadeCardDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_collection_cards_cards_CardId",
                table: "collection_cards");

            migrationBuilder.AddForeignKey(
                name: "FK_collection_cards_cards_CardId",
                table: "collection_cards",
                column: "CardId",
                principalTable: "cards",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_collection_cards_cards_CardId",
                table: "collection_cards");

            migrationBuilder.AddForeignKey(
                name: "FK_collection_cards_cards_CardId",
                table: "collection_cards",
                column: "CardId",
                principalTable: "cards",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
