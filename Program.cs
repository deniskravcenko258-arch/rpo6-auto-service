using AutoService;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AutoServiceContext>();
builder.Services.AddScoped<Shop>();
builder.Services.AddRazorPages();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "AutoService.Session";
    options.Cookie.SameSite = SameSiteMode.Strict;
});
var app = builder.Build();
using (var scope = app.Services.CreateScope())
    Import.Initialize(scope.ServiceProvider.GetRequiredService<AutoServiceContext>());
if (args.Contains("--init")) return;

app.UseExceptionHandler(error => error.Run(async context =>
{
    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.WriteAsync("Не удалось выполнить операцию. <a href='/'>Вернуться в автосервис</a>");
}));
app.UseStaticFiles();
app.UseSession();
app.MapRazorPages();
app.Run();
