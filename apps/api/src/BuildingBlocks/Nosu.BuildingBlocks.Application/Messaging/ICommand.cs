using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Application.Messaging;

public interface ICommand : Mediator.ICommand<Result>;

public interface ICommand<TResponse> : Mediator.ICommand<Result<TResponse>>;
