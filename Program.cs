using System.Globalization;
using System.Text;

// Простая программа: берём "кривые" данные заказчика из CSV,
// кладём их в staging-таблицу и переносим в 9 нормальных таблиц.
string dbPath = Path.Combine(AppContext.BaseDirectory, "autoservice.db");
if (File.Exists(dbPath)) File.Delete(dbPath);

var csvPath = Path.Combine(AppContext.BaseDirectory, "data", "unnormalized.csv");
var lines = File.ReadAllLines(csvPath, Encoding.UTF8);

// Минимальный разбор CSV (поля в кавычках, запятая внутри кавычек).
static List<string> SplitCsv(string line)
{
    var result = new List<string>();
    var sb = new StringBuilder();
    bool quoted = false;
    for (int i = 0; i < line.Length; i++)
    {
        char c = line[i];
        if (c == '"')
        {
            if (quoted && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
            else quoted = !quoted;
        }
        else if (c == ',' && !quoted)
        {
            result.Add(sb.ToString().Trim());
            sb.Clear();
        }
        else sb.Append(c);
    }
    result.Add(sb.ToString().Trim());
    return result;
}

// ------------------------------------------------------------------
// 1. Ненормализованные данные заказчика ( staging ).
// ------------------------------------------------------------------
var flatRows = new List<(string Fio, string Phone, string Brand, string Model, string Plate, int Year,
                         string Mechanic, string Specialty, string Service, decimal ServicePrice,
                         string Date, string Part, decimal PartPrice, int Qty)>();

foreach (var line in lines.Skip(1))
{
    if (string.IsNullOrWhiteSpace(line)) continue;
    var p = SplitCsv(line);
    flatRows.Add((
        p[0], p[1], p[2], p[3], p[4], int.Parse(p[5], CultureInfo.InvariantCulture),
        p[6], p[7], p[8], decimal.Parse(p[9], CultureInfo.InvariantCulture),
        p[10], p[11], decimal.Parse(p[12], CultureInfo.InvariantCulture),
        int.Parse(p[13], CultureInfo.InvariantCulture)));
}

Console.WriteLine($"Прочитано ненормализованных строк: {flatRows.Count}");

// ------------------------------------------------------------------
// 2. Создаём базу и таблицы.
// ------------------------------------------------------------------
var conn = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}");
conn.Open();

void Exec(string sql)
{
    using var cmd = conn.CreateCommand();
    cmd.CommandText = sql;
    cmd.ExecuteNonQuery();
}

Exec("PRAGMA foreign_keys = ON;");

Exec(@"
CREATE TABLE Clients (
    Id    INTEGER PRIMARY KEY AUTOINCREMENT,
    Fio   TEXT NOT NULL,
    Phone TEXT NOT NULL UNIQUE
);
CREATE TABLE Brands (
    Id   INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL UNIQUE
);
CREATE TABLE Cars (
    Id       INTEGER PRIMARY KEY AUTOINCREMENT,
    ClientId INTEGER NOT NULL REFERENCES Clients(Id),
    BrandId  INTEGER NOT NULL REFERENCES Brands(Id),
    Model    TEXT NOT NULL,
    Plate    TEXT NOT NULL UNIQUE,
    Year     INTEGER NOT NULL
);
CREATE TABLE Mechanics (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    Fio       TEXT NOT NULL UNIQUE,
    Specialty TEXT
);
CREATE TABLE ServiceTypes (
    Id    INTEGER PRIMARY KEY AUTOINCREMENT,
    Name  TEXT NOT NULL UNIQUE,
    Price REAL NOT NULL
);
CREATE TABLE Parts (
    Id    INTEGER PRIMARY KEY AUTOINCREMENT,
    Name  TEXT NOT NULL UNIQUE,
    Price REAL NOT NULL
);
CREATE TABLE WorkOrders (
    Id         INTEGER PRIMARY KEY AUTOINCREMENT,
    ClientId   INTEGER NOT NULL REFERENCES Clients(Id),
    CarId      INTEGER NOT NULL REFERENCES Cars(Id),
    MechanicId INTEGER NOT NULL REFERENCES Mechanics(Id),
    OrderDate  TEXT NOT NULL,
    Status     TEXT NOT NULL
);
CREATE TABLE OrderServices (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderId   INTEGER NOT NULL REFERENCES WorkOrders(Id),
    ServiceId INTEGER NOT NULL REFERENCES ServiceTypes(Id),
    Price     REAL NOT NULL,
    Qty       INTEGER NOT NULL
);
CREATE TABLE OrderParts (
    Id      INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderId INTEGER NOT NULL REFERENCES WorkOrders(Id),
    PartId  INTEGER NOT NULL REFERENCES Parts(Id),
    Price   REAL NOT NULL,
    Qty     INTEGER NOT NULL
);
");

// ------------------------------------------------------------------
// 3. Загрузка справочников из ненормализованных данных.
// ------------------------------------------------------------------
void Insert(string sql, Action<Microsoft.Data.Sqlite.SqliteCommand> bind)
{
    using var cmd = conn.CreateCommand();
    cmd.CommandText = sql;
    bind(cmd);
    cmd.ExecuteNonQuery();
}

foreach (var r in flatRows)
{
    Insert("INSERT OR IGNORE INTO Clients(Fio, Phone) VALUES($fio, $phone);", c => {
        c.Parameters.AddWithValue("$fio", r.Fio); c.Parameters.AddWithValue("$phone", r.Phone); });
    Insert("INSERT OR IGNORE INTO Brands(Name) VALUES($name);", c => {
        c.Parameters.AddWithValue("$name", r.Brand); });
    Insert("INSERT OR IGNORE INTO Mechanics(Fio, Specialty) VALUES($fio, $spec);", c => {
        c.Parameters.AddWithValue("$fio", r.Mechanic); c.Parameters.AddWithValue("$spec", r.Specialty); });
    Insert("INSERT OR IGNORE INTO ServiceTypes(Name, Price) VALUES($name, $price);", c => {
        c.Parameters.AddWithValue("$name", r.Service); c.Parameters.AddWithValue("$price", r.ServicePrice); });
    Insert("INSERT OR IGNORE INTO Parts(Name, Price) VALUES($name, $price);", c => {
        c.Parameters.AddWithValue("$name", r.Part); c.Parameters.AddWithValue("$price", r.PartPrice); });
}

foreach (var r in flatRows)
{
    Insert(@"INSERT OR IGNORE INTO Cars(ClientId, BrandId, Model, Plate, Year)
             SELECT c.Id, b.Id, $model, $plate, $year
             FROM Clients c, Brands b
             WHERE c.Phone = $phone AND b.Name = $brand;", c => {
        c.Parameters.AddWithValue("$model", r.Model); c.Parameters.AddWithValue("$plate", r.Plate);
        c.Parameters.AddWithValue("$year", r.Year); c.Parameters.AddWithValue("$phone", r.Phone);
        c.Parameters.AddWithValue("$brand", r.Brand); });
}

// ------------------------------------------------------------------
// 4. Загрузка заказов и строк заказов.
// ------------------------------------------------------------------
foreach (var r in flatRows)
{
    Insert(@"INSERT INTO WorkOrders(ClientId, CarId, MechanicId, OrderDate, Status)
             SELECT c.Id, car.Id, m.Id, $date, 'done'
             FROM Clients c, Cars car, Mechanics m
             WHERE c.Phone = $phone AND car.Plate = $plate AND m.Fio = $mechanic
               AND NOT EXISTS (
                   SELECT 1 FROM WorkOrders wo
                   WHERE wo.ClientId = c.Id AND wo.CarId = car.Id
                     AND wo.MechanicId = m.Id AND wo.OrderDate = $date);", c => {
        c.Parameters.AddWithValue("$date", r.Date); c.Parameters.AddWithValue("$phone", r.Phone);
        c.Parameters.AddWithValue("$plate", r.Plate); c.Parameters.AddWithValue("$mechanic", r.Mechanic); });

    Insert(@"INSERT INTO OrderServices(OrderId, ServiceId, Price, Qty)
             SELECT wo.Id, st.Id, $price, 1
             FROM WorkOrders wo, ServiceTypes st
             WHERE wo.OrderDate = $date AND st.Name = $service
               AND NOT EXISTS (
                   SELECT 1 FROM OrderServices os
                   WHERE os.OrderId = wo.Id AND os.ServiceId = st.Id);", c => {
        c.Parameters.AddWithValue("$price", r.ServicePrice); c.Parameters.AddWithValue("$date", r.Date);
        c.Parameters.AddWithValue("$service", r.Service); });

    Insert(@"INSERT INTO OrderParts(OrderId, PartId, Price, Qty)
             SELECT wo.Id, p.Id, $price, $qty
             FROM WorkOrders wo, Parts p
             WHERE wo.OrderDate = $date AND p.Name = $part
               AND NOT EXISTS (
                   SELECT 1 FROM OrderParts op
                   WHERE op.OrderId = wo.Id AND op.PartId = p.Id);", c => {
        c.Parameters.AddWithValue("$price", r.PartPrice); c.Parameters.AddWithValue("$qty", r.Qty);
        c.Parameters.AddWithValue("$date", r.Date); c.Parameters.AddWithValue("$part", r.Part); });
}

// ------------------------------------------------------------------
// 5. Итог.
// ------------------------------------------------------------------
Console.WriteLine();
Console.WriteLine("Готово. Таблицы и количество строк:");
foreach (var table in new[] { "Clients", "Brands", "Cars", "Mechanics", "ServiceTypes", "Parts",
                              "WorkOrders", "OrderServices", "OrderParts" })
{
    using var cmd = conn.CreateCommand();
    cmd.CommandText = $"SELECT COUNT(*) FROM {table};";
    Console.WriteLine($"  {table,-14} : {cmd.ExecuteScalar()}");
}

Console.WriteLine();
Console.WriteLine($"База: {dbPath}");
conn.Close();
