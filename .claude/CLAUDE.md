# CLAUDE.md

Run NuGet restores, dotnet build, etc. with -p:NuGetAudit=false

## Code Conventions

**C#:**
- `Async` suffix for async methods
- No abbreviations; meaningful lambda params (not `x`)
- 4-space indent, no regions, minimal comments
- `Find*` returns collections; `Get*` returns single object
- Tests: NUnit 4 — use `[TestCase]` to reduce duplication where sensible (Shouldly for assertions, Moq for mocks, bUnit for Blazor components)
- Tests: Test method naming should follow [MethodName]_Given[TestParameters]_[ExpectedResult]
- Always use braces on `if` statements — IDE0011 is enforced as a build error, not a warning

**SQL:**
- UPPERCASE keywords
- 2-space indentation

