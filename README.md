# ГАРАЖ — автосервис

Копия проекта из архива, адаптированная по оформлению и текстам под запись в автосервис: каталог работ, выбор времени и поста, подтверждение записи и управление заказами.

## Запуск

Откройте `backend/AutoServiceApi/AutoServiceApi.csproj` в .NET 10. Укажите свой экземпляр SQL Server в строке подключения `AutoService` в `appsettings.json`. Для создания базы `AutoServiceDB` используйте `Setup.sql`.

Команда запуска из корневой папки проекта:

```powershell
dotnet run --project .\backend\AutoServiceApi\AutoServiceApi.csproj
```
