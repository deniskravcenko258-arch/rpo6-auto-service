using AutoService;
using Microsoft.EntityFrameworkCore;

// Приложение создаёт базу через EF Core миграции, загружает ненормализованные
// данные заказчика в staging-таблицу и распределяет их по нормализованным таблицам.
using var db = new AutoServiceContext();
db.Database.Migrate();

if (!db.ClientOrdersFlat.Any())
{
    var rows = File.ReadAllLines("data/unnormalized.csv").Skip(1)
        .Where(x => !string.IsNullOrWhiteSpace(x))
        .Select(x => x.Split(';'))
        .Select(p => new ClientOrderFlat
        {
            ClientFio = p[0], ClientPhone = p[1], CarBrand = p[2], CarModel = p[3],
            CarPlate = p[4], CarYear = int.Parse(p[5]), MechanicFio = p[6],
            MechanicSpecialty = p[7], ServiceName = p[8], ServicePrice = decimal.Parse(p[9]),
            OrderDate = p[10], PartName = p[11], PartPrice = decimal.Parse(p[12]),
            PartQty = int.Parse(p[13])
        });
    db.ClientOrdersFlat.AddRange(rows);
    db.SaveChanges();
}

Normalize(db);
Console.WriteLine("База AutoService готова.");
Console.WriteLine($"Клиенты: {db.Clients.Count()}");
Console.WriteLine($"Автомобили: {db.Cars.Count()}");
Console.WriteLine($"Заказы: {db.WorkOrders.Count()}");

static void Normalize(AutoServiceContext db)
{
    foreach (var r in db.ClientOrdersFlat.ToList())
    {
        var client = db.Clients.FirstOrDefault(x => x.Phone == r.ClientPhone);
        if (client is null)
        {
            client = new Client { FullName = r.ClientFio, Phone = r.ClientPhone };
            db.Clients.Add(client);
            db.SaveChanges();
        }

        var brand = db.Brands.FirstOrDefault(x => x.Name == r.CarBrand);
        if (brand is null)
        {
            brand = new Brand { Name = r.CarBrand };
            db.Brands.Add(brand);
            db.SaveChanges();
        }

        var car = db.Cars.FirstOrDefault(x => x.PlateNumber == r.CarPlate);
        if (car is null)
        {
            car = new Car { ClientId = client.Id, BrandId = brand.Id, Model = r.CarModel,
                            PlateNumber = r.CarPlate, Year = r.CarYear };
            db.Cars.Add(car);
            db.SaveChanges();
        }

        var mechanic = db.Mechanics.FirstOrDefault(x => x.FullName == r.MechanicFio);
        if (mechanic is null)
        {
            mechanic = new Mechanic { FullName = r.MechanicFio, Specialty = r.MechanicSpecialty };
            db.Mechanics.Add(mechanic);
            db.SaveChanges();
        }

        var service = db.ServiceTypes.FirstOrDefault(x => x.Name == r.ServiceName);
        if (service is null)
        {
            service = new ServiceType { Name = r.ServiceName, BasePrice = r.ServicePrice };
            db.ServiceTypes.Add(service);
            db.SaveChanges();
        }

        var part = db.Parts.FirstOrDefault(x => x.Name == r.PartName);
        if (part is null)
        {
            part = new Part { Name = r.PartName, Price = r.PartPrice };
            db.Parts.Add(part);
            db.SaveChanges();
        }

        var order = db.WorkOrders.FirstOrDefault(x => x.ClientId == client.Id && x.CarId == car.Id
            && x.MechanicId == mechanic.Id && x.OrderDate == r.OrderDate);
        if (order is null)
        {
            order = new WorkOrder { ClientId = client.Id, CarId = car.Id, MechanicId = mechanic.Id,
                                    OrderDate = r.OrderDate, Status = "done" };
            db.WorkOrders.Add(order);
            db.SaveChanges();
        }

        if (!db.WorkOrderServices.Any(x => x.WorkOrderId == order.Id && x.ServiceTypeId == service.Id))
        {
            db.WorkOrderServices.Add(new WorkOrderService { WorkOrderId = order.Id,
                ServiceTypeId = service.Id, Price = r.ServicePrice, Quantity = 1 });
        }
        if (!db.WorkOrderParts.Any(x => x.WorkOrderId == order.Id && x.PartId == part.Id))
        {
            db.WorkOrderParts.Add(new WorkOrderPart { WorkOrderId = order.Id,
                PartId = part.Id, Price = r.PartPrice, Quantity = r.PartQty });
        }
        db.SaveChanges();
    }
}
