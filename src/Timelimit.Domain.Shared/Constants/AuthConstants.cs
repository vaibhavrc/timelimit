namespace Timelimit.Domain.Shared.Constants;

public static class AuthConstants
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string User = "User";
    }

    public static class Policies
    {
        public const string RequireAdmin = "RequireAdmin";
        public const string RequireUser = "RequireUser";
    }

    public static class Scopes
    {
        public const string Api = "api";
    }

    public static class Clients
    {
        public const string AngularSpa = "timelimit-angular";
    }

    public static class Resources
    {
        public const string Api = "timelimit-api";
    }

    public static class Validation
    {
        public const int UsernameMinLength = 8;
        public const int UsernameMaxLength = 50;
        public const string UsernamePattern = @"^\S{8,50}$";

        public const int PasswordMinLength = 8;
        public const int PasswordMaxLength = 16;
        public const string AllowedPasswordSymbols = "@-.";
        public const string PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@\-.])[A-Za-z\d@\-.]{8,16}$";

        public const int FullNameMaxLength = 200;
        public const int EmailMaxLength = 256;
    }

    public static class TokenLifetimes
    {
        public const int AccessTokenMinutes = 60;
        public const int RefreshTokenDays = 30;
    }

    public static class Lockout
    {
        public const int MaxFailedAccessAttempts = 5;
        public const int DurationMinutes = 15;
    }

    public static class ErrorCodes
    {
        public const string InvalidCredentials = "invalid_credentials";
        public const string AccountLocked = "account_locked";
        public const string AccountDisabled = "account_disabled";
        public const string DuplicateUsername = "duplicate_username";
        public const string DuplicateEmail = "duplicate_email";
        public const string RegistrationFailed = "registration_failed";
        public const string InvalidRefreshToken = "invalid_refresh_token";
        public const string PasswordMismatch = "password_mismatch";
        public const string ValidationError = "validation_error";
    }
}
