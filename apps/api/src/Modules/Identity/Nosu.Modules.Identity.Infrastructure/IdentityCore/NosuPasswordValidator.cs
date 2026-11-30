using Microsoft.AspNetCore.Identity;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain;
using Nosu.Modules.Identity.Domain.Users;

namespace Nosu.Modules.Identity.Infrastructure.IdentityCore;

internal sealed class NosuPasswordValidator(ICommonPasswordList commonPasswordList)
    : IPasswordValidator<User>
{
    public Task<IdentityResult> ValidateAsync(
        UserManager<User> manager,
        User user,
        string? password)
    {
        var policyErrors = PasswordPolicy.Evaluate(password);
        var identityErrors = policyErrors
            .Select(e => new IdentityError { Code = e.Code, Description = e.Description })
            .ToList();

        if (!string.IsNullOrEmpty(password) && commonPasswordList.IsCommon(password))
        {
            identityErrors.Add(new IdentityError
            {
                Code = IdentityErrors.Password.TooCommon.Code,
                Description = IdentityErrors.Password.TooCommon.Description,
            });
        }

        return Task.FromResult(
            identityErrors.Count == 0
                ? IdentityResult.Success
                : IdentityResult.Failed([.. identityErrors]));
    }
}
