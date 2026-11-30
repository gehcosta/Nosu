using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.BuildingBlocks.Application.Messaging;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Application.Me.GetCurrentUser;

public sealed record GetCurrentUserQuery : IQuery<CurrentUserReadModel>;

public sealed class GetCurrentUserQueryHandler(
    ICurrentUser currentUser,
    ICurrentUserReader currentUserReader)
    : IQueryHandler<GetCurrentUserQuery, CurrentUserReadModel>
{
    public async ValueTask<Result<CurrentUserReadModel>> Handle(
        GetCurrentUserQuery query,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId)
        {
            return Result.Failure<CurrentUserReadModel>(IdentityErrors.Auth.InvalidCredentials);
        }

        var profile = await currentUserReader.GetByIdAsync(userId, cancellationToken);
        return profile is null
            ? Result.Failure<CurrentUserReadModel>(IdentityErrors.User.NotFound)
            : Result.Success(profile);
    }
}
