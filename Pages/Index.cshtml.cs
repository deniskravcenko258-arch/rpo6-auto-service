using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace AutoService;

public class IndexModel(AutoServiceContext db, Shop shop) : PageModel
{
    public Account? Current => HttpContext.Session.GetInt32("user") is int id ? db.Accounts.Find(id) : null;
    public string Tab { get; set; } = "catalog";
    public List<Part> Parts { get; set; } = [];
    public List<Car> Cars { get; set; } = [];
    public List<Mechanic> Mechanics { get; set; } = [];
    public List<WorkOrder> Orders { get; set; } = [];
    public List<CartItem> Cart { get; set; } = [];
    public List<ClientOrderFlat> Source { get; set; } = [];
    public Dictionary<string, int> Counts { get; set; } = [];
    public static string Status(string code) => code switch
    {
        "new" => "Новый", "active" => "В работе", "done" => "Выполнен", _ => "Отменён"
    };

    public void OnGet(string? tab, string? q, string? max, string? sort)
    {
        Response.Headers.CacheControl = "no-cache, no-store";
        Response.Headers.Pragma = "no-cache";
        if (Current is not Account user) return;
        if (user.Role == "client")
            Cart = db.CartItems.Include(x => x.Part).Where(x => x.AccountId == user.Id).ToList();
        if (tab == "orders")
        {
            Tab = tab;
            Mechanics = db.Mechanics.ToList();
            Orders = db.WorkOrders.Where(o => user.Role != "client" || o.ClientId == user.ClientId)
                .Include(o => o.Client).Include(o => o.Car).ThenInclude(c => c.Brand)
                .Include(o => o.Parts).ThenInclude(p => p.Part)
                .Include(o => o.Services).ThenInclude(s => s.ServiceType)
                .AsSplitQuery().OrderByDescending(o => o.Id).ToList();
        }
        else if (tab == "cart" && user.Role == "client")
        {
            Tab = tab;
            Cars = db.Cars.Include(c => c.Brand).Where(c => c.ClientId == user.ClientId).ToList();
        }
        else if (tab == "data" && user.Role == "admin")
        {
            Tab = tab;
            Source = db.ClientOrdersFlat.OrderBy(x => x.OrderDate).ThenBy(x => x.CarPlate).ToList();
            Counts = new()
            {
                ["Клиенты"] = db.Clients.Count(), ["Машины"] = db.Cars.Count(),
                ["Заказы"] = db.WorkOrders.Count(), ["Строки работ"] = db.WorkOrderServices.Count(),
                ["Строки деталей"] = db.WorkOrderParts.Count()
            };
        }
        else
        {
            try { Parts = shop.Catalog(q, max, sort); }
            catch (ArgumentException ex) { TempData["error"] = ex.Message; Parts = shop.Catalog(q, null, sort); }
        }
    }

    public IActionResult OnPostLogin(string? login, string? password)
    {
        var user = db.Accounts.SingleOrDefault(a => a.Login == login);
        if (user == null || string.IsNullOrEmpty(password) ||
            new PasswordHasher<Account>().VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
            TempData["error"] = "Неверный логин или пароль. Попробуйте ещё раз.";
        else HttpContext.Session.SetInt32("user", user.Id);
        return RedirectToPage();
    }

    public IActionResult OnPostLogout()
    {
        HttpContext.Session.Clear();
        TempData.Clear();
        return RedirectToPage();
    }

    public IActionResult OnPost(string action, int id, int quantity, int mechanic, string? status,
        string? name, string? price, string? total)
    {
        if (Current is not Account user) return RedirectToPage();
        var tab = action switch { "remove" or "checkout" => "cart", "process" => "orders", _ => "catalog" };
        try
        {
            switch (action, user.Role)
            {
                case ("add", "client"):
                    shop.Add(user.Id, id, quantity);
                    TempData["ok"] = "Деталь добавлена в корзину.";
                    break;
                case ("remove", "client"):
                    db.CartItems.Where(i => i.AccountId == user.Id && i.PartId == id).ExecuteDelete();
                    break;
                case ("checkout", "client"):
                    int number = shop.Checkout(user, id, total);
                    TempData["ok"] = $"Заказ №{number} оформлен.";
                    tab = "orders";
                    break;
                case ("save", "admin"):
                    shop.SavePart(id, name, price);
                    TempData["ok"] = "Каталог обновлён.";
                    break;
                case ("process", "admin" or "manager"):
                    shop.Process(id, mechanic, status);
                    TempData["ok"] = $"Заказ №{id} обновлён.";
                    break;
                default: return StatusCode(403);
            }
        }
        catch (ArgumentException ex) { TempData["error"] = ex.Message; }
        catch (DbUpdateException) { TempData["error"] = "Не удалось сохранить изменения. Проверьте данные."; }
        catch (Microsoft.Data.Sqlite.SqliteException) { TempData["error"] = "База занята. Повторите операцию позже."; }
        return RedirectToPage(new { tab });
    }
}
