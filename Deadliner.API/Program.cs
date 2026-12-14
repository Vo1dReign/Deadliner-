using System.Reflection;
using System.Runtime.Loader;
using Microsoft.EntityFrameworkCore;
using Deadliner.API.Data;
using Deadliner.API.Services;

AssemblyLoadContext.Default.Resolving += (context, assemblyName) =>
{
    if (assemblyName.Name == "netstandard")
    {
        try
        {
            return Assembly.Load("netstandard");
        }
        catch
        {
            return typeof(object).Assembly;
        }
    }
    return null;
};

var builder = WebApplication.CreateBuilder(args);

var connection = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connection))
{
    var local = new ConfigurationBuilder().SetBasePath(builder.Environment.ContentRootPath)
        .AddJsonFile("appsettings.Local.json", optional: true).Build();
    connection = local.GetConnectionString("DefaultConnection");
}
if (string.IsNullOrWhiteSpace(connection))
    throw new InvalidOperationException("Задайте ConnectionStrings__DefaultConnection или appsettings.Local.json.");

builder.Services.AddDbContext<DeadlinerContext>(options => options.UseSqlServer(connection));

System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

builder.Services.AddMemoryCache();

builder.Services.AddScoped<DeadlineCalculatorService>();
builder.Services.AddScoped<Excel1CImportService>();
builder.Services.AddScoped<ExcelExportService>();
builder.Services.AddScoped<PasswordHasherService>();
builder.Services.AddScoped<PhoneVerificationService>();

builder.Services.AddAuthentication("Deadliner")
    .AddCookie("Deadliner", options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
        options.Events.OnValidatePrincipal = async context =>
        {
            var db = context.HttpContext.RequestServices.GetRequiredService<DeadlinerContext>();
            var id = int.Parse(context.Principal!.Identity!.Name!);
            var role = await db.Sotrudniki.Where(s => s.Id == id)
                .Select(s => s.Rol!.Nazvanie).SingleOrDefaultAsync();
            if (role == null || !context.Principal.IsInRole(role))
                context.RejectPrincipal();
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    for (int retry = 0; retry < 10; retry++)
    {
        try
        {
            var context = services.GetRequiredService<DeadlinerContext>();
            context.Database.Migrate();
            DbSeeder.Seed(context);
            logger.LogInformation("База данных успешно инициализирована и синхронизирована с миграциями.");
            break;
        }
        catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException ||
                                   ex.InnerException is Microsoft.Data.SqlClient.SqlException)
        {
            logger.LogWarning("Ожидание готовности SQL Server (попытка {Attempt}/10)... Ошибка: {Message}", retry + 1, ex.Message);
            if (retry == 9)
            {
                logger.LogError(ex, "Не удалось подключиться к SQL Server после 10 попыток.");
                throw;
            }
            else
            {
                System.Threading.Thread.Sleep(3000);
            }
        }
    }
}

app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "SAMEORIGIN");
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");

    if (context.Request.IsHttps)
    {
        context.Response.Headers.Append("Strict-Transport-Security", "max-age=31536000; includeSubDomains");
    }

    await next();
});

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.Use(async (context, next) =>
{
    var request = context.Request;
    if (context.User.IsInRole("Сотрудник цеха") && !HttpMethods.IsGet(request.Method)
        && request.Path.StartsWithSegments("/api")
        && !request.Path.StartsWithSegments("/api/login")
        && !request.Path.StartsWithSegments("/api/logout")
        && !request.Path.StartsWithSegments("/api/sotrudniki")
        && !(request.Path.StartsWithSegments("/api/etapyzakaza") &&
             request.Path.Value!.EndsWith("/complete", StringComparison.OrdinalIgnoreCase)))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }
    await next();
});
app.MapControllers().RequireAuthorization();
app.MapPost("/api/logout", async (HttpContext http) =>
{
    await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions.SignOutAsync(http, "Deadliner");
    return Results.NoContent();
}).AllowAnonymous();
app.MapFallbackToFile("index.html");
app.Run();
