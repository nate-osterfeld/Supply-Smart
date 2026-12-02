using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SupplySmart.Integrations.Migrations
{
    /// <inheritdoc />
    public partial class EnforceSnapshotClinicOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InventorySnapshots_Containers_ContainerIdAtSnapshot",
                table: "InventorySnapshots");

            migrationBuilder.DropForeignKey(
                name: "FK_InventorySnapshots_InventoryItems_InventoryItemId",
                table: "InventorySnapshots");

            migrationBuilder.DropIndex(
                name: "IX_InventoryItems_OrganizationId",
                table: "InventoryItems");

            migrationBuilder.DropIndex(
                name: "IX_Containers_OrganizationId",
                table: "Containers");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_InventoryItems_OrganizationId_Id",
                table: "InventoryItems",
                columns: new[] { "OrganizationId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Containers_OrganizationId_Id",
                table: "Containers",
                columns: new[] { "OrganizationId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_InventorySnapshots_OrganizationId_ContainerIdAtSnapshot",
                table: "InventorySnapshots",
                columns: new[] { "OrganizationId", "ContainerIdAtSnapshot" });

            migrationBuilder.AddForeignKey(
                name: "FK_InventorySnapshots_Containers_OrganizationId_ContainerIdAtSnapshot",
                table: "InventorySnapshots",
                columns: new[] { "OrganizationId", "ContainerIdAtSnapshot" },
                principalTable: "Containers",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InventorySnapshots_InventoryItems_OrganizationId_InventoryItemId",
                table: "InventorySnapshots",
                columns: new[] { "OrganizationId", "InventoryItemId" },
                principalTable: "InventoryItems",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InventorySnapshots_Containers_OrganizationId_ContainerIdAtSnapshot",
                table: "InventorySnapshots");

            migrationBuilder.DropForeignKey(
                name: "FK_InventorySnapshots_InventoryItems_OrganizationId_InventoryItemId",
                table: "InventorySnapshots");

            migrationBuilder.DropIndex(
                name: "IX_InventorySnapshots_OrganizationId_ContainerIdAtSnapshot",
                table: "InventorySnapshots");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_InventoryItems_OrganizationId_Id",
                table: "InventoryItems");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Containers_OrganizationId_Id",
                table: "Containers");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryItems_OrganizationId",
                table: "InventoryItems",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_Containers_OrganizationId",
                table: "Containers",
                column: "OrganizationId");

            migrationBuilder.AddForeignKey(
                name: "FK_InventorySnapshots_Containers_ContainerIdAtSnapshot",
                table: "InventorySnapshots",
                column: "ContainerIdAtSnapshot",
                principalTable: "Containers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InventorySnapshots_InventoryItems_InventoryItemId",
                table: "InventorySnapshots",
                column: "InventoryItemId",
                principalTable: "InventoryItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
