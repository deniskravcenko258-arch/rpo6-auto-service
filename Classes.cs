using Microsoft.EntityFrameworkCore;

namespace AutoService;

public class Client
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public List<Car> Cars { get; set; } = new();
    public List<WorkOrder> WorkOrders { get; set; } = new();
}

public class Brand
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<Car> Cars { get; set; } = new();
}

public class Car
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public int BrandId { get; set; }
    public string Model { get; set; } = "";
    public string PlateNumber { get; set; } = "";
    public int Year { get; set; }
    public Client Client { get; set; } = null!;
    public Brand Brand { get; set; } = null!;
    public List<WorkOrder> WorkOrders { get; set; } = new();
}

public class Mechanic
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Specialty { get; set; } = "";
    public List<WorkOrder> WorkOrders { get; set; } = new();
}

public class ServiceType
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal BasePrice { get; set; }
    public List<WorkOrderService> WorkOrderServices { get; set; } = new();
}

public class Part
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public List<WorkOrderPart> WorkOrderParts { get; set; } = new();
}

public class WorkOrder
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public int CarId { get; set; }
    public int? MechanicId { get; set; }
    public string OrderDate { get; set; } = "";
    public string Status { get; set; } = "done";
    public Client Client { get; set; } = null!;
    public Car Car { get; set; } = null!;
    public Mechanic? Mechanic { get; set; }
    public List<WorkOrderService> Services { get; set; } = new();
    public List<WorkOrderPart> Parts { get; set; } = new();
}

public class WorkOrderService
{
    public int Id { get; set; }
    public int WorkOrderId { get; set; }
    public int ServiceTypeId { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; } = 1;
    public WorkOrder WorkOrder { get; set; } = null!;
    public ServiceType ServiceType { get; set; } = null!;
}

public class WorkOrderPart
{
    public int Id { get; set; }
    public int WorkOrderId { get; set; }
    public int PartId { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public WorkOrder WorkOrder { get; set; } = null!;
    public Part Part { get; set; } = null!;
}

public class ClientOrderFlat
{
    public int Id { get; set; }
    public string ClientFio { get; set; } = "";
    public string ClientPhone { get; set; } = "";
    public string CarBrand { get; set; } = "";
    public string CarModel { get; set; } = "";
    public string CarPlate { get; set; } = "";
    public int CarYear { get; set; }
    public string MechanicFio { get; set; } = "";
    public string MechanicSpecialty { get; set; } = "";
    public string ServiceName { get; set; } = "";
    public decimal ServicePrice { get; set; }
    public string OrderDate { get; set; } = "";
    public string PartName { get; set; } = "";
    public decimal PartPrice { get; set; }
    public int PartQty { get; set; }
}

public class Account
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "client";
    public int? ClientId { get; set; }
    public Client? Client { get; set; }
}

public class CartItem
{
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public int PartId { get; set; }
    public Part Part { get; set; } = null!;
    public int Quantity { get; set; }
}

public class AutoServiceContext : DbContext
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<Mechanic> Mechanics => Set<Mechanic>();
    public DbSet<ServiceType> ServiceTypes => Set<ServiceType>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
    public DbSet<WorkOrderService> WorkOrderServices => Set<WorkOrderService>();
    public DbSet<WorkOrderPart> WorkOrderParts => Set<WorkOrderPart>();
    public DbSet<ClientOrderFlat> ClientOrdersFlat => Set<ClientOrderFlat>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlite(Environment.GetEnvironmentVariable("AUTOSERVICE_DB") ?? "Data Source=autoservice.db;Foreign Keys=True");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>().HasIndex(x => x.Login).IsUnique();
        modelBuilder.Entity<CartItem>().HasKey(x => new { x.AccountId, x.PartId });
        modelBuilder.Entity<Account>().ToTable(t => t.HasCheckConstraint("CK_Role",
            "(Role = 'client' AND ClientId IS NOT NULL) OR Role IN ('admin','manager')"));
        modelBuilder.Entity<CartItem>().ToTable(t => t.HasCheckConstraint("CK_CartQty", "Quantity BETWEEN 1 AND 99"));
        modelBuilder.Entity<WorkOrder>().HasOne(x => x.Car).WithMany(x => x.WorkOrders)
            .HasForeignKey(x => new { x.CarId, x.ClientId }).HasPrincipalKey(x => new { x.Id, x.ClientId });
        modelBuilder.Entity<WorkOrder>().ToTable(t => t.HasCheckConstraint("CK_Status",
            "Status IN ('new','active','done','cancelled')"));
        modelBuilder.Entity<WorkOrderPart>().HasIndex(x => new { x.WorkOrderId, x.PartId }).IsUnique();
        modelBuilder.Entity<WorkOrderService>().HasIndex(x => new { x.WorkOrderId, x.ServiceTypeId }).IsUnique();
        modelBuilder.Entity<WorkOrderPart>().ToTable(t => t.HasCheckConstraint("CK_PartLine",
            "Quantity > 0 AND CAST(Price AS REAL) > 0"));
        modelBuilder.Entity<WorkOrderService>().ToTable(t => t.HasCheckConstraint("CK_ServiceLine",
            "Quantity > 0 AND CAST(Price AS REAL) >= 0"));
        modelBuilder.Entity<Part>().ToTable(t => t.HasCheckConstraint("CK_Price", "CAST(Price AS REAL) > 0"));
        modelBuilder.Entity<Client>().HasIndex(x => x.Phone).IsUnique();
        modelBuilder.Entity<Brand>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<Car>().HasIndex(x => x.PlateNumber).IsUnique();
        modelBuilder.Entity<Mechanic>().HasIndex(x => x.FullName).IsUnique();
        modelBuilder.Entity<ServiceType>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<Part>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<ClientOrderFlat>().ToTable("ClientOrdersFlat");
        foreach (var key in modelBuilder.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
            key.DeleteBehavior = DeleteBehavior.Restrict;
    }
}
