using Microsoft.AspNetCore.Identity;
using Timelimit.Application.Contracts.Auth;
using Timelimit.Domain.Identity;
using Timelimit.Domain.Shared.Constants;

namespace Timelimit.Authentication.Services;

public class IdentityAuthGateway(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    RoleManager<ApplicationRole> roleManager) : IIdentityAuthGateway
{
    public async Task<bool> UserNameExistsAsync(string userName, CancellationToken cancellationToken = default)
        => await userManager.FindByNameAsync(userName) is not null;

    public async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
        => await userManager.FindByEmailAsync(email) is not null;

    public async Task<IdentityOperationResult> CreateUserAsync(
        string userName,
        string email,
        string fullName,
        string password,
        string role,
        CancellationToken cancellationToken = default)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = userName,
            Email = email,
            FullName = fullName,
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            var errorCode = AuthConstants.ErrorCodes.RegistrationFailed;
            if (createResult.Errors.Any(e => e.Code.Contains("DuplicateUserName", StringComparison.OrdinalIgnoreCase)))
            {
                errorCode = AuthConstants.ErrorCodes.DuplicateUsername;
            }
            else if (createResult.Errors.Any(e => e.Code.Contains("DuplicateEmail", StringComparison.OrdinalIgnoreCase)))
            {
                errorCode = AuthConstants.ErrorCodes.DuplicateEmail;
            }

            var validationErrors = createResult.Errors
                .GroupBy(e => e.Code)
                .ToDictionary(g => g.Key, g => g.Select(x => x.Description).ToArray());

            return new IdentityOperationResult(
                Succeeded: false,
                ErrorCode: errorCode,
                ErrorMessage: string.Join(" ", createResult.Errors.Select(e => e.Description)),
                ValidationErrors: validationErrors);
        }

        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new ApplicationRole
            {
                Id = Guid.NewGuid(),
                Name = role,
                Description = $"{role} role"
            });
        }

        var roleResult = await userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            return new IdentityOperationResult(
                Succeeded: false,
                ErrorCode: AuthConstants.ErrorCodes.RegistrationFailed,
                ErrorMessage: "User created, but failed to assign default role.");
        }

        var dto = await MapUserAsync(user);
        return new IdentityOperationResult(Succeeded: true, User: dto);
    }

    public async Task<PasswordVerificationResult> VerifyPasswordAsync(
        string userNameOrEmail,
        string password,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByNameAsync(userNameOrEmail)
            ?? await userManager.FindByEmailAsync(userNameOrEmail);

        if (user is null)
        {
            return new PasswordVerificationResult(PasswordCheckOutcome.InvalidCredentials);
        }

        if (!user.IsActive)
        {
            return new PasswordVerificationResult(PasswordCheckOutcome.Disabled);
        }

        var signInResult = await signInManager.CheckPasswordSignInAsync(
            user,
            password,
            lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            return new PasswordVerificationResult(
                PasswordCheckOutcome.LockedOut,
                LockoutEndUtc: user.LockoutEnd);
        }

        if (!signInResult.Succeeded)
        {
            return new PasswordVerificationResult(PasswordCheckOutcome.InvalidCredentials);
        }

        var dto = await MapUserAsync(user);
        return new PasswordVerificationResult(PasswordCheckOutcome.Success, User: dto);
    }

    public async Task<CurrentUserDto?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        return user is null ? null : await MapUserAsync(user);
    }

    public async Task<bool> IsUserActiveAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        return user is { IsActive: true };
    }

    private async Task<CurrentUserDto> MapUserAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return new CurrentUserDto(
            user.Id,
            user.UserName ?? string.Empty,
            user.Email ?? string.Empty,
            user.FullName,
            roles.ToList());
    }
}
