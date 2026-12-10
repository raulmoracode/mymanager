# Contributing

Thanks for considering a change. This document covers the development setup, the change workflow,
and the checks a contribution is expected to pass.

By participating you agree to follow the [code of conduct](code_of_conduct.md). Contributions are
accepted under the [MIT license](LICENSE).

## Requirements

- Windows 10 or 11 with `winget` available on `PATH`.
- The [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
- Git. A GitHub account is needed to open issues and pull requests.

## Build and run

```powershell
dotnet build src/MyManager/MyManager.csproj -c Release
dotnet test MyManager.sln -c Release
dotnet run --project src/MyManager/MyManager.csproj -- help
dotnet run --project src/MyManager/MyManager.csproj -- pack
```

To reproduce the shipped portable binary:

```powershell
dotnet publish src/MyManager/MyManager.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish
```

## Continuous integration

Every pull request and every push to `main` runs
[`.github/workflows/build.yml`](.github/workflows/build.yml), which builds the solution, runs the
tests, and publishes the executable. A failing build or test blocks review. The produced
`mymanager-<version>-win-x64` artifact contains `mymanager.exe` and can be downloaded from the
workflow run.

## Change workflow

Every change goes through an issue, a branch, and a pull request. Nothing is committed directly to
`main`.

1. **Open an issue** describing the problem or the feature, with reproduction steps or acceptance
   criteria when relevant.
2. **Create a branch** from an up-to-date `main`, named `<type>/<issue-number>-<slug>`, for example
   `fix/12-pack-summary` or `feat/3-json-output`.
3. **Commit** on the branch using Conventional Commits with the same type prefix as the issue.
4. **Open a pull request** that references the issue with `Closes #N` and states what changed, how
   it was verified, and any risk.

Allowed type prefixes: `feat`, `fix`, `hotfix`, `bugfix`, `refactor`, `chore`, `docs`, `test`,
`style`, `perf`, `build`, `ci`, `revert`, `release`, `spike`, `experiment`.

Keep one logical change per branch. Do not mix refactors, formatting sweeps, or dependency bumps
into an unrelated fix.

## Code guidelines

- Target `net8.0`; nullable reference types are enabled and warnings should stay at zero.
- Use file-scoped namespaces and the existing file layout. `Program.cs` owns argument parsing and
  presentation, `PackFile` owns pack validation, and each `Bcu*` helper owns one concern.
- Start external processes through `IProcessRunner`. Never build a command string by concatenating
  arguments.
- Check every child process exit code. Expected failures either throw
  `AppException(message, exitCode)` or return `false` so the caller can map them to a documented
  exit code; a failed operation must never be reported as success.
- Render output through `Ui`/Spectre.Console with Spectre's default styling, write console output
  as UTF-8, escape values written as markup, and send errors to stderr with an `error:` prefix.
- The approved third-party dependencies are Spectre.Console for the CLI and the xUnit packages in
  `tests/MyManager.Tests`. Anything else needs a justification in the pull request.

## Verification

Run the build and the commands that exercise your change:

```powershell
dotnet test MyManager.sln -c Release
dotnet build src/MyManager/MyManager.csproj -c Release
.\src\MyManager\bin\Release\net8.0\mymanager.exe help
.\src\MyManager\bin\Release\net8.0\mymanager.exe pack does-not-exist.json
```

Expected results: the test suite passes, the build reports no warnings or errors, `help` exits
`0`, and the missing pack file exits `3` with an error message.

Avoid verification that changes the machine. Do not uninstall real applications or upgrade system
packages just to test a change; use a package id that does not exist to exercise winget's failure
path instead.

Add a test in `tests/MyManager.Tests` for every behavior change that can be checked without
invoking winget or BCU for real; `IProcessRunner` and the extracted BCU helpers exist for that. The
pull request must state which commands were run and what they printed. If a check could not be run,
say so.

## Documentation

A change to a command, flag, default, exit code, or file layout must update `readme.md`,
`architecture.md`, and `changelog.md` in the same pull request. Outdated documentation is a defect.
