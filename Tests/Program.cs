using AutoService;
using Microsoft.EntityFrameworkCore;

void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine($"OK: {name}");
}

bool Rejects(Action action)
{
    try { action(); }
    catch (ArgumentException) { return true; }
    return false;
}

Check(Shop.Price("125,50") == 125.5m, "Копейки");
Check(Rejects(() => Shop.Price("-1")) && Rejects(() => Shop.Price("1.234")), "Недопустимая цена");
Check(Shop.Quantity(3, 2) == 5 && Rejects(() => Shop.Quantity(99, 1)), "Количество");

var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");
Environment.SetEnvironmentVariable("AUTOSERVICE_DB", $"Data Source={path};Pooling=False;Foreign Keys=True");
try
{
    using var db = new AutoServiceContext();
    Import.Initialize(db);
    Import.Initialize(db);
    Check(db.ClientOrdersFlat.Count() == 5 && db.WorkOrders.Count() == 4 &&
          db.WorkOrderParts.Count() == 5 && db.WorkOrderServices.Count() == 5, "Повторный импорт");
    var shop = new Shop(db);
    var account = db.Accounts.Single(x => x.Role == "client");
    var part = db.Parts.First(x => x.Name == "Свеча зажигания");
    shop.Add(account.Id, part.Id, 1);
    var other = db.Cars.First(c => c.ClientId != account.ClientId);
    Check(Rejects(() => shop.Checkout(account, other.Id, "900.00")), "Чужой автомобиль");
    var car = db.Cars.First(c => c.ClientId == account.ClientId);
    Check(Rejects(() => shop.Checkout(account, car.Id, "1.00")) && db.CartItems.Count() == 1, "Изменение суммы");
    var order = shop.Checkout(account, car.Id, "900.00");
    shop.SavePart(part.Id, part.Name, "1000");
    Check(!db.CartItems.Any() && db.WorkOrderParts.Single(x => x.WorkOrderId == order).Price == 900, "Цена на момент заказа");
    shop.Process(order, db.Mechanics.OrderBy(x => x.Id).First().Id, "done");
    Check(Rejects(() => shop.Process(order, 0, "cancelled")), "Закрытый заказ");
    db.Database.OpenConnection();
    using var cmd = db.Database.GetDbConnection().CreateCommand();
    cmd.CommandText = "PRAGMA foreign_key_check";
    Check(cmd.ExecuteScalar() is null, "Внешние ключи");
}
finally { File.Delete(path); }
