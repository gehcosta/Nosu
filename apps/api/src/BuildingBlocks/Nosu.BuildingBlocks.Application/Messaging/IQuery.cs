using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Application.Messaging;

public interface IQuery<TResponse> : Mediator.IQuery<Result<TResponse>>;
