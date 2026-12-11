# Module 1 (Foundation) - Delivery notes and Plan Amendment 01

Plan: Module_01_Foundation_Implementation_Plan v1.1 (approved 2026-12-07).
Reviewed commit: eacddcb (Plan Review: FAIL). This document accompanies the correction commit.

## 1. Owner decision NT-01 (no-throw rule) - F-02, option (a)

Owner instruction, given in chat while step S-02 was delivered (2026-12-08), quoted: "I do not have any throw code
in the project; all responses are Result or something that does not stop the application."

Decision: the project's own code contains no `throw` statements and no `Throw*` helper calls. Expected failures are
`Result` values. Exceptions raised by the framework or libraries (EF Core, SqlClient, ASP.NET Core, System.Text.Json)
are caught at the boundary and converted, or reach the global handler, which writes a safe 500 and never throws.
The rule is enforced by architecture test AR-10 (`NoThrowRules`).

Owner confirmation (to be filled in by the owner):  Approved by: ______________  Date: ____________

## 2. Contract changes caused by NT-01

| Plan contract (source) | Behavior now | Compensating control |
|---|---|---|
| `Result.Value` throws on failure; `Error` throws on success (C.1, U-02) | `TryGetValue`, `Match`, `GetValueOrDefault`; `Error` is `Error.None` on success | none needed: misuse cannot crash |
| `Result.Failure(null/empty code)` throws (U-03) | becomes failure `Common.Unexpected` | never turns into a fake success |
| `UtcDateTimeConverter` rejects Local/Unspecified (D.3-5, U-23) | converter normalizes (Local to UTC, Unspecified as UTC) | **`UtcKindGuard` in the unit of work blocks any non-UTC DateTime before the converter is reached** and returns a failure |
| `WritableEntityInterceptor` throws (D.3-12, 6.3) | suppresses the save, reports 0 rows | **the block is recorded on the context and the unit of work returns a failed Result**; modules cannot reach a DbContext (AR-03), so the unit of work is the only save path |
| `EntityAccessGuard` throws (U-21) | returns a verdict | the unit of work turns a violation into a failed Result |
| Executor with canceled token throws OperationCanceledException (10, U-29) | failure `Common.Cancelled`; the API answers 499 with no body | covered by API-19 |
| `Retryable` without justification throws (D.8, U-15) | failure `Common.Unexpected`, nothing executed | covered by U-15NT |
| `UuidV7IdGenerator(null)` throws (6.3, U-12) | **no fallback**: a null clock fails loudly on first use (NullReferenceException from the framework) | DI always supplies the clock |
| `IUnitOfWork.SaveChangesAsync` returns Task<int> and throws; `TrySaveAsync` (C.4, 6.2) | returns `Task<Result<int>>`; `TrySaveAsync` not needed | UoW tests |
| `ICurrentUser.RequireUserId` throws (6.2) | `GetUserId()` returns `Result<Guid>` | API-18 |

Residual (accepted by the owner when signing section 1): the framework still throws at startup when options are
invalid (`ValidateOnStart`, intentional fail-fast) and when the JSON binder rejects malformed input (converted to a 400).

## 3. Test IDs for rewritten tests (unique, one per plan test)

| Plan ID | Now | Tests |
|---|---|---|
| U-02 | U-02NT | ResultTests.TryGetValue_OnFailure_*, Error_OnSuccess_* |
| U-03 | U-03NT | ResultTests.Failure_NullError_*, Failure_EmptyCode_* |
| U-08 | U-08NT | UtcTimeTests.Normalize_NonUtcKind_ReturnsValidationFailure |
| U-12 | U-12NT | UuidV7IdGeneratorTests (null-clock fallback test removed) |
| U-14 | U-14NT | SqlErrorCatalogTests (problems list instead of throw) |
| U-15 | U-15NT | RetryPolicyTests.Retryable_WithoutJustification_RunsNothing |
| U-21 | U-21NT | EntityAccessGuardTests (verdict) and PersistenceGuardTests |
| U-23 | U-23NT | UtcDateTimeConverterTests and UtcKindGuard tests (PersistenceGuardTests) |
| U-29 | U-29NT | ProcedureExecutorTests.CanceledToken_* |
| (new) | AR-10 | NoThrowRules (the plan's AR-06 stays "controller authorization") |

## 4. Deviations from the plan (every one)

1. No-throw changes: section 2.
2. Trigger OUTPUT handling is a model post-pass in `OnModelCreating`, not an `IModelFinalizingConvention` (same effect, documented public API).
3. `ProblemDetailsFactory` is `NexusProblemDetailsFactory` (the MVC type has the same name).
4. `Permissions-Policy: geolocation=(), microphone=(), camera=()` (the plan's literal `()` is not a valid value).
5. No custom UTC JSON converter (a converter can only fail by throwing); DTOs use `DateTimeOffset` and `UtcTime.Normalize`.
6. Database tests are theories over the configured RCSI modes (static `DatabaseEnvironment`) instead of two collection fixtures with subclasses.
7. Unit-level API tests were added next to the host tests.
8. `IdempotencyKey`, `PagedRequest.MaxSortFields = 5`, optional sort direction, `Money` rejects more than 2 decimals.
9. The connect timeout is set in the connection string; the command timeout is applied per command.
10. `Program` pipeline adds `UserScopeMiddleware` (UserId scope, E.6) and a configurable body limit `Api:MaxRequestBodySizeBytes` (default 1 MB).
11. `ICorrelationIdSetter` (Application) added so the Api never references an Infrastructure type.
12. `NoThrowRules`, `Generate-TriggerCatalog.ps1`, `IsValidPositive`: unplanned additions, accepted in the review.
13. Solution format `.slnx` instead of `.sln`: accepted by the owner (sign here: ______).

## 5. Packages (F-14, as pinned in Directory.Packages.props)

Microsoft.AspNetCore.OpenApi 10.0.15, Microsoft.AspNetCore.Mvc.Testing 10.0.15, Microsoft.Data.SqlClient 6.1.8,
Microsoft.Extensions.TimeProvider.Testing 10.11.1, Microsoft.Extensions.Options.ConfigurationExtensions 10.0.15,
Microsoft.Extensions.Configuration.Binder 10.0.15, Microsoft.Extensions.DependencyInjection.Abstractions 10.0.15,
Swashbuckle.AspNetCore.SwaggerUI 10.2.1 (the only third-party package; UI only; approved by plan decision F-07).
The owner's restore and test run succeeded with these versions (536 tests executed).

## 6. Observations tracked

- F-10: ordering by `Expression<Func<T, object>>` is proven to translate to SQL ORDER BY/OFFSET by `SpecificationTranslationTests`
  (no database needed). OUTPUT-clause behavior on trigger tables stays unverified until Module 3's first write.
- PD-08 (GuestAccessTokenHash denial) awaits the owner's confirmation in the decision register.
