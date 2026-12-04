using CampusPass.Api.Data;
using CampusPass.Api.Security;
using CampusPass.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

// Тот же бинарный файл выполняет HTTP-пробу без curl в runtime-образе.
if (args.Length == 1 && args[0] == "--healthcheck")
{
    try
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        var url = Environment.GetEnvironmentVariable("CAMPUSPASS_HEALTH_URL")
            ?? "http://127.0.0.1:8080/health";
        using var response = await client.GetAsync(url);
        Environment.ExitCode = response.IsSuccessStatusCode ? 0 : 1;
    }
    catch (HttpRequestException)
    {
        Environment.ExitCode = 1;
    }
    catch (TaskCanceledException)
    {
        Environment.ExitCode = 1;
    }

    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddDbContext<CampusPassDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("CampusPass")));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<RegistrationService>();

// D-01: действующий пользователь определяется только из HttpContext.User,
// который формирует сервер по справочнику users (учебная схема X-User).
builder.Services
    .AddAuthentication(TrainingIdentityHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, TrainingIdentityHandler>(
        TrainingIdentityHandler.SchemeName,
        _ => { });
builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// S12: защищает клиентов от MIME-sniffing для всех HTTP-ответов API.
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    await next();
});

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CampusPassDbContext>();

    await db.Database.MigrateAsync();
    await DemoDataSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<TimeProvider>());
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGet("/info", (IConfiguration configuration) =>
    Results.Ok(new
    {
        service = "CampusPass",
        label = configuration["APP_LABEL"] ?? "campuspass-local"
    }));

app.Run();

public partial class Program
{
}
