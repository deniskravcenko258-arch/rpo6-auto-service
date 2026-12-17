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

        // Перенос ненормализованных данных заказчика в нормализованные таблицы.
        migrationBuilder.Sql(@"
            INSERT INTO Clients (Id, FullName, Phone) VALUES
                (1, 'Кравченко Денис Андреевич', '+79161234567'),
                (2, 'Смирнова Анна Сергеевна', '+79167654321'),
                (3, 'Кузнецов Валерий Александрович', '+79165551234'),
                (4, 'Новиков Кирилл Валерьевич', '+79163332211');
            INSERT INTO Brands (Id, Name) VALUES
                (1, 'Toyota'), (2, 'Kia'), (3, 'BMW'), (4, 'Hyundai');
            INSERT INTO Mechanics (Id, FullName, Specialty) VALUES
                (1, 'Иванов Иван Иванович', 'двигатель'),
                (2, 'Петров Пётр Петрович', 'электрика'),
                (3, 'Сидоров Сидор Сидорович', 'ходовая часть');
            INSERT INTO Cars (Id, ClientId, BrandId, Model, PlateNumber, Year) VALUES
                (1, 1, 1, 'Camry', 'А123ВС777', 2018),
                (2, 2, 2, 'Rio', 'В234ОП199', 2020),
                (3, 3, 3, 'X5', 'С345КР750', 2017),
                (4, 4, 4, 'Solaris', 'Д456УК123', 2019);
            INSERT INTO ServiceTypes (Id, Name, BasePrice) VALUES
                (1, 'замена масла', 3200), (2, 'диагностика двигателя', 2000),
                (3, 'замена аккумулятора', 1800), (4, 'замена тормозных колодок', 4200);
            INSERT INTO Parts (Id, Name, Price) VALUES
                (1, 'Масло моторное 5W-30', 1200), (2, 'Свеча зажигания', 900),
                (3, 'Аккумулятор 60Ah', 6500), (4, 'Колодки передние', 3800);
            INSERT INTO WorkOrders (Id, ClientId, CarId, MechanicId, OrderDate, Status) VALUES
                (1, 1, 1, 1, '2026-03-12', 'done'),
                (2, 2, 2, 2, '2026-03-15', 'done'),
                (3, 3, 3, 3, '2026-03-18', 'done'),
                (4, 4, 4, 1, '2026-03-20', 'done');
            INSERT INTO WorkOrderServices (Id, WorkOrderId, ServiceTypeId, Price, Quantity) VALUES
                (1, 1, 1, 3500, 1), (2, 1, 2, 2000, 1), (3, 2, 3, 1800, 1),
                (4, 3, 4, 4200, 1), (5, 4, 1, 3200, 1);
            INSERT INTO WorkOrderParts (Id, WorkOrderId, PartId, Price, Quantity) VALUES
                (1, 1, 1, 1200, 2), (2, 1, 2, 900, 4), (3, 2, 3, 6500, 1),
                (4, 3, 4, 3800, 1), (5, 4, 1, 1200, 2);
        ");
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
