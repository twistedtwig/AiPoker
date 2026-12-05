# CLAUDE.md

Run NuGet restores, dotnet build, etc. with -p:NuGetAudit=false

Claude's builds go to `artifacts/claude/` (bin and obj per project), not the projects' own `bin/`/`obj/`: `Directory.Build.props` switches on artifacts output when `CLAUDECODE=1`. Those folders belong to the user's Visual Studio on Windows; never build into them or delete them.

## Code Conventions

**C#:**
- `Async` suffix for async methods
- No abbreviations; meaningful lambda params (not `x`)
- 4-space indent, no regions, minimal comments
- Method naming: anything returning a single item (including a nullable one) is `Get*`; anything returning multiple items (a collection, page or list wrapper) is `Find*`. When a type needs both a throwing and a nullable single lookup, use `GetX` and `GetXOrDefault`
- Tests: NUnit 4 — use `[TestCase]` to reduce duplication where sensible (Shouldly for assertions, Moq for mocks, bUnit for Blazor components)
- Tests: Test method naming should follow [MethodName]_Given[TestParameters]_[ExpectedResult]
- Always use braces on `if` statements — IDE0011 is enforced as a build error, not a warning
- One public type per file (classes, records, interfaces, enums, structs); the file name matches the type name
- Don't put multiple types in one file. A type used only by one class should be nested inside it, usually as `private`
- Group related types in their own folder (and matching namespace) rather than in a shared file

**SQL:**
- UPPERCASE keywords
- 2-space indentation

