using System.Security.Claims;
using ServerFileProgram.Server.Authentication;
using ServerFileProgram.Server.Repositories;
using ServerFileProgram.Shared;
using ServerFileProgram.Shared.UserOperations;

namespace ServerFileProgram.Server.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        RouteGroupBuilder group = endpoints.MapGroup("/users")
            .RequireAuthorization();
        group.MapPut("/me/key-folder", UpdateKeyFolderAsync);
    }

    private static async Task<IResult> UpdateKeyFolderAsync(
        ClaimsPrincipal principal,
        UpdateKeyFolderRequest? request,
        UserRepository users,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(principal);
        ArgumentNullException.ThrowIfNull(users);

        if (!CurrentUser.TryGetUserId(principal, out Guid userId))
        {
            return Results.Unauthorized();
        }

        if (request is null
            || string.IsNullOrWhiteSpace(request.UserKeysPath)
            || request.UserKeysPath.Length > 2048)
        {
            return Results.BadRequest(
                new ErrorResponse("Не задан корректный путь к папке ключей."));
        }

        bool updated = await users.UpdateKeyFolderAsync(
            userId,
            request.UserKeysPath,
            cancellationToken);

        if (!updated)
        {
            return Results.NotFound();
        }

        return Results.NoContent();
    }
}
