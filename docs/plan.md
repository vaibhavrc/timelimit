# Implementation Plan: Login, Register & Remember Me

- **Feature Spec:** [`authentication.md`](./authentication/authentication.md)
- **Status:** Approved
- **Created:** 2026-12-20
- **Approved On:** 2026-12-20
- **Implemented On:** —

## 1. Summary
Implement end-to-end **Login**, **Register**, **Remember Me**, **Token Refresh**, **Logout**, and **Current User** flows using ASP.NET Core Identity + OpenIddict token issuance/validation on the .NET 10 backend, standalone Angular 21 auth views/services/guards/interceptor on the frontend, and a new backend `tests/` xUnit project (`tests/Timelimit.Tests`) containing unit and integration tests driven by the factual Acceptance Criteria below.

## 2. Clarifications & Architectural Decisions
| # | Question | User Answer / Decision |
| --- | --- | --- |
| 1 | OpenIddict auth flow | Angular Login/Register UI calling custom `/api/auth/login` & `/api/auth/register` backed by ASP.NET Core Identity + OpenIddict token issuance (access + refresh tokens) |
| 2 | Remember Me behavior | Checked: 30-day refresh token + `localStorage`; Unchecked: no refresh token (1-hour access token only) + `sessionStorage` |
| 3 | Registration & login behaviors | Collect Email & Full Name (+ Confirm Password on UI); allow login with Username or Email; auto-login immediately after registration; skip email confirmation for v1 |
| 4 | Username & password rules | Username: 8–50 chars, any non-whitespace (`^\S{8,50}$`); Password: 8–16 chars, ≥1 uppercase, ≥1 lowercase, ≥1 number, ≥1 symbol from `@ - .`, ONLY `@ - .` allowed as symbols |
| 5 | Security & Angular UX | Enable lockout (5 failed attempts = 15-min lockout), plus `/auth/login`, `/auth/register` Angular routes, auth guard/interceptor, and logout |
| 6 | Testing & Migration policy | Create `tests` project (`tests/Timelimit.Tests`) with backend unit & integration tests based on `AC-*` facts; rerun on failure until green before updating docs; never apply migrations without explicit user approval |

## 3. Acceptance Criteria (Factual Test Basis)
> Derived directly from the user's prompts and confirmed answers. Every unit and integration test in `tests/Timelimit.Tests` MUST reference the applicable `AC-*` ID(s) as facts.

### Username Validation
- **AC-01:** A username with fewer than 8 characters (e.g., `user123`, length 7) is rejected during registration.
- **AC-02:** A username with 8 to 50 non-whitespace characters (including letters, digits, or non-whitespace symbols like `john.doe!` or `user_1234`) is accepted during registration.
- **AC-03:** A username longer than 50 characters is rejected during registration.
- **AC-04:** A username containing any whitespace (space, tab, newline) is rejected during registration.

### Password Validation
- **AC-05:** A password shorter than 8 characters (e.g., `Ab1@xyz`, length 7) is rejected.
- **AC-06:** A password longer than 16 characters (e.g., `Ab1@abcdef1234567`, length 17) is rejected.
- **AC-07:** A password between 8 and 16 characters containing at least 1 uppercase letter, 1 lowercase letter, 1 digit, and 1 symbol from `@`, `-`, `.` (with no other symbols or whitespace) is accepted (e.g., `Abcdef1@`, `Abcdef1-`, `Abcdef1.`, `A1b2c3d4@-.12345`).
- **AC-08:** A password missing an uppercase letter is rejected (e.g., `abcdef1@`).
- **AC-09:** A password missing a lowercase letter is rejected (e.g., `ABCDEF1@`).
- **AC-10:** A password missing a digit is rejected (e.g., `Abcdefg@`).
- **AC-11:** A password missing any symbol from `@`, `-`, `.` is rejected (e.g., `Abcdef12`).
- **AC-12:** A password containing any symbol other than `@`, `-`, `.` (e.g., `!`, `#`, `$`, `%`, `*`, `_`, or space) is rejected — even if it also contains `@`, `-`, or `.` (e.g., `Abcdef1!`, `Abcdef1@!`, `Abc ef1@`).

### Registration & Auto-Login
- **AC-13:** Registration requires `userName`, `email`, `fullName`, `password`, and matching `confirmPassword`; mismatched `confirmPassword`, duplicate username, or duplicate email is rejected (`400` / `409`).
- **AC-14:** Successful registration assigns the `User` role, skips email confirmation (user can authenticate immediately), and returns `201 Created` with a valid access token and user details (auto-login).

### Login, Lockout & Remember Me
- **AC-15:** A registered user can log in with either their **username** OR their **email** and receives `200 OK` with a Bearer access token (`expiresAtUtc` ≈ +60 minutes) and `user` profile.
- **AC-16:** Invalid login credentials fail with `401 Unauthorized` and a generic error message; an inactive user (`IsActive == false`) fails with `403 Forbidden`.
- **AC-17:** After **5 consecutive failed login attempts**, the account is locked for **15 minutes** and returns `423 Locked` (`account_locked`).
- **AC-18:** When `rememberMe == true`, login/register returns a **30-day refresh token** persisted (hashed) in OpenIddict storage; on the Angular client, tokens are stored in `localStorage`.
- **AC-19:** When `rememberMe == false`, login/register returns `refreshToken = null` and `refreshTokenExpiresAtUtc = null` (access token only, 60-minute lifetime); on the Angular client, the token is stored in `sessionStorage`.

### Token Refresh, Logout & Current User
- **AC-20:** `POST /api/auth/refresh` with a valid refresh token issues a new access token + new refresh token and **revokes the old refresh token** (reusing the old token fails with `401 Unauthorized`).
- **AC-21:** `POST /api/auth/logout` revokes the supplied refresh token so subsequent refresh attempts return `401 Unauthorized`.
- **AC-22:** `GET /api/auth/me` returns `401 Unauthorized` without a valid Bearer token, and returns `200 OK` with `id`, `userName`, `email`, `fullName`, and `roles` with a valid Bearer token.

## 4. Layer-by-Layer Implementation Checklist

### Domain Shared (`src/Timelimit.Domain.Shared`)
- [ ] Extend `Constants/AuthConstants.cs` with username/password regex & length constants, token lifetimes (`60` min access / `30` days refresh), lockout constants (`5` attempts / `15` min), and `ErrorCodes`.

### Application Contracts (`src/Timelimit.Application.Contracts`)
- [ ] Create `Common/AuthException.cs` carrying `Code`, `Message`, `StatusCode`, and optional `ValidationErrors`.
- [ ] Create `Auth/AuthDtos.cs` (`RegisterRequestDto`, `LoginRequestDto`, `RefreshTokenRequestDto`, `LogoutRequestDto`, `CurrentUserDto`, `AuthResponseDto`, `IssuedTokenResult`).
- [ ] Create `Auth/IAuthAppService.cs`, `Auth/IIdentityAuthGateway.cs`, and `Auth/ITokenIssuer.cs`.

### Application (`src/Timelimit.Application`)
- [ ] Create `Auth/AuthAppService.cs` implementing `IAuthAppService` (register + auto-login, login by username/email + lockout, refresh token rotation, logout revocation, current user lookup).
- [ ] Register `IAuthAppService -> AuthAppService` in `DependencyInjection.cs`.

### Authentication (`src/Timelimit.Authentication`)
- [ ] Add `<ProjectReference>` to `Timelimit.Application.Contracts` in `Timelimit.Authentication.csproj` (no cycles).
- [ ] Create `Services/StrictPasswordValidator.cs` enforcing 8–16 length, required upper/lower/digit, and only `@ - .` symbols (with at least one required).
- [ ] Create `Services/IdentityAuthGateway.cs` wrapping `UserManager<ApplicationUser>` and `SignInManager<ApplicationUser>` (lockout enabled).
- [ ] Create `Services/OpenIddictTokenIssuer.cs` issuing JWT access tokens using OpenIddict signing credentials and persisting SHA-256-hashed opaque refresh tokens in `OpenIddictTokens` via `IOpenIddictTokenManager` (only when `rememberMe = true`, with rotation & revocation).
- [ ] Update `Extensions/AuthenticationServiceCollectionExtensions.cs` (password options, `AllowedUserNameCharacters = string.Empty`, lockout options, `StrictPasswordValidator`, OpenIddict lifetimes + `DisableAccessTokenEncryption()`, DI registrations for `IIdentityAuthGateway` and `ITokenIssuer`).

### API (`src/Timelimit.Api`)
- [ ] Update `Middleware/GlobalExceptionMiddleware.cs` to map `AuthException` to `ApiErrorDto` with proper HTTP status code (`400`/`401`/`403`/`409`/`423`).
- [ ] Create thin `Controllers/AuthController.cs` exposing `POST /api/auth/register`, `POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/logout`, `GET /api/auth/me`.

### Tests (`tests/Timelimit.Tests`) — New Project
- [ ] Create xUnit test project `tests/Timelimit.Tests/Timelimit.Tests.csproj` (`net10.0`) and add it to `Timelimit.sln`.
- [ ] Add references to `Timelimit.Domain.Shared`, `Timelimit.Domain`, `Timelimit.Application.Contracts`, `Timelimit.Application`, `Timelimit.Authentication`, `Timelimit.EFCore`, and `Timelimit.Api`.
- [ ] Add packages: `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.EntityFrameworkCore.InMemory` (or SQLite in-memory so relational/OpenIddict queries run without mutating LocalDB).
- [ ] **Unit Tests (`tests/Timelimit.Tests/Unit/`):**
  - `StrictPasswordValidatorTests.cs` — verifies `AC-05` through `AC-12` (exact boundaries & disallowed symbols).
  - `UsernameValidationTests.cs` — verifies `AC-01` through `AC-04` (length boundaries, whitespace, non-whitespace symbols).
  - `AuthAppServiceTests.cs` — verifies `AC-13` through `AC-22` (mocked/fake `IIdentityAuthGateway` & `ITokenIssuer`: register auto-login, duplicate checks, login by username/email, inactive user, lockout, `rememberMe` true vs false, refresh rotation, logout revocation, `me`).
- [ ] **Integration Tests (`tests/Timelimit.Tests/Integration/`):**
  - `AuthApiFactory.cs` — `WebApplicationFactory<Program>` configured with isolated in-memory database (no LocalDB mutation during tests) and test OpenIddict dev keys.
  - `AuthEndpointsIntegrationTests.cs` — end-to-end HTTP tests covering `AC-01`..`AC-22`: register validation failures, valid register + auto-login (`201`), duplicate register (`409`), login via username & email (`200`), invalid login (`401`), 5 failed attempts → `423 Locked`, `rememberMe = true` returns 30-day refresh token, `rememberMe = false` returns `null` refresh token, `/api/auth/refresh` rotates & revokes old token, `/api/auth/logout` revokes token, `/api/auth/me` requires Bearer token (`401` without, `200` with).

### Angular (`angular/`)
- [ ] Create `src/app/core/auth/auth.models.ts`.
- [ ] Create `src/app/core/auth/auth.validators.ts` (username, strict password + requirement checks, password match).
- [ ] Create `src/app/core/auth/auth.service.ts` (signals state, `localStorage`/`sessionStorage` split for Remember Me, login/register/refresh/logout/me).
- [ ] Create `src/app/core/auth/auth.interceptor.ts` (Bearer token header + single refresh retry on `401`).
- [ ] Create `src/app/core/auth/auth.guard.ts` (`authGuard` and `guestGuard`).
- [ ] Create `src/app/features/auth/login/login.component.{ts,html,scss}`.
- [ ] Create `src/app/features/auth/register/register.component.{ts,html,scss}` with live password checklist.
- [ ] Create minimal protected home/session view `src/app/features/home/home.component.{ts,html,scss}` showing signed-in user and session persistence mode.
- [ ] Wire `authInterceptor` in `src/app/app.config.ts`, routes in `src/app/app.routes.ts`, and auth header/logout controls in `src/app/app.{ts,html,scss}`.

## 5. Planned File Changes
| Action | Path | Purpose |
| --- | --- | --- |
| Modify | `Timelimit.sln` | Add `tests/Timelimit.Tests` |
| Modify | `src/Timelimit.Domain.Shared/Constants/AuthConstants.cs` | Validation regexes, lifetimes, lockout, error codes |
| Create | `src/Timelimit.Application.Contracts/Common/AuthException.cs` | Structured auth error exception |
| Create | `src/Timelimit.Application.Contracts/Auth/AuthDtos.cs` | Auth request/response DTOs & validation |
| Create | `src/Timelimit.Application.Contracts/Auth/IAuthAppService.cs` | Application service contract |
| Create | `src/Timelimit.Application.Contracts/Auth/IIdentityAuthGateway.cs` | Identity abstraction (DIP) |
| Create | `src/Timelimit.Application.Contracts/Auth/ITokenIssuer.cs` | OpenIddict token issuance abstraction (DIP) |
| Create | `src/Timelimit.Application/Auth/AuthAppService.cs` | Auth use-case orchestration |
| Modify | `src/Timelimit.Application/DependencyInjection.cs` | Register `IAuthAppService` |
| Modify | `src/Timelimit.Authentication/Timelimit.Authentication.csproj` | Add ref to `Application.Contracts` |
| Create | `src/Timelimit.Authentication/Services/StrictPasswordValidator.cs` | Exact 8–16 / `@-.` password validator |
| Create | `src/Timelimit.Authentication/Services/IdentityAuthGateway.cs` | ASP.NET Core Identity adapter |
| Create | `src/Timelimit.Authentication/Services/OpenIddictTokenIssuer.cs` | OpenIddict JWT + persisted refresh token issuer |
| Modify | `src/Timelimit.Authentication/Extensions/AuthenticationServiceCollectionExtensions.cs` | Identity lockout/rules, OpenIddict config, DI |
| Modify | `src/Timelimit.Api/Middleware/GlobalExceptionMiddleware.cs` | Handle `AuthException` cleanly |
| Create | `src/Timelimit.Api/Controllers/AuthController.cs` | Thin `/api/auth/*` endpoints |
| Modify | `src/Timelimit.Api/Program.cs` | Expose `public partial class Program { }` for `WebApplicationFactory<Program>` |
| Create | `tests/Timelimit.Tests/Timelimit.Tests.csproj` | xUnit backend test project |
| Create | `tests/Timelimit.Tests/Unit/StrictPasswordValidatorTests.cs` | Unit tests for `AC-05`..`AC-12` |
| Create | `tests/Timelimit.Tests/Unit/UsernameValidationTests.cs` | Unit tests for `AC-01`..`AC-04` |
| Create | `tests/Timelimit.Tests/Unit/AuthAppServiceTests.cs` | Unit tests for `AC-13`..`AC-22` |
| Create | `tests/Timelimit.Tests/Integration/AuthApiFactory.cs` | Isolated integration test host |
| Create | `tests/Timelimit.Tests/Integration/AuthEndpointsIntegrationTests.cs` | Integration tests for `AC-01`..`AC-22` |
| Create | `angular/src/app/core/auth/auth.models.ts` | Auth DTO interfaces |
| Create | `angular/src/app/core/auth/auth.validators.ts` | Reactive form validators |
| Create | `angular/src/app/core/auth/auth.service.ts` | Auth state & storage (`localStorage`/`sessionStorage`) |
| Create | `angular/src/app/core/auth/auth.interceptor.ts` | Bearer header + refresh retry |
| Create | `angular/src/app/core/auth/auth.guard.ts` | Route protection guards |
| Create | `angular/src/app/features/auth/login/login.component.{ts,html,scss}` | Login page with Remember Me |
| Create | `angular/src/app/features/auth/register/register.component.{ts,html,scss}` | Register page with live password rules |
| Create | `angular/src/app/features/home/home.component.{ts,html,scss}` | Protected landing page showing user/session info |
| Modify | `angular/src/app/app.config.ts` | Register `authInterceptor` |
| Modify | `angular/src/app/app.routes.ts` | Add `/auth/login`, `/auth/register`, guarded `/` |
| Modify | `angular/src/app/app.{ts,html,scss}` | Header auth links & Logout button |
| Modify | `docs/architecture.md` | Note `Authentication -> Application.Contracts` reference and `tests/` project (updated only after tests pass) |

## 6. Verification & Migration Gate
- [ ] `dotnet build Timelimit.sln` (0 errors)
- [ ] `dotnet test Timelimit.sln` — all unit and integration tests pass (if any fail, fix code/tests and rerun until green)
- [ ] `npm --prefix angular run build` (0 errors)
- [ ] **Migration Required?** **No** — existing `InitialCreate` migration already includes ASP.NET Core Identity lockout columns and OpenIddict tables. (If any schema change unexpectedly becomes required, run all tests first, generate the migration only after tests pass, and ask the user for explicit approval before running `dotnet ef database update`.)

## 7. Approval Gate
- [x] **User explicitly approved this plan before any code changes began.**

## 8. Post-Implementation Archive Checklist (On Successful Test Run Only)
- [ ] Confirm all tests passed before updating any feature docs
- [ ] Move this file to `plan-archive/YYYY-MM-DD-authentication-plan.md`
- [ ] Update `docs/authentication/authentication.md` status to `Implemented`, record test results, and add archive link
- [ ] Update `docs/architecture.md` and `docs/README.md` feature index
