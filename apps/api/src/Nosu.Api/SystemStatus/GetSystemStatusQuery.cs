using Nosu.BuildingBlocks.Application.Messaging;

namespace Nosu.Api.SystemStatus;

public sealed record GetSystemStatusQuery : IQuery<SystemStatusResponse>;
