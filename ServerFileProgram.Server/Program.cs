using Microsoft.AspNetCore.Diagnostics;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using ServerFileProgram.Server.Authentication;
using ServerFileProgram.Server.Database;
using ServerFileProgram.Server.Repositories;
using ServerFileProgram.Server.Endpoints;
using ServerFileProgram.Server.Storage;
using ServerFileProgram.Shared;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

string connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Не задана строка подключения DefaultConnection.");
string jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("Не задан Jwt:Issuer.");
string jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("Не задан Jwt:Audience.");
string jwtSigningKey = builder.Configuration["Jwt:SigningKey"]
    ?? throw new InvalidOperationException("Не задан Jwt:SigningKey.");
int jwtLifetime = builder.Configuration.GetValue<int?>("Jwt:LifetimeMinutes")
    ?? 60;

if (!builder.Environment.IsEnvironment("Testing")
    && connectionString.Contains("CHANGE_ME", StringComparison.Ordinal))
{
    throw new InvalidOperationException(
        "Задайте строку подключения PostgreSQL через конфигурацию.");
}

byte[] signingKeyBytes = Encoding.UTF8.GetBytes(jwtSigningKey);
if (!builder.Environment.IsEnvironment("Testing")
    && (signingKeyBytes.Length < 32
        || jwtSigningKey.Contains("CHANGE_ME", StringComparison.Ordinal)))
{
    throw new InvalidOperationException(
        "Укажите случайный JWT SigningKey длиной не менее 32 байт.");
}

builder.Services.AddSingleton<NpgsqlDataSource>(_ =>
    NpgsqlDataSource.Create(connectionString));
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<FileRepository>();
builder.Services.AddSingleton<PasswordHasher>();
builder.Services.AddSingleton(new JwtIssuer(
    jwtIssuer, jwtAudience, jwtSigningKey, jwtLifetime));
builder.Services.AddSingleton<FilesStorage>();
builder.Services.AddHostedService<DatabaseInitializer>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode =
                    StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                string message;
                if (context.AuthenticateFailure
                    is SecurityTokenExpiredException)
                {
                    message = "Срок действия токена истёк. "
                        + "Войдите в аккаунт повторно.";
                }
                else
                {
                    message = "Токен отсутствует или недействителен. "
                        + "Войдите в аккаунт повторно.";
                }
                ErrorResponse response = new(message);
                await context.Response.WriteAsJsonAsync(response);
            }
        };
    });
builder.Services.AddAuthorization();
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 150 * 1024 * 1024;
});

WebApplication app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        ILogger logger = context.RequestServices
            .GetRequiredService<ILogger<Program>>();
        IExceptionHandlerFeature? exceptionFeature = context.Features
            .Get<IExceptionHandlerFeature>();
        if (exceptionFeature?.Error is not null)
        {
            logger.LogError(
                exceptionFeature.Error,
                "Необработанное исключение при обработке API-запроса {Path}.",
                context.Request.Path);
        }
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";
        ErrorResponse response = new(
            "Не удалось выполнить запрос из-за внутренней проблемы сервера.");
        await context.Response.WriteAsJsonAsync(response);
    });
});

app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", static () =>
    Task.FromResult<IResult>(Results.Ok(new {status = "ok"})));
app.MapAuthEndpoints();
app.MapFilesEndpoints();
app.MapUserEndpoints();

await app.RunAsync();

public partial class Program {}
