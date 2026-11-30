using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Nosu.Modules.Identity.Domain.Sessions;
using Nosu.Modules.Identity.Domain.Users;
using Nosu.Modules.Identity.Infrastructure.Persistence;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Infrastructure.Security;

internal interface IUserSessionValidator
{
    Task<bool> IsSessionActiveAsync(
        UserId userId,
        UserSessionId sessionId,
        CancellationToken cancellationToken = default);
}

internal sealed class UserSessionValidator(
    IdentityDbContext dbContext,
    TimeProvider timeProvider)
    : IUserSessionValidator
{
    public async Task<bool> IsSessionActiveAsync(
        UserId userId,
        UserSessionId sessionId,
        CancellationToken cancellationToken = default)
    {
        var utcNow = timeProvider.GetUtcNow();

        return await (
            from s in dbContext.UserSessions.AsNoTracking()
            join u in dbContext.Users.AsNoTracking() on s.UserId equals u.Id
            where s.Id == sessionId
                && s.UserId == userId
                && s.RevokedAt == null
                && s.ExpiresAt > utcNow
                && u.Status == UserStatus.Active
                && u.DeletedAt == null
            select s.Id)
            .AnyAsync(cancellationToken);
    }
}

internal sealed class ConfigureJwtBearerOptions(
    IOptions<JwtOptions> jwtOptions,
    TimeProvider timeProvider)
    : IConfigureNamedOptions<JwtBearerOptions>
{
    public void Configure(string? name, JwtBearerOptions options)
    {
        if (!string.Equals(name, JwtBearerDefaults.AuthenticationScheme, StringComparison.Ordinal))
        {
            return;
        }

        Configure(options);
    }

    public void Configure(JwtBearerOptions options)
    {
        options.MapInboundClaims = false;
        options.IncludeErrorDetails = false;
        options.TokenValidationParameters = JwtAccessTokenIssuer.CreateValidationParameters(
            jwtOptions.Value,
            timeProvider);

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var rawSub = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
                var rawSid = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sid);

                if (!Guid.TryParse(rawSub, out var userGuid) ||
                    userGuid == Guid.Empty ||
                    !Guid.TryParse(rawSid, out var sessionGuid) ||
                    sessionGuid == Guid.Empty)
                {
                    context.Fail("Invalid token claims.");
                    return;
                }

                var validator = context.HttpContext.RequestServices.GetRequiredService<IUserSessionValidator>();
                var isActive = await validator.IsSessionActiveAsync(
                    new UserId(userGuid),
                    new UserSessionId(sessionGuid),
                    context.HttpContext.RequestAborted);

                if (!isActive)
                {
                    context.Fail("Session is no longer active.");
                }
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();
                if (context.Response.HasStarted)
                {
                    return;
                }

                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.Headers.WWWAuthenticate = "Bearer";

                var problemDetailsService = context.HttpContext.RequestServices.GetService<IProblemDetailsService>();
                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.2",
                    Title = "Identity.Auth.Unauthorized",
                    Detail = "Authentication is required.",
                };
                problem.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;

                if (problemDetailsService is not null)
                {
                    await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
                    {
                        HttpContext = context.HttpContext,
                        ProblemDetails = problem,
                    });
                }
            },
            OnForbidden = async context =>
            {
                if (context.Response.HasStarted)
                {
                    return;
                }

                context.Response.StatusCode = StatusCodes.Status403Forbidden;

                var problemDetailsService = context.HttpContext.RequestServices.GetService<IProblemDetailsService>();
                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status403Forbidden,
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.4",
                    Title = "Identity.Auth.Forbidden",
                    Detail = "You do not have permission to access this resource.",
                };
                problem.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;

                if (problemDetailsService is not null)
                {
                    await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
                    {
                        HttpContext = context.HttpContext,
                        ProblemDetails = problem,
                    });
                }
            },
        };
    }
}
