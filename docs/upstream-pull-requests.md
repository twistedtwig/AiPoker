# Upstream pull requests

Both libraries are git submodules under `external/`, each checked out on a local branch `feature/dotnet10-upgrade` that **has not been pushed**. To raise the PRs:

```bash
cd external/hoh-Architecture   # or external/AutoValidator
git push -u origin feature/dotnet10-upgrade
gh pr create --base master --title "<title below>" --body-file <(sed -n '/^### PR body/,/^---/p' ../../docs/upstream-pull-requests.md)
```

Once merged and published to NuGet, aiPoker can swap the `ProjectReference`s for `PackageReference`s and drop the submodules.

---

## hoh-Architecture — "Upgrade to .NET 10 and add redaction, audit context and replay"

12 commits, 81 files, all framework projects build with 0 warnings, 51 new NUnit tests.

### PR body

**Why:** the framework didn't build on case-sensitive file systems, mixed EF Core 8/9 and .NET 8/10, and logged every command verbatim, passwords included.

**Build and platform**
- Renamed project folders and files to consistent `HoH.Architecture.*` casing. Project references pointed at `HoH.Architecture.CQRS` while the folder was `hoh.architecture.CQRS`, which breaks on Linux and macOS.
- Everything targets net10.0 with EF Core / Microsoft.Extensions 10.
- Replaced `Microsoft.AspNetCore.Http.Abstractions 2.3.0` with the `Microsoft.AspNetCore.App` framework reference, and removed the `Microsoft.IdentityModel.Tokens` dependency.

**Bug fixes**
- `CommandQueryExecutor` logged `commandHandlerType.GetType()`. That recorded the wrong type and threw a NullReferenceException when the handler couldn't be located.
- The `error` field was never filled in, and the logger dereferenced a null `HandlerType`.
- Times came from `DateTime.Now`; they now come from an injectable `TimeProvider`.
- Only the connection string from the `AddHohArchitecture(options => ...)` action was ever applied. The whole action now runs first and bindings override it.
- `CreateDatabaseRunMigrations` called `EnsureCreated`, which blocks migrations. It now calls `Migrate()` when migrations exist.
- `UseHohArchitecture` no longer throws a NullReferenceException when no logging DbContext is registered.
- Handler scanning registered every interface a handler implemented (e.g. `IDisposable`) and included abstract types. It now registers only handler interfaces on concrete types, supports any lifetime and tolerates partially loadable assemblies.
- The logger no longer opens a transaction for a single insert.

**Features**
- `[SensitiveData]` on command/query properties: the logged JSON shows `***REDACTED***`.
- `ICommandQueryContextProvider`: optional actor id, actor type, account id and correlation id, stored in four new nullable log columns. Includes a migration.
- `ItemType` is logged as `Namespace.Type, Assembly` so rows can be deserialised. `LoggedTypeName.Resolve` also reads old rows.
- `ICommandReplayer` re-executes a logged command (redacted values can't be replayed).
- `CommandResultWithGuidId`.
- `HohArchitectureOptions.RunLoggingMigrationsOnStartup` (default `true`, unchanged behaviour).

**Breaking changes**
- Project and package folder names changed casing. The scaffolding namespace is kept as `HoH.Architecture.scaffolding.Extensions` for compatibility.
- A missing handler now throws `InvalidOperationException` instead of `ArgumentNullException`.

**Known limitations, left for later**
- A `LoggingDbContext` subclass can't be used with `EntityFrameworkCommandQueryLogger`, and migrations hard-code the table name.
- An exception from the logger in the executor's `finally` block still masks the handler's exception.

---

## AutoValidator — "1.0.0: .NET 10, nullable, DI package, new validators and bug fixes"

8 commits; library builds for net10.0 and netstandard2.0 with 0 warnings; 179 library tests + 9 DI tests.

### PR body

**Why:** the last release targeted netcoreapp2.2 and .NET Framework 4.x and couldn't be consumed from modern projects without warnings.

**Targets and tooling**
- `net10.0;netstandard2.0` with nullable annotations.
- Removed the netcoreapp2.2 and net45/46/472 targets, the NCrunch file and the old MVC examples (≈70k lines of bundled jQuery/Bootstrap).
- Tests are now on net10.0 with NUnit 4 and Shouldly (FluentAssertions 8 has a commercial licence).
- One small console example; the solution is now `AutoValidator.slnx`.

**New**
- `AutoValidator.Extensions.DependencyInjection`: `services.AddAutoValidator(assemblies)` or `AddAutoValidator(cfg => ...)`. It registers `AutoValidation`, `IValidatorFactory`, open-generic `IClassValidator<T>` and `IValidator`.
- New validators:
  - `IsNotEmpty(Guid)` and `IsNotEmpty(Guid?)`;
  - `LengthBetween(string, min, max)`;
  - `MinValue` for long and decimal;
  - `MaxValue` for int, long and decimal.
- `ValidationResult` changes:
  - it serialises cleanly as an API response: `{ "success": false, "errors": { "name": ["..."] } }`;
  - new `Failure(property, message)` and `Merge(other)`;
  - `AddError` now marks the result failed;
  - `new ValidationResult()` defaults to success.

**Bug fixes**
- Custom `ForMember` rules threw instead of returning an error when the predicate failed.
- Shared validators stored the last error message in a field, so concurrent use could report another call's error.
- `Ignore()` was only detected when the lambda parameter was named `exp`.
- `Validator.Validate()` results shared the validator's own error dictionary, so later calls changed earlier results.
- Default messages are now looked up by method name instead of signature strings.

**Breaking changes**
- Dropped targets: netcoreapp2.2, net45, net46, net472.
- Removed the unused public members `ErrorMessageFormat` and `FormatObjectArgs`.
- `AddError` now sets `Success = false`.
