using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Application.Abstractions;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    UserId? UserId { get; }

    Guid? SessionId { get; }

    string? Email { get; }
}
