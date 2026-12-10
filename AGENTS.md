# Agent guide

Working notes for AI coding agents (and humans) changing this repository.

## What this project is

`mymanager` is a .NET 8 console application for Windows. It wraps `winget` for installation,
upgrades, and software packs, and `BCU-console.exe` (Bulk Crap Uninstaller) for unattended
uninstallation with leftover cleanup. It is a single executable with no libraries of its own.

## Commands

```powershell
dotnet build MyManager.sln -c Release
dotnet test MyManager.sln -c Release
dotnet run --project src/MyManager/MyManager.csproj -- help
dotnet publish src/MyManager/MyManager.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish
```

CI (`.github/workflows/build.yml`) builds the solution, runs the tests, and publishes the
executable on every pull request and push to `main`, uploading `mymanager.exe` as a versioned
artifact.

Tests live in `tests/MyManager.Tests` and are expected to stay green. Add a test for every
behavior change that can be checked without invoking winget or BCU for real; `IProcessRunner` and
the extracted BCU helpers exist for that. Never verify a change by uninstalling real applications
or upgrading system packages; use a nonexistent package id to exercise the winget failure path.

## Layout

| File | Responsibility |
| ---- | -------------- |
| `src/MyManager/Program.cs` | Argument parsing, usage, pack orchestration, summaries, exit codes. |
| `src/MyManager/PackFile.cs` | Pack JSON reading and validation. |
| `src/MyManager/PackageId.cs` | Package id validation. |
| `src/MyManager/WingetRunner.cs` | winget command lines and exit-code handling. |
| `src/MyManager/BcuRunner.cs` | BCU discovery/install, listing, selection, uninstall orchestration. |
| `src/MyManager/BcuLocator.cs` | `BCU-console.exe` discovery. |
| `src/MyManager/BcuApplication.cs` | BCU JSON list model and parser. |
| `src/MyManager/AppNameMatcher.cs` | Exact-then-substring name matching. |
| `src/MyManager/UninstallListWriter.cs` | `.bcul` uninstall list generation. |
| `src/MyManager/ProcessRunner.cs` | `IProcessRunner`, process start/wait/capture. |
| `src/MyManager/AppException.cs` | `AppException`, `ExitCodes`. |
| `src/MyManager/Ui.cs` | Spectre.Console output helpers. |
| `tests/MyManager.Tests/` | xUnit tests. |
| `MyManager.sln` | Solution with the app and test projects. |
| `pack.json` | Sample pack file; default path for the `pack` command. |
| `.github/workflows/build.yml` | CI build, publish, and artifact upload. |
| `*.md` | User and contributor documentation. |

## Conventions

- Target `net8.0`; nullable reference types are enabled. Keep the build free of warnings.
- Use file-scoped namespaces and the existing naming and file layout.
- Start processes through `IProcessRunner`; never concatenate arguments into a string.
- Check every child process exit code. Expected failures either throw `AppException(message, exitCode)`
  or return `false` so the caller can map them to a documented exit code. A failed operation must
  never be reported as success.
- Treat two winget codes as expected states only: `0x8A150061` (already installed) and
  `0x8A15002B` (no applicable update). Everything else is a failure.
- Render output through `Ui`/Spectre.Console with Spectre's default styling, write console output
  as UTF-8, escape values written as markup, and keep errors on stderr with an `error:` prefix.
- The approved third-party dependencies are Spectre.Console for the CLI and the xUnit packages in
  `tests/MyManager.Tests`. Anything else needs an approved reason.
- Do not add configuration files, abstractions, or options that the requirements do not need.

## Documentation must stay in sync

Any change to a command, flag, default, exit code, file layout, or external tool behavior must be
reflected in `readme.md`, `architecture.md`, and `changelog.md` in the same pull request. Outdated
documentation is a defect.

## Git and licensing

- Work on a branch, never on `main`, and open a pull request. Follow
  [contributing.md](contributing.md).
- Do not commit `bin/`, `obj/`, `publish/`, or `artifacts/`.
- `.opencode/opencode.json` is committed on purpose. Keep it free of credentials and
  machine-specific paths.
- The project is MIT licensed. Contributions are accepted under the same license.

## Safety

`uninstall` is destructive. Do not run it as an exploratory command, and do not silence its
selected-application output. When changing `BcuRunner`, preserve the exact-by-default matching,
the `--any` opt-in, and the non-interactive refusal on ambiguity.
