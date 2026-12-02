using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.BuildingBlocks.Infrastructure.Persistence;
using Nosu.BuildingBlocks.Infrastructure.Persistence.Interceptors;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Contracts;
using Nosu.Modules.Identity.Domain.Users;
using Nosu.Modules.Identity.Infrastructure.IdentityCore;
using Nosu.Modules.Identity.Infrastructure.Notifications;
using Nosu.Modules.Identity.Infrastructure.Persistence;
using Nosu.Modules.Identity.Infrastructure.Persistence.Repositories;
using Nosu.Modules.Identity.Infrastructure.Security;

namespace Nosu.Modules.Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.Configure<PasswordHashingOptions>(
            configuration.GetSection(PasswordHashingOptions.SectionName));

        services.Configure<EmailOptions>(options =>
        {
            configuration.GetSection(EmailOptions.SectionName).Bind(options);
            var frontendBaseUrl = configuration["Auth:FrontendBaseUrl"];
            if (!string.IsNullOrWhiteSpace(frontendBaseUrl))
            {
                options.FrontendBaseUrl = frontendBaseUrl;
            }
        });

        services.AddHttpClient(ResendPasswordResetEmailSender.HttpClientName, (sp, client) =>
        {
            var emailOptions = sp.GetRequiredService<IOptions<EmailOptions>>().Value;
            var baseUrl = string.IsNullOrWhiteSpace(emailOptions.ResendBaseUrl)
                ? "https://api.resend.com"
                : emailOptions.ResendBaseUrl;
            client.BaseAddress = new Uri(baseUrl);
        }).AddStandardResilienceHandler(options =>
        {
            options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(5);
            options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(15);
            options.Retry.MaxRetryAttempts = 2;
            options.Retry.UseJitter = true;
            options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
        });

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();
        services.AddSingleton<IConfigureOptions<JwtBearerOptions>, ConfigureJwtBearerOptions>();

        services.AddDbContext<IdentityDbContext>((sp, options) =>
        {
            var resolved = PostgresConnectionStringResolver.TryResolve(configuration, out var connectionString) &&
                !string.IsNullOrWhiteSpace(connectionString)
                ? connectionString
                : throw new InvalidOperationException(
                    "PostgreSQL connection string 'ConnectionStrings:Nosu' is not configured or password placeholder could not be resolved.");

            options
                .UseNosuNpgsql(resolved, IdentityDbContext.SchemaName)
                .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>());
        });

        services.AddScoped<IIdentityUnitOfWork>(sp => sp.GetRequiredService<IdentityDbContext>());

        services.AddSingleton<ICommonPasswordList, CommonPasswordList>();
        services.AddSingleton<Argon2idPasswordHasher>();
        services.AddSingleton<IPasswordHasher>(sp => sp.GetRequiredService<Argon2idPasswordHasher>());
        services.AddSingleton<IPasswordHasher<User>>(sp => sp.GetRequiredService<Argon2idPasswordHasher>());

        services.AddIdentityCore<User>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.User.AllowedUserNameCharacters = string.Empty;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = User.MaxFailedAccessAttempts;
            options.Lockout.DefaultLockoutTimeSpan = User.LockoutDuration;

            // Detailed password rules are enforced by NosuPasswordValidator + PasswordRuleValidator.
            options.Password.RequiredLength = PasswordPolicy.MinLength;
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredUniqueChars = 1;
        })
        .AddUserStore<NosuUserStore>()
        .AddPasswordValidator<NosuPasswordValidator>();

        services.AddScoped<IIdentityUserService, IdentityUserService>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        services.AddScoped<IRefreshTokenConsumer, RefreshTokenConsumer>();
        services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
        services.AddScoped<IPasswordResetEmailSender, ResendPasswordResetEmailSender>();
        services.AddScoped<ISecurityEventRepository, SecurityEventRepository>();
        services.AddScoped<ICurrentUserReader, CurrentUserReader>();
        services.AddScoped<IMenuReader, MenuReader>();
        services.AddScoped<IUserSessionValidator, UserSessionValidator>();

        services.AddSingleton<JwtAccessTokenIssuer>();
        services.AddSingleton<IAccessTokenIssuer>(sp => sp.GetRequiredService<JwtAccessTokenIssuer>());
        services.AddSingleton<IAccessTokenSessionResolver>(sp => sp.GetRequiredService<JwtAccessTokenIssuer>());
        services.AddSingleton<IRefreshTokenGenerator, RefreshTokenGenerator>();
        services.AddScoped<IClientContext, HttpClientContext>();
        services.AddScoped<IPermissionCatalog, PermissionCatalog>();

        services.Replace(ServiceDescriptor.Scoped<IPermissionProvider, PermissionProvider>());

        return services;
    }
}
