using System.Diagnostics.CodeAnalysis;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Domain.Authorization;

public sealed class Role : Entity<RoleId>
{
    public const string DefaultUserCode = "User";
    public const string SystemAdministratorCode = "SystemAdministrator";

    private readonly List<RolePermission> _rolePermissions = [];

    private Role()
    {
    }

    public Role(
        RoleId id,
        string code,
        RoleScope scope,
        string description,
        bool isSystem,
        DateTimeOffset createdAt)
        : base(id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        Code = code.Trim();
        Scope = scope;
        Description = description.Trim();
        IsSystem = isSystem;
        CreatedAt = createdAt;
    }

    public string Code { get; private set; } = string.Empty;

    public RoleScope Scope { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public bool IsSystem { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<RolePermission> RolePermissions => _rolePermissions.AsReadOnly();

    public Result EnsureCanBeDeleted() =>
        IsSystem
            ? Result.Failure(IdentityErrors.Role.SystemRoleProtected)
            : Result.Success();
}

[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "Domain entity per Nōsu ubiquitous language.")]
public sealed class Permission : Entity<PermissionId>
{
    private Permission()
    {
    }

    public Permission(
        PermissionId id,
        string code,
        string module,
        string description,
        DateTimeOffset createdAt)
        : base(id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(module);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        Code = code.Trim();
        Module = module.Trim();
        Description = description.Trim();
        CreatedAt = createdAt;
    }

    public string Code { get; private set; } = string.Empty;

    public string Module { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }
}

[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "Domain entity per Nōsu ubiquitous language.")]
public sealed class RolePermission : Entity<RolePermissionId>
{
    private RolePermission()
    {
    }

    public RolePermission(
        RolePermissionId id,
        RoleId roleId,
        PermissionId permissionId,
        DateTimeOffset createdAt)
        : base(id)
    {
        RoleId = roleId;
        PermissionId = permissionId;
        CreatedAt = createdAt;
    }

    public RoleId RoleId { get; private set; }

    public PermissionId PermissionId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}

public sealed class UserRole : Entity<UserRoleId>
{
    private UserRole()
    {
    }

    private UserRole(
        UserRoleId id,
        UserId userId,
        RoleId roleId,
        DateTimeOffset createdAt,
        UserId? createdBy)
        : base(id)
    {
        UserId = userId;
        RoleId = roleId;
        CreatedAt = createdAt;
        CreatedBy = createdBy?.Value;
    }

    public UserId UserId { get; private set; }

    public RoleId RoleId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid? CreatedBy { get; private set; }

    public static UserRole Create(
        UserId userId,
        RoleId roleId,
        DateTimeOffset createdAt,
        UserId? createdBy = null) =>
        new(UserRoleId.New(), userId, roleId, createdAt, createdBy);
}

public sealed class MenuItem : Entity<MenuItemId>
{
    private MenuItem()
    {
    }

    public MenuItem(
        MenuItemId id,
        MenuItemId? parentId,
        string code,
        string labelKey,
        string? route,
        string? icon,
        MenuPlacement placement,
        int sortOrder,
        PermissionId? requiredPermissionId,
        bool isActive)
        : base(id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(labelKey);

        ParentId = parentId;
        Code = code.Trim();
        LabelKey = labelKey.Trim();
        Route = string.IsNullOrWhiteSpace(route) ? null : route.Trim();
        Icon = string.IsNullOrWhiteSpace(icon) ? null : icon.Trim();
        Placement = placement;
        SortOrder = sortOrder;
        RequiredPermissionId = requiredPermissionId;
        IsActive = isActive;
    }

    public MenuItemId? ParentId { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public string LabelKey { get; private set; } = string.Empty;

    public string? Route { get; private set; }

    public string? Icon { get; private set; }

    public MenuPlacement Placement { get; private set; }

    public int SortOrder { get; private set; }

    public PermissionId? RequiredPermissionId { get; private set; }

    public bool IsActive { get; private set; }
}
