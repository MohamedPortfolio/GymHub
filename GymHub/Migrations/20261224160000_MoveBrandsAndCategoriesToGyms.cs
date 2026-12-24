using GymHub.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymHub.Migrations
{
    /// <summary>
    /// Store categories and brands become owned by each gym (managed from GymAdmin)
    /// instead of being global SuperAdmin lists. Existing global rows are copied to
    /// every gym and each product is re-pointed at its own gym's copy before the
    /// global rows are removed.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261224160000_MoveBrandsAndCategoriesToGyms")]
    public partial class MoveBrandsAndCategoriesToGyms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GymId",
                table: "Brands",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GymId",
                table: "Categories",
                type: "int",
                nullable: true);

            // Give every gym its own copy of the existing global brands/categories,
            // remap existing products to the copies of their own gym, then remove the
            // old global rows.
            migrationBuilder.Sql(@"
INSERT INTO [Brands] ([Name], [Status], [MainImage], [GymId])
SELECT b.[Name], b.[Status], b.[MainImage], g.[Id]
FROM [Brands] b CROSS JOIN [Gyms] g
WHERE b.[GymId] IS NULL;

INSERT INTO [Categories] ([Title], [Status], [GymId])
SELECT c.[Title], c.[Status], g.[Id]
FROM [Categories] c CROSS JOIN [Gyms] g
WHERE c.[GymId] IS NULL;

UPDATE p
SET p.[BrandId] = nb.[Id]
FROM [Products] p
INNER JOIN [Brands] ob ON ob.[Id] = p.[BrandId]
INNER JOIN [Brands] nb ON nb.[GymId] = p.[GymId] AND nb.[Name] = ob.[Name]
WHERE ob.[GymId] IS NULL;

UPDATE p
SET p.[CategoryId] = nc.[Id]
FROM [Products] p
INNER JOIN [Categories] oc ON oc.[Id] = p.[CategoryId]
INNER JOIN [Categories] nc ON nc.[GymId] = p.[GymId] AND nc.[Title] = oc.[Title]
WHERE oc.[GymId] IS NULL;

DELETE FROM [Brands] WHERE [GymId] IS NULL;
DELETE FROM [Categories] WHERE [GymId] IS NULL;
");

            migrationBuilder.AlterColumn<int>(
                name: "GymId",
                table: "Brands",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "GymId",
                table: "Categories",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Brands_GymId",
                table: "Brands",
                column: "GymId");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_GymId",
                table: "Categories",
                column: "GymId");

            migrationBuilder.AddForeignKey(
                name: "FK_Brands_Gyms_GymId",
                table: "Brands",
                column: "GymId",
                principalTable: "Gyms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Categories_Gyms_GymId",
                table: "Categories",
                column: "GymId",
                principalTable: "Gyms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Brands_Gyms_GymId",
                table: "Brands");

            migrationBuilder.DropForeignKey(
                name: "FK_Categories_Gyms_GymId",
                table: "Categories");

            migrationBuilder.DropIndex(
                name: "IX_Brands_GymId",
                table: "Brands");

            migrationBuilder.DropIndex(
                name: "IX_Categories_GymId",
                table: "Categories");

            migrationBuilder.AlterColumn<int>(
                name: "GymId",
                table: "Brands",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "GymId",
                table: "Categories",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            // Collapse per-gym rows back into one global row per distinct name/title.
            migrationBuilder.Sql(@"
INSERT INTO [Brands] ([Name], [Status], [MainImage], [GymId])
SELECT b.[Name], MAX(CAST(b.[Status] AS int)), MIN(b.[MainImage]), NULL
FROM [Brands] b
GROUP BY b.[Name];

UPDATE p
SET p.[BrandId] = gb.[Id]
FROM [Products] p
INNER JOIN [Brands] nb ON nb.[Id] = p.[BrandId]
INNER JOIN [Brands] gb ON gb.[GymId] IS NULL AND gb.[Name] = nb.[Name];

DELETE FROM [Brands] WHERE [GymId] IS NOT NULL;

INSERT INTO [Categories] ([Title], [Status], [GymId])
SELECT c.[Title], MAX(CAST(c.[Status] AS int)), NULL
FROM [Categories] c
GROUP BY c.[Title];

UPDATE p
SET p.[CategoryId] = gc.[Id]
FROM [Products] p
INNER JOIN [Categories] nc ON nc.[Id] = p.[CategoryId]
INNER JOIN [Categories] gc ON gc.[GymId] IS NULL AND gc.[Title] = nc.[Title];

DELETE FROM [Categories] WHERE [GymId] IS NOT NULL;
");
        }
    }
}
