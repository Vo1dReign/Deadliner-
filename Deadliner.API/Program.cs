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

builder.Services.AddDbContext<DeadlinerContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

builder.Services.AddMemoryCache();

builder.Services.AddScoped<DeadlineCalculatorService>();
builder.Services.AddScoped<Excel1CImportService>();
builder.Services.AddScoped<ExcelExportService>();
builder.Services.AddScoped<PasswordHasherService>();
builder.Services.AddScoped<PhoneVerificationService>();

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
        catch (Exception ex)
        {
            logger.LogWarning("Ожидание готовности SQL Server (попытка {Attempt}/10)... Ошибка: {Message}", retry + 1, ex.Message);
            if (retry == 9)
            {
                logger.LogError(ex, "Не удалось подключиться к SQL Server после 10 попыток.");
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
app.MapControllers();
app.MapFallbackToFile("index.html");
app.Run();
