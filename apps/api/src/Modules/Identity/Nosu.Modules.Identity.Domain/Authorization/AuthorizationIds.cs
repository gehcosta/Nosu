namespace Nosu.Modules.Identity.Domain.Authorization;

public readonly record struct RoleId(Guid Value)
{
    public static RoleId Empty => new(Guid.Empty);

    public static RoleId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

public readonly record struct PermissionId(Guid Value)
{
    public static PermissionId Empty => new(Guid.Empty);

    public static PermissionId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

public readonly record struct MenuItemId(Guid Value)
{
    public static MenuItemId Empty => new(Guid.Empty);

    public static MenuItemId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

public readonly record struct UserRoleId(Guid Value)
{
    public static UserRoleId Empty => new(Guid.Empty);

    public static UserRoleId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

public readonly record struct RolePermissionId(Guid Value)
{
    public static RolePermissionId Empty => new(Guid.Empty);

    public static RolePermissionId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
