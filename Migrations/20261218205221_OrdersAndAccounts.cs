using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RPO6_AutoService.Migrations;

/// <inheritdoc />
public partial class _20261218205221_OrdersAndAccounts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // SQLite checks the old Cars table while EF copies WorkOrders into a temporary table.
        // Rebuilding Cars removes this temporary index and adds the permanent alternate key.
        migrationBuilder.Sql("CREATE UNIQUE INDEX IF NOT EXISTS IX_Cars_Upgrade ON Cars(Id, ClientId);");
        migrationBuilder.DropForeignKey(
            name: "FK_Cars_Brands_BrandId",
            table: "Cars");

        migrationBuilder.DropForeignKey(
            name: "FK_Cars_Clients_ClientId",
            table: "Cars");

        migrationBuilder.DropForeignKey(
            name: "FK_WorkOrderParts_Parts_PartId",
            table: "WorkOrderParts");

        migrationBuilder.DropForeignKey(
            name: "FK_WorkOrderParts_WorkOrders_WorkOrderId",
            table: "WorkOrderParts");

        migrationBuilder.DropForeignKey(
            name: "FK_WorkOrders_Cars_CarId",
            table: "WorkOrders");

        migrationBuilder.DropForeignKey(
            name: "FK_WorkOrders_Clients_ClientId",
            table: "WorkOrders");

        migrationBuilder.DropForeignKey(
            name: "FK_WorkOrders_Mechanics_MechanicId",
            table: "WorkOrders");

        migrationBuilder.DropForeignKey(
            name: "FK_WorkOrderServices_ServiceTypes_ServiceTypeId",
            table: "WorkOrderServices");

        migrationBuilder.DropForeignKey(
            name: "FK_WorkOrderServices_WorkOrders_WorkOrderId",
            table: "WorkOrderServices");

        migrationBuilder.DropIndex(
            name: "IX_WorkOrderServices_WorkOrderId",
            table: "WorkOrderServices");

        migrationBuilder.DropIndex(
            name: "IX_WorkOrders_CarId",
            table: "WorkOrders");

        migrationBuilder.DropIndex(
            name: "IX_WorkOrderParts_WorkOrderId",
            table: "WorkOrderParts");

        migrationBuilder.AlterColumn<int>(
            name: "MechanicId",
            table: "WorkOrders",
            type: "INTEGER",
            nullable: true,
            oldClrType: typeof(int),
            oldType: "INTEGER");

        migrationBuilder.AddUniqueConstraint(
            name: "AK_Cars_Id_ClientId",
            table: "Cars",
            columns: new[] { "Id", "ClientId" });

        migrationBuilder.CreateTable(
            name: "Accounts",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Login = table.Column<string>(type: "TEXT", nullable: false),
                PasswordHash = table.Column<string>(type: "TEXT", nullable: false),
                Role = table.Column<string>(type: "TEXT", nullable: false),
                ClientId = table.Column<int>(type: "INTEGER", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Accounts", x => x.Id);
                table.CheckConstraint("CK_Role", "(Role = 'client' AND ClientId IS NOT NULL) OR Role IN ('admin','manager')");
                table.ForeignKey(
                    name: "FK_Accounts_Clients_ClientId",
                    column: x => x.ClientId,
                    principalTable: "Clients",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "CartItems",
            columns: table => new
            {
                AccountId = table.Column<int>(type: "INTEGER", nullable: false),
                PartId = table.Column<int>(type: "INTEGER", nullable: false),
                Quantity = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CartItems", x => new { x.AccountId, x.PartId });
                table.CheckConstraint("CK_CartQty", "Quantity BETWEEN 1 AND 99");
                table.ForeignKey(
                    name: "FK_CartItems_Accounts_AccountId",
                    column: x => x.AccountId,
                    principalTable: "Accounts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CartItems_Parts_PartId",
                    column: x => x.PartId,
                    principalTable: "Parts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_WorkOrderServices_WorkOrderId_ServiceTypeId",
            table: "WorkOrderServices",
            columns: new[] { "WorkOrderId", "ServiceTypeId" },
            unique: true);

        migrationBuilder.AddCheckConstraint(
            name: "CK_ServiceLine",
            table: "WorkOrderServices",
            sql: "Quantity > 0 AND CAST(Price AS REAL) >= 0");

        migrationBuilder.CreateIndex(
            name: "IX_WorkOrders_CarId_ClientId",
            table: "WorkOrders",
            columns: new[] { "CarId", "ClientId" });

        migrationBuilder.AddCheckConstraint(
            name: "CK_Status",
            table: "WorkOrders",
            sql: "Status IN ('new','active','done','cancelled')");

        migrationBuilder.CreateIndex(
            name: "IX_WorkOrderParts_WorkOrderId_PartId",
            table: "WorkOrderParts",
            columns: new[] { "WorkOrderId", "PartId" },
            unique: true);

        migrationBuilder.AddCheckConstraint(
            name: "CK_PartLine",
            table: "WorkOrderParts",
            sql: "Quantity > 0 AND CAST(Price AS REAL) > 0");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Price",
            table: "Parts",
            sql: "CAST(Price AS REAL) > 0");

        migrationBuilder.CreateIndex(
            name: "IX_Accounts_ClientId",
            table: "Accounts",
            column: "ClientId");

        migrationBuilder.CreateIndex(
            name: "IX_Accounts_Login",
            table: "Accounts",
            column: "Login",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_CartItems_PartId",
            table: "CartItems",
            column: "PartId");

        migrationBuilder.AddForeignKey(
            name: "FK_Cars_Brands_BrandId",
            table: "Cars",
            column: "BrandId",
            principalTable: "Brands",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Cars_Clients_ClientId",
            table: "Cars",
            column: "ClientId",
            principalTable: "Clients",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_WorkOrderParts_Parts_PartId",
            table: "WorkOrderParts",
            column: "PartId",
            principalTable: "Parts",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_WorkOrderParts_WorkOrders_WorkOrderId",
            table: "WorkOrderParts",
            column: "WorkOrderId",
            principalTable: "WorkOrders",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_WorkOrders_Cars_CarId_ClientId",
            table: "WorkOrders",
            columns: new[] { "CarId", "ClientId" },
            principalTable: "Cars",
            principalColumns: new[] { "Id", "ClientId" },
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_WorkOrders_Clients_ClientId",
            table: "WorkOrders",
            column: "ClientId",
            principalTable: "Clients",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_WorkOrders_Mechanics_MechanicId",
            table: "WorkOrders",
            column: "MechanicId",
            principalTable: "Mechanics",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_WorkOrderServices_ServiceTypes_ServiceTypeId",
            table: "WorkOrderServices",
            column: "ServiceTypeId",
            principalTable: "ServiceTypes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_WorkOrderServices_WorkOrders_WorkOrderId",
            table: "WorkOrderServices",
            column: "WorkOrderId",
            principalTable: "WorkOrders",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Cars_Brands_BrandId",
            table: "Cars");

        migrationBuilder.DropForeignKey(
            name: "FK_Cars_Clients_ClientId",
            table: "Cars");

        migrationBuilder.DropForeignKey(
            name: "FK_WorkOrderParts_Parts_PartId",
            table: "WorkOrderParts");

        migrationBuilder.DropForeignKey(
            name: "FK_WorkOrderParts_WorkOrders_WorkOrderId",
            table: "WorkOrderParts");

        migrationBuilder.DropForeignKey(
            name: "FK_WorkOrders_Cars_CarId_ClientId",
            table: "WorkOrders");

        migrationBuilder.DropForeignKey(
            name: "FK_WorkOrders_Clients_ClientId",
            table: "WorkOrders");

        migrationBuilder.DropForeignKey(
            name: "FK_WorkOrders_Mechanics_MechanicId",
            table: "WorkOrders");

        migrationBuilder.DropForeignKey(
            name: "FK_WorkOrderServices_ServiceTypes_ServiceTypeId",
            table: "WorkOrderServices");

        migrationBuilder.DropForeignKey(
            name: "FK_WorkOrderServices_WorkOrders_WorkOrderId",
            table: "WorkOrderServices");

        migrationBuilder.DropTable(
            name: "CartItems");

        migrationBuilder.DropTable(
            name: "Accounts");

        migrationBuilder.DropIndex(
            name: "IX_WorkOrderServices_WorkOrderId_ServiceTypeId",
            table: "WorkOrderServices");

        migrationBuilder.DropCheckConstraint(
            name: "CK_ServiceLine",
            table: "WorkOrderServices");

        migrationBuilder.DropIndex(
            name: "IX_WorkOrders_CarId_ClientId",
            table: "WorkOrders");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Status",
            table: "WorkOrders");

        migrationBuilder.DropIndex(
            name: "IX_WorkOrderParts_WorkOrderId_PartId",
            table: "WorkOrderParts");

        migrationBuilder.DropCheckConstraint(
            name: "CK_PartLine",
            table: "WorkOrderParts");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Price",
            table: "Parts");

        migrationBuilder.DropUniqueConstraint(
            name: "AK_Cars_Id_ClientId",
            table: "Cars");

        migrationBuilder.AlterColumn<int>(
            name: "MechanicId",
            table: "WorkOrders",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0,
            oldClrType: typeof(int),
            oldType: "INTEGER",
            oldNullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_WorkOrderServices_WorkOrderId",
            table: "WorkOrderServices",
            column: "WorkOrderId");

        migrationBuilder.CreateIndex(
            name: "IX_WorkOrders_CarId",
            table: "WorkOrders",
            column: "CarId");

        migrationBuilder.CreateIndex(
            name: "IX_WorkOrderParts_WorkOrderId",
            table: "WorkOrderParts",
            column: "WorkOrderId");

        migrationBuilder.AddForeignKey(
            name: "FK_Cars_Brands_BrandId",
            table: "Cars",
            column: "BrandId",
            principalTable: "Brands",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Cars_Clients_ClientId",
            table: "Cars",
            column: "ClientId",
            principalTable: "Clients",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_WorkOrderParts_Parts_PartId",
            table: "WorkOrderParts",
            column: "PartId",
            principalTable: "Parts",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_WorkOrderParts_WorkOrders_WorkOrderId",
            table: "WorkOrderParts",
            column: "WorkOrderId",
            principalTable: "WorkOrders",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_WorkOrders_Cars_CarId",
            table: "WorkOrders",
            column: "CarId",
            principalTable: "Cars",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_WorkOrders_Clients_ClientId",
            table: "WorkOrders",
            column: "ClientId",
            principalTable: "Clients",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_WorkOrders_Mechanics_MechanicId",
            table: "WorkOrders",
            column: "MechanicId",
            principalTable: "Mechanics",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_WorkOrderServices_ServiceTypes_ServiceTypeId",
            table: "WorkOrderServices",
            column: "ServiceTypeId",
            principalTable: "ServiceTypes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_WorkOrderServices_WorkOrders_WorkOrderId",
            table: "WorkOrderServices",
            column: "WorkOrderId",
            principalTable: "WorkOrders",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}
