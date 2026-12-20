using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Timelimit.Domain.Identity;
using Timelimit.Domain.Shared.Constants;

namespace Timelimit.Authentication.Services;

public partial class StrictPasswordValidator : IPasswordValidator<ApplicationUser>
{
    [GeneratedRegex(AuthConstants.Validation.PasswordPattern, RegexOptions.CultureInvariant)]
    private static partial Regex PasswordRegex();

    public Task<IdentityResult> ValidateAsync(
        UserManager<ApplicationUser> manager,
        ApplicationUser user,
        string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return Task.FromResult(IdentityResult.Failed(new IdentityError
            {
                Code = "PasswordRequired",
                Description = "Password is required."
            }));
        }

        var errors = new List<IdentityError>();

        if (password.Length < AuthConstants.Validation.PasswordMinLength ||
            password.Length > AuthConstants.Validation.PasswordMaxLength)
        {
            errors.Add(new IdentityError
            {
                Code = "PasswordLength",
                Description = $"Password must be between {AuthConstants.Validation.PasswordMinLength} and {AuthConstants.Validation.PasswordMaxLength} characters."
            });
        }

        if (!PasswordRegex().IsMatch(password))
        {
            errors.Add(new IdentityError
            {
                Code = "PasswordPolicy",
                Description = "Password must contain at least 1 uppercase letter, 1 lowercase letter, 1 number, and 1 symbol from @, -, ., with no other symbols or spaces."
            });
        }

        return Task.FromResult(errors.Count == 0
            ? IdentityResult.Success
            : IdentityResult.Failed([.. errors]));
    }
}
