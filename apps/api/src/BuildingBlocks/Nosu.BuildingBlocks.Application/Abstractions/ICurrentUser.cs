using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Application.Abstractions;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    UserId? UserId { get; }

    string? Email { get; }
}
