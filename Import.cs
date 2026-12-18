using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace AutoService;

public static class Import
{
    public static void Initialize(AutoServiceContext db)
    {
        db.Database.Migrate();
        using var transaction = db.Database.BeginTransaction();
        if (!db.Accounts.Any())
        {
            var path = Path.Combine(AppContext.BaseDirectory, "data", "unnormalized.csv");
            var rows = File.ReadLines(path).Select(Parse).ToList();
            var existing = db.ClientOrdersFlat.ToList();
            foreach (var row in rows)
                if (!existing.Any(x => x.CarPlate == row.CarPlate && x.OrderDate == row.OrderDate
                    && x.ServiceName == row.ServiceName && x.PartName == row.PartName))
                    db.ClientOrdersFlat.Add(row);

            db.SaveChanges();
            var sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Migrations", "Normalize.sql"));
            db.Database.ExecuteSqlRaw(sql);
            var client = db.Clients.Single(x => x.Phone == rows.First().ClientPhone);
            foreach (var role in new[] { "admin", "manager", "client" })
            {
                var user = new Account { Login = role, Role = role, ClientId = role == "client" ? client.Id : null };
                user.PasswordHash = new PasswordHasher<Account>().HashPassword(user, role + "123");
                db.Accounts.Add(user);
            }
            db.SaveChanges();
        }
        transaction.Commit();
        Console.WriteLine($"SQLite: исходных строк {db.ClientOrdersFlat.Count()}, клиентов {db.Clients.Count()}, " +
            $"автомобилей {db.Cars.Count()}, заказов {db.WorkOrders.Count()}.");
    }

    public static ClientOrderFlat Parse(string line)
    {
        var p = line.Split(';', StringSplitOptions.TrimEntries);
        if (p.Length != 14 || p.Any(string.IsNullOrEmpty)
            || !DateOnly.TryParseExact(p[10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
            || !int.TryParse(p[5], out int year) || year < 1886 || year > DateTime.Now.Year + 1
            || !int.TryParse(p[13], out int qty) || qty < 1
            || !decimal.TryParse(p[9], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var work) || work < 0
            || !decimal.TryParse(p[12], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var part) || part <= 0)
            throw new InvalidDataException("Проверьте поля и формат чисел в data/unnormalized.csv.");
        return new ClientOrderFlat
        {
            ClientFio = p[0], ClientPhone = p[1], CarBrand = p[2], CarModel = p[3],
            CarPlate = p[4], CarYear = year, MechanicFio = p[6], MechanicSpecialty = p[7],
            ServiceName = p[8], ServicePrice = work, OrderDate = p[10],
            PartName = p[11], PartPrice = part, PartQty = qty
        };
    }
}
