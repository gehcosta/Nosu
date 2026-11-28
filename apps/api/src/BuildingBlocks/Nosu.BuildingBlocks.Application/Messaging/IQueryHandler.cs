using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Application.Messaging;

public interface IQueryHandler<in TQuery, TResponse>
    : Mediator.IQueryHandler<TQuery, Result<TResponse>>
    where TQuery : IQuery<TResponse>;
