using System.Reflection;
using FluentValidation;
using Mediator;
using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Application.Behaviors;

public sealed class ValidationPipelineBehavior<TMessage, TResponse>(
    IEnumerable<IValidator<TMessage>> validators)
    : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
    where TResponse : Result
{
    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken)
    {
        var validatorList = validators as IValidator<TMessage>[] ?? [.. validators];
        if (validatorList.Length == 0)
        {
            return await next(message, cancellationToken);
        }

        var context = new ValidationContext<TMessage>(message);
        var results = await Task.WhenAll(
            validatorList.Select(v => v.ValidateAsync(context, cancellationToken)));

        var errors = results
            .Where(r => !r.IsValid)
            .SelectMany(r => r.Errors)
            .Select(f => Error.Validation(f.ErrorCode ?? f.PropertyName, f.ErrorMessage))
            .ToArray();

        if (errors.Length == 0)
        {
            return await next(message, cancellationToken);
        }

        var validationError = new ValidationError(errors);
        return CreateFailureResult(validationError);
    }

    private static TResponse CreateFailureResult(ValidationError validationError)
    {
        if (typeof(TResponse) == typeof(Result))
        {
            return (TResponse)Result.Failure(validationError);
        }

        var valueType = typeof(TResponse).GetGenericArguments()[0];
        var failureMethod = typeof(Result)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(m => m.Name == nameof(Result.Failure) && m.IsGenericMethodDefinition)
            .MakeGenericMethod(valueType);

        return (TResponse)failureMethod.Invoke(null, [validationError])!;
    }
}
