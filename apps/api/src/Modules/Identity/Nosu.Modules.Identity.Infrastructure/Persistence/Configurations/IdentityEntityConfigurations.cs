using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nosu.Modules.Identity.Domain.Authorization;
using Nosu.Modules.Identity.Domain.PasswordReset;
using Nosu.Modules.Identity.Domain.SecurityEvents;
using Nosu.Modules.Identity.Domain.Sessions;
using Nosu.Modules.Identity.Domain.Users;
using Nosu.Modules.Identity.Infrastructure.Persistence.Seed;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users", t =>
        {
            t.HasCheckConstraint("ck_users_status", "status IN ('Active', 'Disabled')");
            t.HasCheckConstraint("ck_users_access_failed_count_non_negative", "access_failed_count >= 0");
        });

        builder.HasKey(x => x.Id).HasName("pk_users");

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new UserId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.Email).HasMaxLength(254).IsRequired();
        builder.Property(x => x.NormalizedEmail).HasMaxLength(254).IsRequired();
        builder.Property(x => x.DisplayName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.PasswordHash).HasMaxLength(255).IsRequired();
        builder.Property(x => x.SecurityStamp).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(50).IsRequired();

        builder.HasIndex(x => x.NormalizedEmail)
            .IsUnique()
            .HasDatabaseName("uq_users_normalized_email")
            .HasFilter("deleted_at IS NULL");

        builder.Property<uint>("xmin").IsRowVersion();

        builder.HasMany(x => x.UserRoles)
            .WithOne()
            .HasForeignKey(x => x.UserId)
            .HasConstraintName("fk_user_roles_users_user_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.UserRoles)
            .HasField("_userRoles")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles", t =>
            t.HasCheckConstraint("ck_roles_scope", "scope IN ('Platform', 'Household')"));

        builder.HasKey(x => x.Id).HasName("pk_roles");

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new RoleId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.Code).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Scope).HasConversion<string>().HasMaxLength(50).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();

        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasDatabaseName("uq_roles_code");

        builder.HasMany(x => x.RolePermissions)
            .WithOne()
            .HasForeignKey(x => x.RoleId)
            .HasConstraintName("fk_role_permissions_roles_role_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.RolePermissions)
            .HasField("_rolePermissions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasData(IdentitySeedData.Roles);
    }
}

internal sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("permissions");

        builder.HasKey(x => x.Id).HasName("pk_permissions");

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new PermissionId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.Code).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Module).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();

        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasDatabaseName("uq_permissions_code");

        builder.HasData(IdentitySeedData.Permissions);
    }
}

internal sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("role_permissions");

        builder.HasKey(x => x.Id).HasName("pk_role_permissions");

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new RolePermissionId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.RoleId)
            .HasConversion(id => id.Value, value => new RoleId(value));

        builder.Property(x => x.PermissionId)
            .HasConversion(id => id.Value, value => new PermissionId(value));

        builder.HasOne<Permission>()
            .WithMany()
            .HasForeignKey(x => x.PermissionId)
            .HasConstraintName("fk_role_permissions_permissions_permission_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.RoleId, x.PermissionId })
            .IsUnique()
            .HasDatabaseName("uq_role_permissions_role_id_permission_id");

        builder.HasIndex(x => x.PermissionId)
            .HasDatabaseName("ix_role_permissions_permission_id");

        builder.HasData(IdentitySeedData.RolePermissions);
    }
}

internal sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("user_roles");

        builder.HasKey(x => x.Id).HasName("pk_user_roles");

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new UserRoleId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.UserId)
            .HasConversion(id => id.Value, value => new UserId(value));

        builder.Property(x => x.RoleId)
            .HasConversion(id => id.Value, value => new RoleId(value));

        builder.HasOne<Role>()
            .WithMany()
            .HasForeignKey(x => x.RoleId)
            .HasConstraintName("fk_user_roles_roles_role_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.UserId, x.RoleId })
            .IsUnique()
            .HasDatabaseName("uq_user_roles_user_id_role_id");

        builder.HasIndex(x => x.RoleId)
            .HasDatabaseName("ix_user_roles_role_id");
    }
}

internal sealed class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> builder)
    {
        builder.ToTable("menu_items", t =>
            t.HasCheckConstraint(
                "ck_menu_items_placement",
                "placement IN ('BottomNavigation', 'Overflow', 'Settings')"));

        builder.HasKey(x => x.Id).HasName("pk_menu_items");

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new MenuItemId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.ParentId)
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? new MenuItemId(value.Value) : null);

        builder.Property(x => x.RequiredPermissionId)
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? new PermissionId(value.Value) : null);

        builder.Property(x => x.Code).HasMaxLength(100).IsRequired();
        builder.Property(x => x.LabelKey).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Route).HasMaxLength(200);
        builder.Property(x => x.Icon).HasMaxLength(50);
        builder.Property(x => x.Placement).HasConversion<string>().HasMaxLength(50).IsRequired();

        builder.HasOne<MenuItem>()
            .WithMany()
            .HasForeignKey(x => x.ParentId)
            .HasConstraintName("fk_menu_items_menu_items_parent_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Permission>()
            .WithMany()
            .HasForeignKey(x => x.RequiredPermissionId)
            .HasConstraintName("fk_menu_items_permissions_required_permission_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasDatabaseName("uq_menu_items_code");

        builder.HasIndex(x => x.ParentId)
            .HasDatabaseName("ix_menu_items_parent_id");

        builder.HasData(IdentitySeedData.MenuItems);
    }
}

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("user_sessions", t =>
            t.HasCheckConstraint(
                "ck_user_sessions_revoked_reason",
                "revoked_reason IS NULL OR revoked_reason IN ('Logout', 'PasswordChanged', 'RefreshTokenReuse', 'UserDisabled', 'PasswordReset')"));

        builder.HasKey(x => x.Id).HasName("pk_user_sessions");

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new UserSessionId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.UserId)
            .HasConversion(id => id.Value, value => new UserId(value));

        builder.Property(x => x.IpAddress).HasColumnType("inet");
        builder.Property(x => x.UserAgent).HasMaxLength(UserSession.MaxUserAgentLength);
        builder.Property(x => x.RevokedReason).HasConversion<string>().HasMaxLength(50);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .HasConstraintName("fk_user_sessions_users_user_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("ix_user_sessions_user_id")
            .HasFilter("revoked_at IS NULL");

        builder.Property<uint>("xmin").IsRowVersion();

        builder.HasMany(x => x.RefreshTokens)
            .WithOne()
            .HasForeignKey(x => x.SessionId)
            .HasConstraintName("fk_refresh_tokens_user_sessions_session_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.RefreshTokens)
            .HasField("_refreshTokens")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");

        builder.HasKey(x => x.Id).HasName("pk_refresh_tokens");

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new RefreshTokenId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.SessionId)
            .HasConversion(id => id.Value, value => new UserSessionId(value));

        builder.Property(x => x.ReplacedByTokenId)
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? new RefreshTokenId(value.Value) : null);

        builder.Property(x => x.TokenHash)
            .HasColumnType("bytea")
            .IsRequired();

        builder.HasIndex(x => x.TokenHash)
            .IsUnique()
            .HasDatabaseName("uq_refresh_tokens_token_hash");

        builder.HasIndex(x => x.SessionId)
            .HasDatabaseName("ix_refresh_tokens_session_id");
    }
}

internal sealed class SecurityEventConfiguration : IEntityTypeConfiguration<SecurityEvent>
{
    public void Configure(EntityTypeBuilder<SecurityEvent> builder)
    {
        builder.ToTable("security_events", t =>
            t.HasCheckConstraint(
                "ck_security_events_event_type",
                "event_type IN ('UserRegistered', 'LoginSucceeded', 'LoginFailed', 'AccountLockedOut', 'SessionRefreshed', 'RefreshTokenReuseDetected', 'LoggedOut', 'PasswordChanged', 'SessionsRevoked', 'RoleAssigned', 'PasswordResetRequested', 'PasswordResetCompleted')"));

        builder.HasKey(x => x.Id).HasName("pk_security_events");

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new SecurityEventId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.EventType).HasConversion<string>().HasMaxLength(50).IsRequired();

        builder.Property(x => x.UserId)
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? new UserId(value.Value) : null);

        builder.Property(x => x.SessionId)
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? new UserSessionId(value.Value) : null);

        builder.Property(x => x.IpAddress).HasColumnType("inet");
        builder.Property(x => x.UserAgent).HasMaxLength(SecurityEvent.MaxUserAgentLength);
        builder.Property(x => x.CorrelationId).HasMaxLength(SecurityEvent.MaxCorrelationIdLength);
        builder.Property(x => x.Metadata).HasColumnType("jsonb");

        builder.HasIndex(x => new { x.UserId, x.OccurredAt })
            .HasDatabaseName("ix_security_events_user_id_occurred_at");

        builder.HasIndex(x => new { x.EventType, x.OccurredAt })
            .HasDatabaseName("ix_security_events_event_type_occurred_at");
    }
}

internal sealed class PasswordResetTokenConfiguration : IEntityTypeConfiguration<PasswordResetToken>
{
    public void Configure(EntityTypeBuilder<PasswordResetToken> builder)
    {
        builder.ToTable("password_reset_tokens");

        builder.HasKey(x => x.Id).HasName("pk_password_reset_tokens");

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new PasswordResetTokenId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.UserId)
            .HasConversion(id => id.Value, value => new UserId(value));

        builder.Property(x => x.TokenHash)
            .HasColumnType("bytea")
            .IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .HasConstraintName("fk_password_reset_tokens_users_user_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.TokenHash)
            .IsUnique()
            .HasDatabaseName("uq_password_reset_tokens_token_hash");

        builder.HasIndex(x => new { x.UserId, x.ExpiresAt })
            .HasDatabaseName("ix_password_reset_tokens_user_id_expires_at");
    }
}
