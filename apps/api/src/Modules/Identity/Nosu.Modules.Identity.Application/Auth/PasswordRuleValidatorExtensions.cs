using FluentValidation;
using FluentValidation.Results;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain;
using Nosu.Modules.Identity.Domain.Users;

namespace Nosu.Modules.Identity.Application.Auth;

public static class PasswordRuleValidatorExtensions
{
    public static IRuleBuilderOptionsConditions<T, string> MustSatisfyPasswordPolicy<T>(
        this IRuleBuilder<T, string> ruleBuilder,
        ICommonPasswordList commonPasswordList)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(commonPasswordList);

        return ruleBuilder.Custom((password, context) =>
        {
            var policyErrors = PasswordPolicy.Evaluate(password);
            foreach (var error in policyErrors)
            {
                context.AddFailure(new ValidationFailure(context.PropertyPath, error.Description)
                {
                    ErrorCode = error.Code,
                });
            }

            if (!string.IsNullOrEmpty(password) && commonPasswordList.IsCommon(password))
            {
                context.AddFailure(new ValidationFailure(
                    context.PropertyPath,
                    IdentityErrors.Password.TooCommon.Description)
                {
                    ErrorCode = IdentityErrors.Password.TooCommon.Code,
                });
            }
        });
    }
}
