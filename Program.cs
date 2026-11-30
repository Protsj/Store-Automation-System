using Microsoft.AspNetCore.Authentication.Cookies;
using StoreAutomatization.Infrastructure.Logging;
using StoreAutomatization.Repositories;
using StoreAutomatization.Services;

Logger.Initialize();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Services.AddControllers();
    builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(options =>
        {
            options.Cookie.Name = "StoreAuth";
            options.Events.OnRedirectToLogin = ctx =>
            {
                ctx.Response.StatusCode = 401;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = ctx =>
            {
                ctx.Response.StatusCode = 403;
                return Task.CompletedTask;
            };
        });
    builder.Services.AddAuthorization();

    string connStr = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Рядок підключення 'DefaultConnection' не задано.");

    builder.Services.AddSingleton<IStoreRepository>(new PostgresStoreRepository(connStr));
    Logger.LogInfo("Підключено сховище PostgreSQL.");

    builder.Services.AddScoped<IStoreService, StoreService>();

    var app = builder.Build();

    app.UseDefaultFiles();
    app.UseStaticFiles();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    Logger.LogInfo("Веб-сервер StoreAutomatization запущено на порту 8080.");
    app.Run();
}
catch (Exception ex)
{
    Serilog.Log.Fatal(ex, "Критична помилка запуску застосунку.");
}
finally
{
    Logger.Close();
}