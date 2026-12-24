using GymHub.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymHub.Migrations
{
    /// <summary>
    /// Each customer can now keep a separate cart per gym, and personal coaches are
    /// stored as cart line items (CartCoaches) instead of a single column on Carts.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261224120000_AddMultiGymCartsAndCartCoaches")]
    public partial class AddMultiGymCartsAndCartCoaches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Carts_CustomerId",
                table: "Carts");

            migrationBuilder.CreateTable(
                name: "CartCoaches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CartId = table.Column<int>(type: "int", nullable: false),
                    CoachId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CartCoaches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CartCoaches_Carts_CartId",
                        column: x => x.CartId,
                        principalTable: "Carts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CartCoaches_Coaches_CoachId",
                        column: x => x.CoachId,
                        principalTable: "Coaches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CartCoaches_CartId",
                table: "CartCoaches",
                column: "CartId");

            migrationBuilder.CreateIndex(
                name: "IX_CartCoaches_CoachId",
                table: "CartCoaches",
                column: "CoachId");

            migrationBuilder.CreateIndex(
                name: "IX_CartCoaches_CartId_CoachId",
                table: "CartCoaches",
                columns: new[] { "CartId", "CoachId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Carts_CustomerId_GymId",
                table: "Carts",
                columns: new[] { "CustomerId", "GymId" },
                unique: true,
                filter: "[GymId] IS NOT NULL");

            // Preserve any coach already sitting in a legacy cart as a removable cart line item.
            migrationBuilder.Sql(@"
INSERT INTO CartCoaches (CartId, CoachId)
SELECT c.Id, c.CoachId
FROM Carts c
WHERE c.CoachId IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM CartCoaches cc WHERE cc.CartId = c.Id AND cc.CoachId = c.CoachId);

UPDATE Carts SET CoachId = NULL, GymId = COALESCE(GymId, (SELECT s.GymId FROM Coaches co INNER JOIN Sections s ON s.Id = co.SectionId WHERE co.Id = Carts.CoachId))
WHERE CoachId IS NOT NULL;");

            // Allow one order to contain multiple personal coaches (each coach is its own cart item).
            migrationBuilder.DropIndex(
                name: "IX_CoachSubscriptions_OrderId",
                table: "CoachSubscriptions");

            migrationBuilder.CreateIndex(
                name: "IX_CoachSubscriptions_OrderId",
                table: "CoachSubscriptions",
                column: "OrderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_CoachSubscriptions_OrderId",
                table: "CoachSubscriptions",
                column: "OrderId",
                unique: true,
                filter: "[OrderId] IS NOT NULL");

            migrationBuilder.DropIndex(
                name: "IX_Carts_CustomerId_GymId",
                table: "Carts");

            migrationBuilder.DropTable(
                name: "CartCoaches");

            migrationBuilder.CreateIndex(
                name: "IX_Carts_CustomerId",
                table: "Carts",
                column: "CustomerId",
                unique: true);
        }
    }
}
