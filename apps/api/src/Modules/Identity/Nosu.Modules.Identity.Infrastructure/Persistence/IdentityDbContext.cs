using Microsoft.EntityFrameworkCore;
using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.BuildingBlocks.Infrastructure.Persistence;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain.Authorization;
using Nosu.Modules.Identity.Domain.PasswordReset;
using Nosu.Modules.Identity.Domain.SecurityEvents;
using Nosu.Modules.Identity.Domain.Sessions;
using Nosu.Modules.Identity.Domain.Users;

namespace Nosu.Modules.Identity.Infrastructure.Persistence;

public sealed class IdentityDbContext(
    DbContextOptions<IdentityDbContext> options,
    IHouseholdContext householdContext)
    : ModuleDbContextBase(options, householdContext), IIdentityUnitOfWork
{
    public const string SchemaName = "identity";

    protected override string Schema => SchemaName;

    public DbSet<User> Users => Set<User>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<Permission> Permissions => Set<Permission>();

    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public DbSet<UserRole> UserRoles => Set<UserRole>();

    public DbSet<MenuItem> MenuItems => Set<MenuItem>();

    public DbSet<UserSession> UserSessions => Set<UserSession>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    public DbSet<SecurityEvent> SecurityEvents => Set<SecurityEvent>();

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        var strategy = Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
            await action(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
