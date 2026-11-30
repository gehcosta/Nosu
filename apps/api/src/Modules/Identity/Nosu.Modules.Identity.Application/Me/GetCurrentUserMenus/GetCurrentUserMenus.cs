using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.BuildingBlocks.Application.Messaging;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain;
using Nosu.Modules.Identity.Domain.Authorization;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Application.Me.GetCurrentUserMenus;

public sealed record GetCurrentUserMenusQuery : IQuery<IReadOnlyList<MenuItemNode>>;

public sealed record MenuItemNode(
    string Code,
    string LabelKey,
    string? Route,
    string? Icon,
    MenuPlacement Placement,
    IReadOnlyList<MenuItemNode> Children);

public sealed class GetCurrentUserMenusQueryHandler(
    ICurrentUser currentUser,
    IPermissionProvider permissionProvider,
    IMenuReader menuReader)
    : IQueryHandler<GetCurrentUserMenusQuery, IReadOnlyList<MenuItemNode>>
{
    public async ValueTask<Result<IReadOnlyList<MenuItemNode>>> Handle(
        GetCurrentUserMenusQuery query,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId)
        {
            return Result.Failure<IReadOnlyList<MenuItemNode>>(IdentityErrors.Auth.InvalidCredentials);
        }

        var permissions = await permissionProvider.GetPermissionsAsync(userId, cancellationToken);
        var activeMenus = await menuReader.GetActiveMenusAsync(cancellationToken);

        var tree = BuildTree(activeMenus, permissions);
        return Result.Success(tree);
    }

    internal static IReadOnlyList<MenuItemNode> BuildTree(
        IReadOnlyList<MenuItemReadModel> items,
        IReadOnlySet<string> permissions)
    {
        var activeItems = items
            .Where(i => i.IsActive &&
                (string.IsNullOrEmpty(i.RequiredPermissionCode) ||
                 permissions.Contains(i.RequiredPermissionCode)))
            .ToArray();

        var childrenByParent = activeItems
            .Where(i => i.ParentId.HasValue)
            .GroupBy(i => i.ParentId!.Value)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(x => x.SortOrder).ThenBy(x => x.Code, StringComparer.Ordinal).ToArray());

        var roots = activeItems
            .Where(i => !i.ParentId.HasValue)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Code, StringComparer.Ordinal);

        var result = new List<MenuItemNode>();
        foreach (var root in roots)
        {
            var node = BuildNode(root, childrenByParent);
            if (node is not null)
            {
                result.Add(node);
            }
        }

        return result;
    }

    private static MenuItemNode? BuildNode(
        MenuItemReadModel item,
        Dictionary<Guid, MenuItemReadModel[]> childrenByParent)
    {
        var children = new List<MenuItemNode>();
        if (childrenByParent.TryGetValue(item.Id, out var rawChildren))
        {
            foreach (var rawChild in rawChildren)
            {
                var childNode = BuildNode(rawChild, childrenByParent);
                if (childNode is not null)
                {
                    children.Add(childNode);
                }
            }
        }

        // Omit parent container without route if no visible children remain.
        if (string.IsNullOrWhiteSpace(item.Route) && children.Count == 0)
        {
            return null;
        }

        return new MenuItemNode(
            item.Code,
            item.LabelKey,
            item.Route,
            item.Icon,
            item.Placement,
            children);
    }
}
