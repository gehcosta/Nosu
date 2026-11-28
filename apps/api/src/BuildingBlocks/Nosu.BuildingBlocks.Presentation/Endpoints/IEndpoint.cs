using Microsoft.AspNetCore.Routing;

namespace Nosu.BuildingBlocks.Presentation.Endpoints;

public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
