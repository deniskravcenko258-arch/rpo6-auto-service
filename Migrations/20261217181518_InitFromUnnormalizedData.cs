using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RPO6_AutoService.Migrations;

/// <inheritdoc />
public partial class _20261217181518_InitFromUnnormalizedData : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Brands",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Brands", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ClientOrdersFlat",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ClientFio = table.Column<string>(type: "TEXT", nullable: false),
                ClientPhone = table.Column<string>(type: "TEXT", nullable: false),
                CarBrand = table.Column<string>(type: "TEXT", nullable: false),
                CarModel = table.Column<string>(type: "TEXT", nullable: false),
                CarPlate = table.Column<string>(type: "TEXT", nullable: false),
                CarYear = table.Column<int>(type: "INTEGER", nullable: false),
                MechanicFio = table.Column<string>(type: "TEXT", nullable: false),
                MechanicSpecialty = table.Column<string>(type: "TEXT", nullable: false),
                ServiceName = table.Column<string>(type: "TEXT", nullable: false),
                ServicePrice = table.Column<decimal>(type: "TEXT", nullable: false),
                OrderDate = table.Column<string>(type: "TEXT", nullable: false),
                PartName = table.Column<string>(type: "TEXT", nullable: false),
                PartPrice = table.Column<decimal>(type: "TEXT", nullable: false),
                PartQty = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ClientOrdersFlat", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Clients",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                FullName = table.Column<string>(type: "TEXT", nullable: false),
                Phone = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Clients", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Mechanics",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                FullName = table.Column<string>(type: "TEXT", nullable: false),
                Specialty = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Mechanics", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Parts",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                Price = table.Column<decimal>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Parts", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ServiceTypes",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                BasePrice = table.Column<decimal>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ServiceTypes", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Cars",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ClientId = table.Column<int>(type: "INTEGER", nullable: false),
                BrandId = table.Column<int>(type: "INTEGER", nullable: false),
                Model = table.Column<string>(type: "TEXT", nullable: false),
                PlateNumber = table.Column<string>(type: "TEXT", nullable: false),
                Year = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Cars", x => x.Id);
                table.ForeignKey(
                    name: "FK_Cars_Brands_BrandId",
                    column: x => x.BrandId,
                    principalTable: "Brands",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Cars_Clients_ClientId",
                    column: x => x.ClientId,
                    principalTable: "Clients",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "WorkOrders",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ClientId = table.Column<int>(type: "INTEGER", nullable: false),
                CarId = table.Column<int>(type: "INTEGER", nullable: false),
                MechanicId = table.Column<int>(type: "INTEGER", nullable: false),
                OrderDate = table.Column<string>(type: "TEXT", nullable: false),
                Status = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WorkOrders", x => x.Id);
                table.ForeignKey(
                    name: "FK_WorkOrders_Cars_CarId",
                    column: x => x.CarId,
                    principalTable: "Cars",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_WorkOrders_Clients_ClientId",
                    column: x => x.ClientId,
                    principalTable: "Clients",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_WorkOrders_Mechanics_MechanicId",
                    column: x => x.MechanicId,
                    principalTable: "Mechanics",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "WorkOrderParts",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                WorkOrderId = table.Column<int>(type: "INTEGER", nullable: false),
                PartId = table.Column<int>(type: "INTEGER", nullable: false),
                Price = table.Column<decimal>(type: "TEXT", nullable: false),
                Quantity = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WorkOrderParts", x => x.Id);
                table.ForeignKey(
                    name: "FK_WorkOrderParts_Parts_PartId",
                    column: x => x.PartId,
                    principalTable: "Parts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_WorkOrderParts_WorkOrders_WorkOrderId",
                    column: x => x.WorkOrderId,
                    principalTable: "WorkOrders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "WorkOrderServices",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                WorkOrderId = table.Column<int>(type: "INTEGER", nullable: false),
                ServiceTypeId = table.Column<int>(type: "INTEGER", nullable: false),
                Price = table.Column<decimal>(type: "TEXT", nullable: false),
                Quantity = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WorkOrderServices", x => x.Id);
                table.ForeignKey(
                    name: "FK_WorkOrderServices_ServiceTypes_ServiceTypeId",
                    column: x => x.ServiceTypeId,
                    principalTable: "ServiceTypes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_WorkOrderServices_WorkOrders_WorkOrderId",
                    column: x => x.WorkOrderId,
                    principalTable: "WorkOrders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Brands_Name",
            table: "Brands",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Cars_BrandId",
            table: "Cars",
            column: "BrandId");

        migrationBuilder.CreateIndex(
            name: "IX_Cars_ClientId",
            table: "Cars",
            column: "ClientId");

        migrationBuilder.CreateIndex(
            name: "IX_Cars_PlateNumber",
            table: "Cars",
            column: "PlateNumber",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Clients_Phone",
            table: "Clients",
            column: "Phone",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Mechanics_FullName",
            table: "Mechanics",
            column: "FullName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Parts_Name",
            table: "Parts",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ServiceTypes_Name",
            table: "ServiceTypes",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_WorkOrderParts_PartId",
            table: "WorkOrderParts",
            column: "PartId");

        migrationBuilder.CreateIndex(
            name: "IX_WorkOrderParts_WorkOrderId",
            table: "WorkOrderParts",
            column: "WorkOrderId");

        migrationBuilder.CreateIndex(
            name: "IX_WorkOrders_CarId",
            table: "WorkOrders",
            column: "CarId");

        migrationBuilder.CreateIndex(
            name: "IX_WorkOrders_ClientId",
            table: "WorkOrders",
            column: "ClientId");

        migrationBuilder.CreateIndex(
            name: "IX_WorkOrders_MechanicId",
            table: "WorkOrders",
            column: "MechanicId");

        migrationBuilder.CreateIndex(
            name: "IX_WorkOrderServices_ServiceTypeId",
            table: "WorkOrderServices",
            column: "ServiceTypeId");

        migrationBuilder.CreateIndex(
            name: "IX_WorkOrderServices_WorkOrderId",
            table: "WorkOrderServices",
            column: "WorkOrderId");

    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ClientOrdersFlat");

        migrationBuilder.DropTable(
            name: "WorkOrderParts");

        migrationBuilder.DropTable(
            name: "WorkOrderServices");

        migrationBuilder.DropTable(
            name: "Parts");

        migrationBuilder.DropTable(
            name: "ServiceTypes");

        migrationBuilder.DropTable(
            name: "WorkOrders");

        migrationBuilder.DropTable(
            name: "Cars");

        migrationBuilder.DropTable(
            name: "Mechanics");

        migrationBuilder.DropTable(
            name: "Brands");

        migrationBuilder.DropTable(
            name: "Clients");
    }
}
