namespace Nosu.Modules.Identity.Contracts;

public interface IPermissionCatalog
{
    Task<IReadOnlyList<string>> GetPermissionCodesByRoleAsync(
        string roleCode,
        CancellationToken cancellationToken = default);
}
