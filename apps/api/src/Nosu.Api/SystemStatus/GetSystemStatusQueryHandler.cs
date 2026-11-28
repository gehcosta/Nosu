using Nosu.BuildingBlocks.Application.Messaging;
using Nosu.SharedKernel;

namespace Nosu.Api.SystemStatus;

internal sealed class GetSystemStatusQueryHandler(TimeProvider timeProvider)
    : IQueryHandler<GetSystemStatusQuery, SystemStatusResponse>
{
    public ValueTask<Result<SystemStatusResponse>> Handle(
        GetSystemStatusQuery query,
        CancellationToken cancellationToken)
    {
        var response = new SystemStatusResponse("ok", "v1", timeProvider.GetUtcNow());
        return ValueTask.FromResult(Result.Success(response));
    }
}
