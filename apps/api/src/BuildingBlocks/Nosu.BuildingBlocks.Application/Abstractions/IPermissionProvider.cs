using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Application.Abstractions;

public interface IPermissionProvider
{
    Task<IReadOnlySet<string>> GetPermissionsAsync(
        UserId userId,
        CancellationToken cancellationToken = default);
}
