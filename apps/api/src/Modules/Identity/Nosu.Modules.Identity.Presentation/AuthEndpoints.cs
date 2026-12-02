using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Nosu.BuildingBlocks.Presentation.Endpoints;
using Nosu.BuildingBlocks.Presentation.Results;
using Nosu.Modules.Identity.Application.Auth.ChangePassword;
using Nosu.Modules.Identity.Application.Auth.ForgotPassword;
using Nosu.Modules.Identity.Application.Auth.Login;
using Nosu.Modules.Identity.Application.Auth.Logout;
using Nosu.Modules.Identity.Application.Auth.Refresh;
using Nosu.Modules.Identity.Application.Auth.Register;
using Nosu.Modules.Identity.Application.Auth.ResetPassword;
using Nosu.Modules.Identity.Application.Me.GetCurrentUser;
using Nosu.Modules.Identity.Application.Me.GetCurrentUserMenus;
using Nosu.Modules.Identity.Presentation.Contracts;

namespace Nosu.Modules.Identity.Presentation;

public sealed class AuthEndpoints : IEndpoint
{
    private const string _authRateLimitPolicy = "auth";
    private const string _writeRateLimitPolicy = "write";

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/auth").WithTags("Auth");

        group
            .MapPost("/register", RegisterAsync)
            .AllowAnonymous()
            .RequireRateLimiting(_authRateLimitPolicy)
            .WithName("RegisterUser")
            .WithSummary("Cadastra um novo usuário com e-mail e senha forte.");

        group
            .MapPost("/login", LoginAsync)
            .AllowAnonymous()
            .RequireRateLimiting(_authRateLimitPolicy)
            .WithName("LoginUser")
            .WithSummary("Autentica o usuário emitindo JWT de acesso e cookie httpOnly de refresh token.");

        group
            .MapPost("/refresh", RefreshAsync)
            .AllowAnonymous()
            .AddEndpointFilter<CookieCsrfEndpointFilter>()
            .RequireRateLimiting(_authRateLimitPolicy)
            .WithName("RefreshSession")
            .WithSummary("Renova a sessão rotacionando o refresh token do cookie httpOnly.");

        group
            .MapPost("/logout", LogoutAsync)
            .AllowAnonymous()
            .AddEndpointFilter<CookieCsrfEndpointFilter>()
            .RequireRateLimiting(_writeRateLimitPolicy)
            .WithName("LogoutSession")
            .WithSummary("Encerra a sessão imediatamente, revogando o acesso do JWT e removendo o cookie de refresh.");

        group
            .MapPost("/forgot-password", ForgotPasswordAsync)
            .AllowAnonymous()
            .RequireRateLimiting(_authRateLimitPolicy)
            .WithName("ForgotPassword")
            .WithSummary("Solicita o envio de link de uso único para redefinição de senha sem revelar se o e-mail existe.");

        group
            .MapPost("/reset-password", ResetPasswordAsync)
            .AllowAnonymous()
            .RequireRateLimiting(_authRateLimitPolicy)
            .WithName("ResetPassword")
            .WithSummary("Redefine a senha utilizando token de uso único válido e revoga imediatamente todas as sessões ativas.");

        group
            .MapGet("/me", GetCurrentUserAsync)
            .WithName("GetCurrentUser")
            .WithSummary("Retorna os dados, papéis e permissões efetivas do usuário autenticado.");

        group
            .MapGet("/me/menus", GetCurrentUserMenusAsync)
            .WithName("GetCurrentUserMenus")
            .WithSummary("Retorna a árvore de menus ativos permitidos ao usuário autenticado.");

        group
            .MapPost("/change-password", ChangePasswordAsync)
            .RequireRateLimiting(_writeRateLimitPolicy)
            .WithName("ChangePassword")
            .WithSummary("Altera a senha do usuário autenticado e revoga imediatamente as demais sessões.");
    }

    private static async Task<Results<Created<RegisterResponse>, ProblemHttpResult>> RegisterAsync(
        RegisterRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new RegisterUserCommand(request.DisplayName, request.Email, request.Password),
            cancellationToken);

        if (result.IsFailure)
        {
            return ApiResults.Problem(result);
        }

        var response = new RegisterResponse(result.Value.Id, result.Value.Email, result.Value.DisplayName);
        return TypedResults.Created("/api/v1/auth/me", response);
    }

    private static async Task<Results<Ok<LoginResponse>, ProblemHttpResult>> LoginAsync(
        LoginRequest request,
        HttpResponse httpResponse,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new LoginCommand(request.Email, request.Password),
            cancellationToken);

        if (result.IsFailure)
        {
            return ApiResults.Problem(result);
        }

        var data = result.Value;
        RefreshTokenCookie.Append(httpResponse, data.RefreshToken, data.RefreshTokenExpiresAt);

        return TypedResults.Ok(new LoginResponse(
            data.AccessToken,
            data.TokenType,
            data.AccessTokenExpiresAt,
            new LoginUserResponse(data.User.Id, data.User.Email, data.User.DisplayName)));
    }

    private static async Task<Results<Ok<RefreshResponse>, ProblemHttpResult>> RefreshAsync(
        HttpRequest httpRequest,
        HttpResponse httpResponse,
        ISender sender,
        CancellationToken cancellationToken)
    {
        httpRequest.Cookies.TryGetValue(RefreshTokenCookie.Name, out var rawRefreshToken);

        var result = await sender.Send(new RefreshSessionCommand(rawRefreshToken), cancellationToken);
        if (result.IsFailure)
        {
            RefreshTokenCookie.Delete(httpResponse);
            return ApiResults.Problem(result);
        }

        var data = result.Value;
        RefreshTokenCookie.Append(httpResponse, data.RefreshToken, data.RefreshTokenExpiresAt);

        return TypedResults.Ok(new RefreshResponse(
            data.AccessToken,
            data.TokenType,
            data.AccessTokenExpiresAt));
    }

    private static async Task<NoContent> LogoutAsync(
        HttpRequest httpRequest,
        HttpResponse httpResponse,
        ISender sender,
        CancellationToken cancellationToken)
    {
        httpRequest.Cookies.TryGetValue(RefreshTokenCookie.Name, out var rawRefreshToken);
        var rawBearerToken = ExtractBearerToken(httpRequest);

        await sender.Send(new LogoutCommand(rawRefreshToken, rawBearerToken), cancellationToken);
        RefreshTokenCookie.Delete(httpResponse);

        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<CurrentUserResponse>, ProblemHttpResult>> GetCurrentUserAsync(
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCurrentUserQuery(), cancellationToken);
        if (result.IsFailure)
        {
            return ApiResults.Problem(result);
        }

        var data = result.Value;
        return TypedResults.Ok(new CurrentUserResponse(
            data.Id,
            data.Email,
            data.DisplayName,
            data.IsEmailConfirmed,
            data.CreatedAt,
            data.Roles,
            data.Permissions));
    }

    private static async Task<Results<Ok<IReadOnlyList<MenuItemResponse>>, ProblemHttpResult>> GetCurrentUserMenusAsync(
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCurrentUserMenusQuery(), cancellationToken);
        if (result.IsFailure)
        {
            return ApiResults.Problem(result);
        }

        IReadOnlyList<MenuItemResponse> mapped = result.Value.Select(MapMenuNode).ToArray();
        return TypedResults.Ok(mapped);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> ChangePasswordAsync(
        ChangePasswordRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new ChangePasswordCommand(request.CurrentPassword, request.NewPassword),
            cancellationToken);

        return result.IsSuccess
            ? TypedResults.NoContent()
            : ApiResults.Problem(result);
    }

    private static async Task<Results<Accepted, ProblemHttpResult>> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new RequestPasswordResetCommand(request.Email),
            cancellationToken);

        return result.IsSuccess
            ? TypedResults.Accepted((string?)null)
            : ApiResults.Problem(result);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> ResetPasswordAsync(
        ResetPasswordRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new ResetPasswordCommand(request.Token, request.NewPassword),
            cancellationToken);

        return result.IsSuccess
            ? TypedResults.NoContent()
            : ApiResults.Problem(result);
    }

    private static MenuItemResponse MapMenuNode(MenuItemNode node) =>
        new(
            node.Code,
            node.LabelKey,
            node.Route,
            node.Icon,
            node.Placement.ToString(),
            node.Children.Select(MapMenuNode).ToArray());

    private static string? ExtractBearerToken(HttpRequest request)
    {
        var header = request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        if (header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            var token = header[prefix.Length..].Trim();
            return token.Length > 0 ? token : null;
        }

        return null;
    }
}
