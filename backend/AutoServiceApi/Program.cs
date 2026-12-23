using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Data.SqlClient;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("AutoService")
    ?? throw new InvalidOperationException("Не задана строка подключения AutoService.");

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "AutoServiceAuth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = 401; return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = context => { context.Response.StatusCode = 403; return Task.CompletedTask; };
});
builder.Services.AddAuthorization();
var app = builder.Build();

// Keep the app usable when AutoServiceDB was created from an earlier copy of Setup.sql.
await using (var schemaDb = new SqlConnection(connectionString))
{
    await schemaDb.OpenAsync();
    await using var schema = new SqlCommand(@"
        IF OBJECT_ID(N'dbo.ServiceSlots', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.ServiceSlots
            (
                Id INT IDENTITY(1,1) CONSTRAINT PK_ServiceSlots PRIMARY KEY,
                ServiceId INT NOT NULL,
                StartTime DATETIME2(0) NOT NULL,
                EndTime DATETIME2(0) NOT NULL,
                CONSTRAINT FK_ServiceSlots_Services FOREIGN KEY (ServiceId) REFERENCES dbo.Services(Id),
                CONSTRAINT UQ_ServiceSlots_Service_Start UNIQUE (ServiceId, StartTime),
                CONSTRAINT CK_ServiceSlots_Time CHECK (EndTime > StartTime)
            );
        END;", schemaDb);
    await schema.ExecuteNonQueryAsync();
}

app.Use(async (context, next) =>
{
    try { await next(); }
    catch (SqlException ex) when (!context.Response.HasStarted)
    {
        app.Logger.LogError(ex, "Database request failed");
        context.Response.StatusCode = 500;
        await context.Response.WriteAsJsonAsync("Ошибка базы данных. Проверьте AutoServiceDB и выполненный Setup.sql.");
    }
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/db-check", async () =>
{
    await using var db = new SqlConnection(connectionString);
    await db.OpenAsync();
    await using var cmd = new SqlCommand("SELECT DB_NAME()", db);
    return Results.Ok(new { connected = true, database = await cmd.ExecuteScalarAsync() });
});

app.MapPost("/login", async (LoginRequest request, HttpContext context) =>
{
    if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrWhiteSpace(request.Password))
        return Results.BadRequest("Заполните логин и пароль.");
    await using var db = new SqlConnection(connectionString);
    await db.OpenAsync();
    await using var cmd = new SqlCommand("SELECT Id,Login,[Password],[Role] FROM dbo.Customers WHERE Login=@login AND IsActive=1", db);
    cmd.Parameters.AddWithValue("@login", request.Login.Trim());
    await using var r = await cmd.ExecuteReaderAsync();
    if (!await r.ReadAsync() || !string.Equals(r.GetString(2), request.Password, StringComparison.Ordinal))
        return Results.Json("Неверный логин или пароль.", statusCode: 401);
    var id = r.GetInt32(0);
    var login = r.GetString(1);
    var role = r.GetString(3).ToLowerInvariant();
    var claims = new[] { new Claim(ClaimTypes.NameIdentifier, id.ToString()), new Claim(ClaimTypes.Name, login), new Claim(ClaimTypes.Role, role) };
    await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
    return Results.Ok(new { id, login, role });
});
app.MapPost("/logout", async (HttpContext context) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Ok();
});
app.MapGet("/me", (ClaimsPrincipal user) => user.Identity?.IsAuthenticated == true
    ? Results.Ok(new { login = user.Identity.Name, role = user.FindFirstValue(ClaimTypes.Role) })
    : Results.Unauthorized());

// The UI's legacy route names are retained, but all data comes from the auto-service schema.
app.MapGet("/performances", async (string? search, string? genre, string? sort) =>
{
    var result = new List<object>();
    var column = sort is "duration" or "duration_desc" ? "DurationMinutes" : "Name";
    var direction = sort is "duration_desc" or "title_desc" ? "DESC" : "ASC";
    var sql = $@"SELECT Id,Name,Category,DurationMinutes,Price
                 FROM dbo.Services
                 WHERE IsActive=1 AND (@search IS NULL OR Name LIKE @search OR Category LIKE @search)
                   AND (@category IS NULL OR Category=@category)
                 ORDER BY {column} {direction}";
    await using var db = new SqlConnection(connectionString);
    await db.OpenAsync();
    await using var cmd = new SqlCommand(sql, db);
    cmd.Parameters.AddWithValue("@search", string.IsNullOrWhiteSpace(search) ? DBNull.Value : $"%{search.Trim()}%");
    cmd.Parameters.AddWithValue("@category", string.IsNullOrWhiteSpace(genre) ? DBNull.Value : genre.Trim());
    await using var r = await cmd.ExecuteReaderAsync();
    while (await r.ReadAsync())
        result.Add(new { id = r.GetInt32(0), title = r.GetString(1), genre = r.GetString(2),
            duration = r.GetInt32(3), price = r.GetDecimal(4), nextShow = "Доступна запись" });
    return Results.Ok(result);
});
app.MapGet("/genres", async () =>
{
    var result = new List<string>();
    await using var db = new SqlConnection(connectionString);
    await db.OpenAsync();
    await using var cmd = new SqlCommand("SELECT DISTINCT Category FROM dbo.Services WHERE IsActive=1 ORDER BY Category", db);
    await using var r = await cmd.ExecuteReaderAsync();
    while (await r.ReadAsync()) result.Add(r.GetString(0));
    return Results.Ok(result);
});

// Create the next two weeks of hourly slots (09:00–17:00) on demand.
app.MapGet("/performances/{id:int}/screenings", async (int id) =>
{
    await using var db = new SqlConnection(connectionString);
    await db.OpenAsync();
    await using (var service = new SqlCommand("SELECT DurationMinutes FROM dbo.Services WHERE Id=@id AND IsActive=1", db))
    {
        service.Parameters.AddWithValue("@id", id);
        if (await service.ExecuteScalarAsync() is not int duration) return Results.NotFound("Услуга не найдена.");
        await using var ensure = new SqlCommand(@"
            ;WITH days AS (SELECT CAST(DATEADD(day, v.number, CAST(GETDATE() AS date)) AS datetime2) AS DayStart
                           FROM master.dbo.spt_values v WHERE v.type='P' AND v.number BETWEEN 0 AND 13),
            hours AS (SELECT number AS H FROM master.dbo.spt_values WHERE type='P' AND number BETWEEN 9 AND 16)
            INSERT INTO dbo.ServiceSlots(ServiceId,StartTime,EndTime)
            SELECT @id, DATEADD(hour,h.H,d.DayStart), DATEADD(minute,@duration,DATEADD(hour,h.H,d.DayStart))
            FROM days d CROSS JOIN hours h
            WHERE DATEADD(hour,h.H,d.DayStart)>SYSDATETIME()
              AND NOT EXISTS(SELECT 1 FROM dbo.ServiceSlots x WHERE x.ServiceId=@id AND x.StartTime=DATEADD(hour,h.H,d.DayStart));", db);
        ensure.Parameters.AddWithValue("@id", id);
        ensure.Parameters.AddWithValue("@duration", duration);
        await ensure.ExecuteNonQueryAsync();
    }
    var rows = new List<object>();
    await using var cmd = new SqlCommand("SELECT Id,StartTime FROM dbo.ServiceSlots WHERE ServiceId=@id AND StartTime>SYSDATETIME() ORDER BY StartTime", db);
    cmd.Parameters.AddWithValue("@id", id);
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync()) rows.Add(new { id = reader.GetInt32(0), start = reader.GetDateTime(1).ToString("yyyy-MM-ddTHH:mm"), hall = "Автосервис" });
    return Results.Ok(rows);
});
app.MapGet("/screenings/{id:int}/seats", async (int id) =>
{
    var rows = new List<object>();
    await using var db = new SqlConnection(connectionString);
    await db.OpenAsync();
    await using var cmd = new SqlCommand(@"
        SELECT b.Id, s.Id, s.Name, s.Price,
          CASE WHEN EXISTS(
            SELECT 1 FROM dbo.Appointments a
            WHERE a.WorkBayId=b.Id AND a.Status<>N'Отменена'
              AND a.StartTime<slot.EndTime AND a.EndTime>slot.StartTime
          ) OR EXISTS(
            SELECT 1 FROM dbo.CartItems c
            WHERE c.WorkBayId=b.Id AND c.StartTime=slot.StartTime
          ) THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END
        FROM dbo.ServiceSlots slot CROSS JOIN dbo.WorkBays b
        JOIN dbo.Services s ON s.Id=slot.ServiceId
        WHERE slot.Id=@id AND b.IsActive=1 ORDER BY b.Id", db);
    cmd.Parameters.AddWithValue("@id", id);
    await using var r = await cmd.ExecuteReaderAsync();
    while (await r.ReadAsync()) rows.Add(new { id = r.GetInt32(0), row = r.GetInt32(0), seat = r.GetInt32(0),
        category = r.GetString(2), price = r.GetDecimal(3), taken = r.GetBoolean(4) });
    return Results.Ok(rows);
});

app.MapGet("/cart", async (ClaimsPrincipal user) =>
{
    var rows = new List<object>();
    await using var db = new SqlConnection(connectionString);
    await db.OpenAsync();
    await using var cmd = new SqlCommand(@"
      SELECT c.Id,s.Name,slot.StartTime,b.Name, c.WorkBayId,s.Price
      FROM dbo.CartItems c JOIN dbo.Services s ON s.Id=c.ServiceId
      JOIN dbo.WorkBays b ON b.Id=c.WorkBayId
      JOIN dbo.ServiceSlots slot ON slot.ServiceId=c.ServiceId AND slot.StartTime=c.StartTime
      WHERE c.CustomerId=@customer ORDER BY slot.StartTime", db);
    cmd.Parameters.AddWithValue("@customer", UserId(user));
    await using var r = await cmd.ExecuteReaderAsync();
    while (await r.ReadAsync()) rows.Add(new { id = r.GetInt32(0), title = r.GetString(1), start = r.GetDateTime(2).ToString("dd.MM.yyyy HH:mm"),
        hall = r.GetString(3), row = r.GetInt32(4), seat = r.GetInt32(4), price = r.GetDecimal(5) });
    return Results.Ok(rows);
}).RequireAuthorization();

app.MapPost("/cart", async (CartRequest request, ClaimsPrincipal user) =>
{
    await using var db = new SqlConnection(connectionString);
    await db.OpenAsync();
    await using var cmd = new SqlCommand(@"
      INSERT dbo.CartItems(CustomerId,VehicleId,ServiceId,WorkBayId,StartTime)
      SELECT @customer,v.Id,slot.ServiceId,@bay,slot.StartTime
      FROM dbo.ServiceSlots slot
      CROSS APPLY (SELECT TOP(1) Id FROM dbo.Vehicles WHERE CustomerId=@customer ORDER BY Id) v
      WHERE slot.Id=@slot AND slot.StartTime>SYSDATETIME()
        AND EXISTS(SELECT 1 FROM dbo.WorkBays WHERE Id=@bay AND IsActive=1)
        AND NOT EXISTS(SELECT 1 FROM dbo.Appointments a WHERE a.WorkBayId=@bay AND a.Status<>N'Отменена'
          AND a.StartTime<slot.EndTime AND a.EndTime>slot.StartTime)
        AND NOT EXISTS(SELECT 1 FROM dbo.CartItems c WHERE c.WorkBayId=@bay AND c.StartTime=slot.StartTime)", db);
    cmd.Parameters.AddWithValue("@customer", UserId(user));
    cmd.Parameters.AddWithValue("@bay", request.SeatId);
    cmd.Parameters.AddWithValue("@slot", request.ScreeningId);
    try
    {
        if (await cmd.ExecuteNonQueryAsync() == 0) return Results.Conflict("Пост или время уже заняты. Обновите список.");
    }
    catch (SqlException ex) when (ex.Number is 2601 or 2627) { return Results.Conflict("Это время уже выбрано."); }
    return Results.Ok("Услуга добавлена в запись.");
}).RequireAuthorization();

app.MapDelete("/cart/{id:int}", async (int id, ClaimsPrincipal user) =>
{
    await using var db = new SqlConnection(connectionString);
    await db.OpenAsync();
    await using var cmd = new SqlCommand("DELETE dbo.CartItems WHERE Id=@id AND CustomerId=@customer", db);
    cmd.Parameters.AddWithValue("@id", id);
    cmd.Parameters.AddWithValue("@customer", UserId(user));
    return await cmd.ExecuteNonQueryAsync() == 0 ? Results.NotFound("Запись не найдена.") : Results.Ok();
}).RequireAuthorization();

app.MapPost("/checkout", async (ClaimsPrincipal user) =>
{
    var customer = UserId(user);
    await using var db = new SqlConnection(connectionString);
    await db.OpenAsync();
    await using var tx = await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
    try
    {
        var cart = new List<CartRow>();
        await using (var read = new SqlCommand(@"SELECT c.Id,c.VehicleId,c.ServiceId,c.WorkBayId,c.StartTime,s.Name,s.DurationMinutes,s.Price
            FROM dbo.CartItems c JOIN dbo.Services s ON s.Id=c.ServiceId WHERE c.CustomerId=@customer", db, (SqlTransaction)tx))
        {
            read.Parameters.AddWithValue("@customer", customer);
            await using var r = await read.ExecuteReaderAsync();
            while (await r.ReadAsync()) cart.Add(new CartRow(r.GetInt32(0),r.GetInt32(1),r.GetInt32(2),r.GetInt32(3),r.GetDateTime(4),r.GetString(5),r.GetInt32(6),r.GetDecimal(7)));
        }
        if (cart.Count == 0) return Results.BadRequest("Список записи пуст.");
        int orderId = 0;
        decimal total = 0;
        foreach (var item in cart)
        {
            await using var create = new SqlCommand("INSERT dbo.Orders(CustomerId,VehicleId) OUTPUT INSERTED.Id VALUES(@customer,@vehicle)", db, (SqlTransaction)tx);
            create.Parameters.AddWithValue("@customer", customer);
            create.Parameters.AddWithValue("@vehicle", item.VehicleId);
            int currentOrderId = Convert.ToInt32(await create.ExecuteScalarAsync());
            if (orderId == 0) orderId = currentOrderId;
            await using var appointment = new SqlCommand(@"INSERT dbo.Appointments(CustomerId,VehicleId,ServiceId,WorkBayId,StartTime,EndTime,Status)
              OUTPUT INSERTED.Id VALUES(@customer,@vehicle,@service,@bay,@start,DATEADD(minute,@duration,@start),N'Новая')", db, (SqlTransaction)tx);
            appointment.Parameters.AddWithValue("@customer", customer);
            appointment.Parameters.AddWithValue("@vehicle", item.VehicleId);
            appointment.Parameters.AddWithValue("@service", item.ServiceId);
            appointment.Parameters.AddWithValue("@bay", item.BayId);
            appointment.Parameters.AddWithValue("@start", item.Start);
            appointment.Parameters.AddWithValue("@duration", item.Duration);
            int appointmentId = Convert.ToInt32(await appointment.ExecuteScalarAsync());
            await using var update = new SqlCommand("UPDATE dbo.Orders SET AppointmentId=@appointment WHERE Id=@order", db, (SqlTransaction)tx);
            update.Parameters.AddWithValue("@appointment", appointmentId);
            update.Parameters.AddWithValue("@order", currentOrderId);
            await update.ExecuteNonQueryAsync();
            await using var line = new SqlCommand("INSERT dbo.OrderItems(OrderId,ServiceId,ServiceName,Quantity,UnitPrice) VALUES(@order,@service,@name,1,@price)", db, (SqlTransaction)tx);
            line.Parameters.AddWithValue("@order", currentOrderId);
            line.Parameters.AddWithValue("@service", item.ServiceId);
            line.Parameters.AddWithValue("@name", item.Name);
            line.Parameters.AddWithValue("@price", item.Price);
            await line.ExecuteNonQueryAsync();
            total += item.Price;
        }
        await using (var clear = new SqlCommand("DELETE dbo.CartItems WHERE CustomerId=@customer", db, (SqlTransaction)tx))
        {
            clear.Parameters.AddWithValue("@customer", customer);
            await clear.ExecuteNonQueryAsync();
        }
        await tx.CommitAsync();
        return Results.Ok(new { orderId, total });
    }
    catch { await tx.RollbackAsync(); throw; }
}).RequireAuthorization();

app.MapGet("/orders", async (ClaimsPrincipal user) =>
{
    var rows = new List<object>();
    await using var db = new SqlConnection(connectionString);
    await db.OpenAsync();
    var sql = @"SELECT o.Id,o.Status,c.FullName,oi.ServiceName,a.StartTime,b.Name,a.WorkBayId,oi.UnitPrice
      FROM dbo.Orders o JOIN dbo.Customers c ON c.Id=o.CustomerId
      JOIN dbo.OrderItems oi ON oi.OrderId=o.Id JOIN dbo.Appointments a ON a.Id=o.AppointmentId
      JOIN dbo.WorkBays b ON b.Id=a.WorkBayId";
    if (!user.IsInRole("manager") && !user.IsInRole("admin")) sql += " WHERE o.CustomerId=@customer";
    sql += " ORDER BY o.Id DESC";
    await using var cmd = new SqlCommand(sql, db);
    if (!user.IsInRole("manager") && !user.IsInRole("admin")) cmd.Parameters.AddWithValue("@customer", UserId(user));
    await using var r = await cmd.ExecuteReaderAsync();
    while (await r.ReadAsync()) rows.Add(new { id=r.GetInt32(0),status=r.GetString(1),customer=r.GetString(2),
        title=r.GetString(3),start=r.GetDateTime(4).ToString("dd.MM.yyyy HH:mm"),hall=r.GetString(5),
        row=r.GetInt32(6),seat=r.GetInt32(6),price=r.GetDecimal(7) });
    return Results.Ok(rows);
}).RequireAuthorization();

app.MapPut("/orders/{id:int}", async (int id, OrderStatusRequest request, ClaimsPrincipal user) =>
{
    if (!user.IsInRole("manager") && !user.IsInRole("admin")) return Results.Forbid();
    if (request.Status is not ("Новый" or "В работе" or "Выполнен" or "Отменён"))
        return Results.BadRequest("Недопустимый статус.");
    await using var db = new SqlConnection(connectionString);
    await db.OpenAsync();
    await using var tx = await db.BeginTransactionAsync();
    await using var cmd = new SqlCommand(@"UPDATE dbo.Orders SET Status=@status,
      CompletedAt=CASE WHEN @status=N'Выполнен' THEN SYSDATETIME() ELSE NULL END WHERE Id=@id", db, (SqlTransaction)tx);
    cmd.Parameters.AddWithValue("@status", request.Status);
    cmd.Parameters.AddWithValue("@id", id);
    if (await cmd.ExecuteNonQueryAsync() == 0) return Results.NotFound("Заказ не найден.");
    await using var appt = new SqlCommand(@"UPDATE a SET Status=CASE @status WHEN N'Новый' THEN N'Новая'
      WHEN N'В работе' THEN N'В работе' WHEN N'Выполнен' THEN N'Выполнена' ELSE N'Отменена' END
      FROM dbo.Appointments a JOIN dbo.Orders o ON o.AppointmentId=a.Id WHERE o.Id=@id", db, (SqlTransaction)tx);
    appt.Parameters.AddWithValue("@status", request.Status);
    appt.Parameters.AddWithValue("@id", id);
    await appt.ExecuteNonQueryAsync();
    await tx.CommitAsync();
    return Results.Ok("Статус заказа изменён.");
}).RequireAuthorization();

app.MapPost("/performances", async (PerformanceRequest request, ClaimsPrincipal user) =>
{
    if (!user.IsInRole("admin")) return Results.Forbid();
    if (!Validation.CheckPerformance(request.Title, request.Genre, request.Duration) || request.Price < 0)
        return Results.BadRequest("Проверьте название, категорию, длительность и цену.");
    await using var db = new SqlConnection(connectionString);
    await db.OpenAsync();
    await using var cmd = new SqlCommand("INSERT dbo.Services(Name,Category,DurationMinutes,Price) VALUES(@name,@category,@duration,@price)", db);
    cmd.Parameters.AddWithValue("@name", request.Title.Trim());
    cmd.Parameters.AddWithValue("@category", request.Genre.Trim());
    cmd.Parameters.AddWithValue("@duration", request.Duration);
    cmd.Parameters.AddWithValue("@price", request.Price);
    await cmd.ExecuteNonQueryAsync();
    return Results.Ok("Услуга добавлена.");
}).RequireAuthorization();
app.MapPut("/performances/{id:int}", async (int id, PerformanceRequest request, ClaimsPrincipal user) =>
{
    if (!user.IsInRole("admin")) return Results.Forbid();
    if (!Validation.CheckPerformance(request.Title, request.Genre, request.Duration) || request.Price < 0)
        return Results.BadRequest("Проверьте данные услуги.");
    await using var db = new SqlConnection(connectionString);
    await db.OpenAsync();
    await using var cmd = new SqlCommand("UPDATE dbo.Services SET Name=@name,Category=@category,DurationMinutes=@duration,Price=@price WHERE Id=@id", db);
    cmd.Parameters.AddWithValue("@name", request.Title.Trim());
    cmd.Parameters.AddWithValue("@category", request.Genre.Trim());
    cmd.Parameters.AddWithValue("@duration", request.Duration);
    cmd.Parameters.AddWithValue("@price", request.Price);
    cmd.Parameters.AddWithValue("@id", id);
    return await cmd.ExecuteNonQueryAsync() == 0 ? Results.NotFound("Услуга не найдена.") : Results.Ok("Услуга изменена.");
}).RequireAuthorization();

app.Run();

static int UserId(ClaimsPrincipal user) => int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
record LoginRequest(string Login, string Password);
record CartRequest(int ScreeningId, int SeatId);
record OrderStatusRequest(string Status);
record PerformanceRequest(string Title, string Genre, int Duration, decimal Price = 0);
record CartRow(int Id,int VehicleId,int ServiceId,int BayId,DateTime Start,string Name,int Duration,decimal Price);
