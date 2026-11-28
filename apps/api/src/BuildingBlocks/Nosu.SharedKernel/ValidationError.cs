namespace Nosu.SharedKernel;

public sealed record ValidationError(IReadOnlyList<Error> Errors)
    : Error(
        "General.Validation",
        "One or more validation errors occurred.",
        ErrorType.Validation)
{
    public static ValidationError FromResults(IEnumerable<Result> results) =>
        new([.. results.Where(r => r.IsFailure).Select(r => r.Error)]);
}
