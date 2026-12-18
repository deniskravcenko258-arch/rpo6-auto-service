using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace AutoService;

public class Shop(AutoServiceContext db)
{
    public static decimal Price(string? input)
    {
        if (!decimal.TryParse(input?.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var value) || value is <= 0 or > 10000000 || decimal.Round(value, 2) != value)
            throw new ArgumentException("Введите цену от 0,01 до 10 000 000 ₽ с точностью до копеек.");
        return value;
    }

    public static int Quantity(int current, int addition)
    {
        if (addition is < 1 or > 99 || current > 99 - addition)
            throw new ArgumentException("В корзине может быть от 1 до 99 штук одной детали.");
        return current + addition;
    }

    public List<Part> Catalog(string? query, string? max, string? sort)
    {
        var limit = string.IsNullOrWhiteSpace(max) ? decimal.MaxValue : Price(max);
        var parts = db.Parts.AsNoTracking().Where(p => p.Price <= limit).AsEnumerable()
            .Where(p => p.Name.Contains(query?.Trim() ?? "", StringComparison.OrdinalIgnoreCase));
        return (sort switch
        {
            "asc" => parts.OrderBy(p => p.Price),
            "desc" => parts.OrderByDescending(p => p.Price),
            _ => parts.OrderBy(p => p.Name)
        }).ToList();
    }

    public void SavePart(int id, string? name, string? price)
    {
        name = name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 90)
            throw new ArgumentException("Укажите название детали длиной до 90 символов.");
        if (db.Parts.Where(p => p.Id != id).AsEnumerable().Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Такая деталь уже есть в каталоге.");
        var part = id == 0 ? new Part() : db.Parts.Find(id) ?? throw new ArgumentException("Деталь не найдена.");
        part.Price = Price(price);
        part.Name = name;
        if (id == 0) db.Parts.Add(part);
        db.SaveChanges();
    }

    public void Add(int accountId, int id, int quantity)
    {
        using var tx = db.Database.BeginTransaction();
        if (!db.Parts.Any(p => p.Id == id)) throw new ArgumentException("Деталь не найдена.");
        var item = db.CartItems.Find(accountId, id);
        if (item == null)
            db.CartItems.Add(new CartItem { AccountId = accountId, PartId = id, Quantity = Quantity(0, quantity) });
        else item.Quantity = Quantity(item.Quantity, quantity);
        db.SaveChanges();
        tx.Commit();
    }

    public int Checkout(Account account, int carId, string? total)
    {
        using var tx = db.Database.BeginTransaction();
        if (account.ClientId == null || !db.Cars.Any(c => c.Id == carId && c.ClientId == account.ClientId))
            throw new ArgumentException("Выберите свой автомобиль.");
        var items = db.CartItems.Include(x => x.Part).Where(x => x.AccountId == account.Id).ToList();
        if (items.Count == 0) throw new ArgumentException("Корзина пуста.");
        if (items.Sum(x => x.Part.Price * x.Quantity).ToString("F2", CultureInfo.InvariantCulture) != total)
            throw new ArgumentException("Стоимость изменилась. Проверьте сумму и подтвердите заказ ещё раз.");
        var order = new WorkOrder
        {
            ClientId = account.ClientId.Value, CarId = carId, Status = "new",
            OrderDate = DateTime.Today.ToString("yyyy-MM-dd"),
            Parts = items.Select(i => new WorkOrderPart
                { PartId = i.PartId, Price = i.Part.Price, Quantity = i.Quantity }).ToList()
        };
        db.WorkOrders.Add(order);
        db.CartItems.RemoveRange(items);
        db.SaveChanges();
        tx.Commit();
        return order.Id;
    }

    public void Process(int id, int mechanic, string? status)
    {
        using var tx = db.Database.BeginTransaction();
        var order = db.WorkOrders.Find(id) ?? throw new ArgumentException("Заказ не найден.");
        if (order.Status is "done" or "cancelled" || status is not ("active" or "done" or "cancelled"))
            throw new ArgumentException("Изменить статус нельзя.");
        if (status != "cancelled")
        {
            if (!db.Mechanics.Any(x => x.Id == mechanic)) throw new ArgumentException("Выберите механика.");
            order.MechanicId = mechanic;
        }
        order.Status = status;
        db.SaveChanges();
        tx.Commit();
    }
}
