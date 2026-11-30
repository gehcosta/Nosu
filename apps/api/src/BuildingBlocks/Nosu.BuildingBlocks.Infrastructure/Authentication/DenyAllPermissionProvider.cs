using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Infrastructure.Authentication;

internal sealed class DenyAllPermissionProvider : IPermissionProvider
{
    private static readonly IReadOnlySet<string> _empty = new HashSet<string>(StringComparer.Ordinal);

    public Task<IReadOnlySet<string>> GetPermissionsAsync(
        UserId userId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_empty);
}
