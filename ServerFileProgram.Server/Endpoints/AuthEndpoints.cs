using ServerFileProgram.Server.Authentication;
using ServerFileProgram.Server.Repositories;
using ServerFileProgram.Server.Records;
using ServerFileProgram.Shared;
using ServerFileProgram.Shared.Authentication;

namespace ServerFileProgram.Server.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        RouteGroupBuilder group = endpoints.MapGroup("/auth");
        group.MapGet("/check-login", CheckLoginAsync);
        group.MapPost("/register", RegisterAsync);
        group.MapPost("/login", LoginAsync);
    }

    private static async Task<IResult> CheckLoginAsync(
        string? login,
        UserRepository users,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(users);

        if (!IsValidLogin(login))
        {
            return Results.BadRequest(
                new ErrorResponse(
                    "Логин должен содержать от 3 до 64 символов."));
        }

        UserRecord? existingUser = await users.FindByLoginAsync(
            login!.Trim(),
            cancellationToken);

        if (existingUser is not null)
        {
            return Results.Conflict(
                new ErrorResponse(
                    "Пользователь с таким логином уже существует."));
        }

        return Results.NoContent();
    }

    private static async Task<IResult> RegisterAsync(
        RegisterRequest? request,
        UserRepository users,
        PasswordHasher passwords,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(users);
        ArgumentNullException.ThrowIfNull(passwords);

        if (request is null)
        {
            return Results.BadRequest(
                new ErrorResponse("Тело запроса отсутствует."));
        }

        string login = request.Login ?? string.Empty;
        string password = request.Password ?? string.Empty;
        string userKeysPath = request.UserKeysPath ?? string.Empty;

        if (!IsValidLogin(login))
        {
            return Results.BadRequest(
                new ErrorResponse("Логин должен содержать 3–64 символа."));
        }

        if (!IsValidPassword(password))
        {
            return Results.BadRequest(
                new ErrorResponse("Пароль должен содержать 8–128 символов."));
        }

        if (string.IsNullOrWhiteSpace(userKeysPath)
            || userKeysPath.Length > 2048)
        {
            return Results.BadRequest(
                new ErrorResponse("Не задан корректный путь к папке ключей."));
        }

        (byte[] passwordHash, byte[] passwordSalt) =
            passwords.CreateHash(password);
        Guid userId = Guid.NewGuid();
        DateTimeOffset createdAt = DateTimeOffset.UtcNow;
        bool created = await users.CreateAsync(
            userId,
            login.Trim(),
            passwordHash,
            passwordSalt,
            userKeysPath,
            createdAt,
            cancellationToken);

        if (!created)
        {
            return Results.Conflict(
                new ErrorResponse(
                    "Пользователь с таким логином уже существует."));
        }

        return Results.Created(
            "/auth/register",
            new RegisterResponse(userId, login.Trim(), createdAt));
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest? request,
        UserRepository users,
        PasswordHasher passwords,
        JwtIssuer tokens,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(users);
        ArgumentNullException.ThrowIfNull(passwords);
        ArgumentNullException.ThrowIfNull(tokens);

        if (request is null)
        {
            return Results.BadRequest(
                new ErrorResponse("Необходимо указать логин и пароль."));
        }

        string login = request.Login ?? string.Empty;
        string password = request.Password ?? string.Empty;
        if (string.IsNullOrWhiteSpace(login)
            || string.IsNullOrEmpty(password))
        {
            return Results.BadRequest(
                new ErrorResponse("Необходимо указать логин и пароль."));
        }

        UserRecord? user = await users.FindByLoginAsync(
            login.Trim(),
            cancellationToken);

        if (user is null
            || !passwords.Verify(
                password,
                user.PasswordHash,
                user.PasswordSalt))
        {
            return Results.Json(
                new ErrorResponse("Неверный логин или пароль."),
                statusCode: StatusCodes.Status401Unauthorized);
        }

        return Results.Ok(tokens.CreateToken(user));
    }

    private static bool IsValidLogin(string? login)
    {
        return !string.IsNullOrWhiteSpace(login)
            && login.Trim().Length >= 3
            && login.Trim().Length <= 64;
    }

    private static bool IsValidPassword(string? password)
    {
        return !string.IsNullOrEmpty(password)
            && password.Length >= 8
            && password.Length <= 128;
    }
}
