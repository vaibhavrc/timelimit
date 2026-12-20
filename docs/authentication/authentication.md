# Feature Spec: Authentication (Login, Register & Remember Me)

- **Feature Slug:** `authentication`
- **Status:** In Planning
- **Owner:** Team
- **Created:** 2026-12-20
- **Last Updated:** 2026-12-20

## 1. Overview
Extends the baseline OpenIddict 7.10.1 + ASP.NET Core Identity 10.0.16 setup with full **Register**, **Login** (username or email), **Remember Me**, **Token Refresh**, **Logout**, and **Current User** flows for the Angular 21 SPA, following Clean Architecture and SOLID principles.

## 2. Goals & Non-Goals
### Goals
- Provide Angular 21 `/auth/login` and `/auth/register` views backed by `/api/auth/*` endpoints.
- Enforce exact username and password rules on both backend (DTO + Identity validator) and frontend (reactive form validators).
- Issue real OpenIddict-validated JWT access tokens and persisted, revocable OpenIddict refresh tokens (`OpenIddictTokens`).
- Support **Remember Me**:
  - Checked: 30-day refresh token issued; tokens persisted in `localStorage`.
  - Unchecked: no refresh token issued (1-hour access token only); token stored in `sessionStorage`.
- Allow login with either **username** or **email**.
- Auto-login immediately after successful registration (assigns default `User` role).
- Enable ASP.NET Core Identity account lockout: **5 failed attempts → 15-minute lockout**.
- Provide Angular `authService` (signals-based state), `authInterceptor` (Bearer header + silent refresh on `401`), `authGuard`, `guestGuard`, and header logout control.

### Non-Goals
- Email confirmation / verification link flow (skipped for v1).
- Forgot-password / reset-password flow.
- External OAuth/social logins (Google, Microsoft, GitHub).
- Two-factor authentication (2FA / MFA).
- Admin user management UI or hardcoded admin seed credentials.
- Production X.509 certificate provisioning (still uses dev certificates in Development; replace before deploying).

## 3. User Stories & Acceptance Criteria
- **US-1 (Register):** As a new user, I want to register with a username, email, full name, and password so that I am immediately signed in.
  - [ ] Rejects usernames shorter than 8 or longer than 50 characters, or containing whitespace.
  - [ ] Rejects passwords outside 8–16 characters or missing uppercase, lowercase, digit, or symbol from `@ - .`, or containing any other symbol/whitespace.
  - [ ] Rejects mismatched `confirmPassword`, duplicate username, or duplicate email with clear validation errors.
  - [ ] Assigns the `User` role and returns an `AuthResponseDto` (auto-login).
- **US-2 (Login & Remember Me):** As a returning user, I want to log in with either my username or email and choose "Remember me".
  - [ ] Succeeds with valid username or email + password; fails with generic invalid-credentials message when wrong.
  - [ ] `rememberMe = true`: issues a 1-hour access token + 30-day refresh token, persisted in `localStorage`.
  - [ ] `rememberMe = false`: issues a 1-hour access token only (no refresh token), stored in `sessionStorage`.
  - [ ] Locks the account for 15 minutes after 5 consecutive failed attempts and returns `423 Locked` (`account_locked`).
- **US-3 (Refresh & Logout):** As an authenticated user, I want my session to renew smoothly when remembered and end cleanly on logout.
  - [ ] `POST /api/auth/refresh` validates and rotates the refresh token (revokes old token, issues new access + refresh token).
  - [ ] `POST /api/auth/logout` revokes the refresh token in OpenIddict storage (if provided) and clears client storage.
  - [ ] `GET /api/auth/me` returns the authenticated user's profile and roles (requires valid Bearer token).
- **US-4 (Angular Auth UX):** As a user, I want responsive login/register pages with clear inline validation, loading states, error alerts, and logout.
  - [ ] `/auth/login` and `/auth/register` display live validation messages matching backend rules and disable submit while in flight.
  - [ ] `authInterceptor` attaches `Authorization: Bearer <token>` to API calls and attempts one refresh on `401` when a refresh token is stored.
  - [ ] `authGuard` protects authenticated routes and redirects unauthenticated visitors to `/auth/login`.
  - [ ] Authenticated shell displays the user's name/username and a Logout button.

## 4. Architectural Decisions
| Decision | Choice | Rationale |
| --- | --- | --- |
| Auth Flow | Angular UI → `/api/auth/*` backed by Identity + OpenIddict token issuance | Selected by user; clean SPA UX while retaining OpenIddict signing, validation, and persisted refresh tokens |
| Token Issuance | `ITokenIssuer` implemented by `OpenIddictTokenIssuer` in `Timelimit.Authentication` | Uses OpenIddict signing credentials (with `DisableAccessTokenEncryption()` for local validation interoperability) and persists/revokes refresh tokens via `IOpenIddictTokenManager` |
| Remember Me | Checked: 30-day refresh token + `localStorage`; Unchecked: 1-hour access token only + `sessionStorage` | Balances convenience and session-only security |
| Username Validation | 8–50 chars, any non-whitespace (`^\S{8,50}$`) | Matches user constraint; Identity `AllowedUserNameCharacters` set to empty string to avoid blocking allowed non-whitespace chars |
| Password Validation | 8–16 chars, ≥1 upper, ≥1 lower, ≥1 digit, ≥1 of `@ - .`, NO other symbols (`^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@\-.])[A-Za-z\d@\-.]{8,16}$`) | Matches exact user constraint; enforced via DTO DataAnnotations, Identity `StrictPasswordValidator`, and Angular validator |
| Login Identifier | Username **or** Email | Selected by user; checks `FindByNameAsync` then `FindByEmailAsync` |
| Post-Register UX | Auto-login immediately | Selected by user; returns `AuthResponseDto` directly from `POST /api/auth/register` |
| Email Confirmation | Skipped for v1 | Selected by user (`RequireConfirmedEmail = false`) |
| Account Lockout | 5 failed attempts → 15-minute lockout | Selected by user; configured on Identity `LockoutOptions` |
| Clean Architecture DI | `Timelimit.Authentication` references `Timelimit.Application.Contracts` | Zero circular dependencies; `Application` stays decoupled from Identity/EF/OpenIddict |

## 5. Layer-by-Layer Design

### 5.1 Domain Shared (`Timelimit.Domain.Shared`)
Update `Constants/AuthConstants.cs`:
- Validation:
  - `UsernameMinLength = 8`, `UsernameMaxLength = 50`, `UsernamePattern = @"^\S{8,50}$"`
  - `PasswordMinLength = 8`, `PasswordMaxLength = 16`, `PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@\-.])[A-Za-z\d@\-.]{8,16}$"`
  - `FullNameMaxLength = 200`, `EmailMaxLength = 256`
- Lifetimes & Lockout:
  - `AccessTokenLifetimeMinutes = 60`
  - `RefreshTokenLifetimeDays = 30`
  - `MaxFailedAccessAttempts = 5`
  - `LockoutDurationMinutes = 15`
- Error Codes (`AuthConstants.ErrorCodes`):
  - `InvalidCredentials`, `AccountLocked`, `AccountDisabled`, `DuplicateUsername`, `DuplicateEmail`, `RegistrationFailed`, `InvalidRefreshToken`, `PasswordMismatch`

### 5.2 Domain (`Timelimit.Domain`)
*No entity or schema changes.* Existing `ApplicationUser` and `ApplicationRole` already contain `UserName`, `Email`, `FullName`, `IsActive`, `CreatedAtUtc`, `LockoutEnd`, `AccessFailedCount`.

### 5.3 Application Contracts (`Timelimit.Application.Contracts`)
New folder `Auth/`:
- **DTOs:**
  - `RegisterRequestDto`: `UserName`, `Email`, `FullName`, `Password`, `ConfirmPassword`, `RememberMe` (default `false`) — decorated with validation attributes referencing `AuthConstants`.
  - `LoginRequestDto`: `UserNameOrEmail`, `Password`, `RememberMe` (default `false`).
  - `RefreshTokenRequestDto`: `RefreshToken`.
  - `LogoutRequestDto`: `RefreshToken?` (optional).
  - `CurrentUserDto`: `Id`, `UserName`, `Email`, `FullName`, `Roles`.
  - `AuthResponseDto`: `AccessToken`, `TokenType` (`"Bearer"`), `ExpiresAtUtc`, `RefreshToken?`, `RefreshTokenExpiresAtUtc?`, `RememberMe`, `User` (`CurrentUserDto`).
  - `IssuedTokenResult`: internal contract returned by `ITokenIssuer`.
- **Interfaces:**
  - `IAuthAppService`: `RegisterAsync`, `LoginAsync`, `RefreshAsync`, `LogoutAsync`, `GetCurrentUserAsync`.
  - `IIdentityAuthGateway`: focused abstraction over Identity user lookup/creation/password-check/lockout/role retrieval.
  - `ITokenIssuer`: `IssueTokensAsync(CurrentUserDto user, bool rememberMe, CancellationToken ct)`, `ValidateRefreshTokenAsync(string refreshToken, CancellationToken ct)`, `RevokeRefreshTokenAsync(string refreshToken, CancellationToken ct)`.
- **Exception:** `AuthException(string code, string message, int statusCode, IDictionary<string, string[]>? validationErrors = null)` in `Common/` (or `Auth/`) so `GlobalExceptionMiddleware` maps auth errors cleanly to `ApiErrorDto` with proper HTTP status codes (`400`, `401`, `403`, `409`, `423`).

### 5.4 Application (`Timelimit.Application`)
- `Auth/AuthAppService.cs` implementing `IAuthAppService`:
  - `RegisterAsync`: checks password confirmation, checks duplicate username/email (`409 Conflict`), creates user with `User` role via `IIdentityAuthGateway`, immediately calls `ITokenIssuer.IssueTokensAsync` (auto-login).
  - `LoginAsync`: resolves user by username or email, verifies active status (`403`), checks password with lockout tracking (`423` on lockout, `401` on invalid credentials), issues tokens respecting `rememberMe`.
  - `RefreshAsync`: validates & rotates refresh token via `ITokenIssuer` (revokes old token, fetches latest user profile/roles via `IIdentityAuthGateway`, issues new pair with `rememberMe = true`).
  - `LogoutAsync`: revokes provided refresh token if non-empty (idempotent).
  - `GetCurrentUserAsync`: retrieves current user profile + roles (`401`/`404` if missing or inactive).
- Register `services.AddScoped<IAuthAppService, AuthAppService>()` in `DependencyInjection.cs`.

### 5.5 Infrastructure (`Timelimit.Infrastructure`)
`N/A` — no external infrastructure adapters needed.

### 5.6 EFCore (`Timelimit.EFCore`)
*No new tables or migrations required.* Existing `InitialCreate` migration already includes ASP.NET Core Identity tables (`AspNetUsers` with lockout columns, `AspNetRoles`, etc.) and OpenIddict tables (`OpenIddictTokens`, `OpenIddictApplications`, `OpenIddictScopes`, `OpenIddictAuthorizations`).

### 5.7 Authentication (`Timelimit.Authentication`)
- Add project reference to `Timelimit.Application.Contracts` (no circular dependency).
- Update `Extensions/AuthenticationServiceCollectionExtensions.cs`:
  - Identity password policy: `RequiredLength = 8`, `RequireDigit = true`, `RequireLowercase = true`, `RequireUppercase = true`, `RequireNonAlphanumeric = true`.
  - Identity user policy: `RequireUniqueEmail = true`, `AllowedUserNameCharacters = string.Empty` (custom regex enforces non-whitespace 8–50 chars).
  - Identity lockout policy: `AllowedForNewUsers = true`, `MaxFailedAccessAttempts = 5`, `DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15)`.
  - Register `AddPasswordValidator<StrictPasswordValidator>()`.
  - OpenIddict Server: call `options.DisableAccessTokenEncryption()` and `options.SetAccessTokenLifetime(TimeSpan.FromMinutes(60))`, `options.SetRefreshTokenLifetime(TimeSpan.FromDays(30))` so tokens issued by `OpenIddictTokenIssuer` match OpenIddict validation seamlessly.
  - Register `IIdentityAuthGateway -> IdentityAuthGateway` and `ITokenIssuer -> OpenIddictTokenIssuer`.
- New files under `Services/`:
  - `StrictPasswordValidator.cs`: enforces max length 16, only `[A-Za-z\d@\-.]` allowed, and at least one symbol from `@ - .`.
  - `IdentityAuthGateway.cs`: wraps `UserManager<ApplicationUser>` and `SignInManager<ApplicationUser>` (uses `CheckPasswordSignInAsync(user, password, lockoutOnFailure: true)`).
  - `OpenIddictTokenIssuer.cs`:
    - Generates signed JWT access tokens using `OpenIddictServerOptions.SigningCredentials` (claims: `sub`, `name`, `email`, `full_name`, `role`, `scope`, `oi_tkn_id`, `iss`, `aud`).
    - For `rememberMe == true`: generates a cryptographically random opaque refresh token, hashes/stores it in `OpenIddictTokens` via `IOpenIddictTokenManager` (`Type = "refresh_token"`, `Status = Valid`, `ExpirationDate = UtcNow + 30 days`, `Subject = userId`, `Payload = metadata JSON`), and returns the raw token to the client.
    - For `rememberMe == false`: issues **no refresh token**.
    - Validates refresh token by looking up active token in `IOpenIddictTokenManager`, verifying status/expiration, revoking old token (`TryRevokeAsync`), and issuing a fresh pair on rotation.

### 5.8 API Endpoints (`Timelimit.Api`)
New `Controllers/AuthController.cs` (thin controller delegating to `IAuthAppService`):

| Method | Route | Auth Policy | Request DTO | Response DTO | Notes |
| --- | --- | --- | --- | --- | --- |
| `POST` | `/api/auth/register` | Anonymous | `RegisterRequestDto` | `201 Created` (`AuthResponseDto`) | Creates user with `User` role & auto-logs in |
| `POST` | `/api/auth/login` | Anonymous | `LoginRequestDto` | `200 OK` (`AuthResponseDto`) | Username or email + lockout + Remember Me |
| `POST` | `/api/auth/refresh` | Anonymous | `RefreshTokenRequestDto` | `200 OK` (`AuthResponseDto`) | Rotates persisted refresh token |
| `POST` | `/api/auth/logout` | Anonymous / Optional Bearer | `LogoutRequestDto` | `204 No Content` | Revokes refresh token if supplied |
| `GET` | `/api/auth/me` | `[Authorize]` | — | `200 OK` (`CurrentUserDto`) | Returns authenticated user profile & roles |

- Update `Middleware/GlobalExceptionMiddleware.cs` to handle `AuthException` (status code + `code` + `message` + `validationErrors`).

### 5.9 Angular Frontend (`angular/`)
- **`src/app/core/auth/`**:
  - `auth.models.ts`: TypeScript interfaces matching backend DTOs.
  - `auth.validators.ts`: Reusable validators for username (`8-50`, no whitespace), password (`8-16`, uppercase, lowercase, number, only `@ - .` symbols), and `confirmPassword` match.
  - `auth.service.ts`: Signals-based state (`user`, `isAuthenticated`, `isLoading`), `login()`, `register()`, `refresh()`, `logout()`, `loadCurrentUser()`, storage strategy (`localStorage` when `rememberMe = true`, `sessionStorage` when `rememberMe = false`).
  - `auth.interceptor.ts`: Functional `HttpInterceptorFn` adding `Authorization: Bearer <token>` to API requests and attempting a single refresh retry on `401` when a refresh token exists.
  - `auth.guard.ts`: `authGuard` (redirects unauthenticated users to `/auth/login`) and `guestGuard` (redirects authenticated users to `/`).
- **`src/app/features/auth/`**:
  - `login/login.component.{ts,html,scss}`: Username/Email input, Password input (with show/hide toggle), **Remember me** checkbox, link to Register, inline validation, error alert (including lockout feedback), loading state.
  - `register/register.component.{ts,html,scss}`: Username, Email, Full Name, Password (with live checklist for 8–16 chars, upper, lower, number, only `@ - .`), Confirm Password, **Remember me** checkbox (optional, unchecked by default), link to Login, auto-redirects home on success.
- **App wiring**:
  - `src/app/app.config.ts`: register `withInterceptors([authInterceptor])` on `provideHttpClient`.
  - `src/app/app.routes.ts`: `/auth/login` (`guestGuard`), `/auth/register` (`guestGuard`), `/` (simple protected welcome/session card displaying current user, session mode "Remembered" vs "Session only", and Logout button — or minimal home component).
  - `src/app/app.ts` / `app.html`: header displays Login/Register links when signed out, or user display name + Logout button when signed in.

## 6. Edge Cases & Error Handling
- **Whitespace in username:** Rejected by DTO regex and Angular validator (e.g., `"user name"` fails).
- **Disallowed password symbols:** e.g. `!`, `#`, `$`, `%`, `*`, spaces all fail validation with an explicit message listing allowed symbols (`@`, `-`, `.`).
- **Password length boundary:** 7 chars fails, 8 passes, 16 passes, 17 fails.
- **Account lockout:** After 5 consecutive failed logins, returns `423 Locked` with message showing remaining wait guidance; successful login resets failed count.
- **Inactive account (`IsActive == false`):** Returns `403 Forbidden` on login and refresh.
- **Expired or reused/revoked refresh token:** Returns `401 Unauthorized`; Angular clears stored auth state and redirects to `/auth/login`.
- **Duplicate registration race:** Handled cleanly via Identity error mapping → `409 Conflict`.
- **Browser reload:**
  - If logged in with `rememberMe = true`, tokens restore from `localStorage` across browser restarts.
  - If logged in with `rememberMe = false`, token restores from `sessionStorage` on tab reload and disappears when tab/browser closes.

## 7. Security & Performance Considerations
- Never log raw passwords or raw refresh tokens.
- Store only a SHA-256 hash of opaque refresh tokens in `OpenIddictTokens` (raw token returned once to client, rotated on every refresh).
- Use `CryptographicOperations.FixedTimeEquals` or lookup by hashed token key.
- Return a generic `"Invalid username/email or password."` error on failed login (do not leak whether the user exists).
- Validate `rememberMe` on backend so an unchecked login **never** receives a refresh token even if a client tries to call `/api/auth/refresh`.
- Note: `OpenIddict` local dev cert is used in Development; production requires persistent X.509 certificates.

## 8. Testing Strategy
- `dotnet build Timelimit.sln`
- `npm --prefix angular run build`
- Manual end-to-end verification (after `dotnet ef database update` on LocalDB):
  - Register with valid/invalid usernames and passwords (boundaries 7/8/16/17, symbol `!` vs `@ - .`).
  - Auto-login check after register + `GET /api/auth/me`.
  - Login with username, login with email, wrong password × 5 → verify `423 Locked`.
  - Login with Remember Me checked → confirm refresh token returned + stored in `localStorage` + `POST /api/auth/refresh` rotates token.
  - Login with Remember Me unchecked → confirm `refreshToken` is `null` + stored in `sessionStorage`.
  - Logout → confirm refresh token revoked and subsequent refresh returns `401`.

## 9. Files Owned by This Feature
- **Backend:**
  - `src/Timelimit.Domain.Shared/Constants/AuthConstants.cs`
  - `src/Timelimit.Domain/Identity/ApplicationUser.cs`
  - `src/Timelimit.Domain/Identity/ApplicationRole.cs`
  - `src/Timelimit.Application.Contracts/Auth/*`
  - `src/Timelimit.Application.Contracts/Common/AuthException.cs`
  - `src/Timelimit.Application/Auth/AuthAppService.cs`
  - `src/Timelimit.Application/DependencyInjection.cs`
  - `src/Timelimit.EFCore/Configurations/ApplicationUserConfiguration.cs`
  - `src/Timelimit.Authentication/Timelimit.Authentication.csproj`
  - `src/Timelimit.Authentication/Options/OpenIddictSettings.cs`
  - `src/Timelimit.Authentication/Extensions/AuthenticationServiceCollectionExtensions.cs`
  - `src/Timelimit.Authentication/Seeding/OpenIddictDataSeeder.cs`
  - `src/Timelimit.Authentication/Services/*`
  - `src/Timelimit.Api/Controllers/AuthController.cs`
  - `src/Timelimit.Api/Middleware/GlobalExceptionMiddleware.cs`
- **Frontend:**
  - `angular/src/app/core/auth/*`
  - `angular/src/app/features/auth/*`
  - `angular/src/app/app.config.ts`
  - `angular/src/app/app.routes.ts`
  - `angular/src/app/app.ts`
  - `angular/src/app/app.html`
  - `angular/src/app/app.scss`

## 10. Archive References
- Baseline setup: [2026-12-20-project-setup-plan.md](../../plan-archive/2026-12-20-project-setup-plan.md)
- *(Link to archived login/register plan once implemented)*

## 11. Change Log
| Date | Change | Plan Archive |
| --- | --- | --- |
| 2026-12-20 | Baseline OpenIddict + Identity scaffolding created | [2026-12-20-project-setup-plan.md](../../plan-archive/2026-12-20-project-setup-plan.md) |
| 2026-12-20 | Updated spec for Login, Register, Remember Me, validation rules, lockout, and Angular UI | *(pending approval)* |
