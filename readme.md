# mymanager

[![License: MIT](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)
[![.NET 8](https://img.shields.io/badge/.NET-8.0-512bd4.svg)](https://dotnet.microsoft.com/download/dotnet/8.0)

`mymanager` is a Windows console application that puts two tools behind one command:

- **winget** installs, upgrades, and deploys whole software packs silently.
- **BCU-console.exe** (Bulk Crap Uninstaller) removes applications together with the leftover
  files and registry entries BCU can find.

Everything runs from a single portable executable, validates every external process exit code,
and reports failures instead of hiding them. Output is rendered with
[Spectre.Console](https://spectreconsole.net/): a compact help page, styled status lines,
default-border tables, and a selection prompt when an uninstall name is ambiguous, while winget
and BCU output still streams live.

## Requirements

- Windows 10 or 11 with App Installer (`winget`) available on `PATH`.
- The .NET 8 SDK to build from source. The published executable is self-contained.
- Bulk Crap Uninstaller 6.3 or later is optional: `uninstall` installs it with winget when it is
  missing.

## Getting started

Build the portable executable with the command in
[Building the portable executable](#building-the-portable-executable), then run:

```powershell
.\publish\mymanager.exe help
```

## Commands

Command names are case-insensitive. `-h` and `--help` are aliases for `help`, and `--version`
prints the version.

### `install <winget-id>`

Silently installs one package. Exactly one argument is accepted.

```powershell
.\publish\mymanager.exe install Microsoft.PowerToys
```

Runs:

```text
winget install --id Microsoft.PowerToys --exact --silent --accept-package-agreements --accept-source-agreements
```

A package that is already installed is treated as success.

### `upgrade`

Silently installs every available update.

```powershell
.\publish\mymanager.exe upgrade
```

Runs:

```text
winget upgrade --all --silent --accept-package-agreements --accept-source-agreements
```

When winget reports that no upgrade is applicable, that is treated as success.

### `pack [json_path]`

Installs every package listed in a JSON pack file, one at a time, with progress output and a
per-package result summary. The default path is `pack.json` in the current directory.

```powershell
.\publish\mymanager.exe pack
.\publish\mymanager.exe pack C:\packs\workstation.json
```

Pack file format:

```json
{
  "packages": [
    "Microsoft.PowerToys",
    "7zip.7zip",
    "Notepad++.Notepad++"
  ]
}
```

`packages` must be a non-empty array of winget ids. A missing file, malformed JSON, or empty list
is rejected before anything is installed. A failed package does not stop the run; the command
exits with code `2` if any package failed.

### `uninstall [--dry-run] [--any] <app_name>`

Uninstalls an installed application and cleans up its leftovers with Bulk Crap Uninstaller.

```powershell
.\publish\mymanager.exe uninstall "Notepad++"
.\publish\mymanager.exe uninstall --dry-run "Google Chrome"
.\publish\mymanager.exe uninstall --any "notepad"
```

The command:

1. Locates `BCU-console.exe` in `BCU\` next to `mymanager.exe` first, then in
   `%ProgramFiles%\BCUninstaller\BCU-console.exe`.
2. If BCU is missing, asks for permission to install `Klocman.BulkCrapUninstaller` with winget.
   With no interactive input available it installs BCU automatically.
3. Lists installed applications through BCU and resolves the name against their display names:
   an exact, case-insensitive match is required by default. `--any` also accepts a unique
   case-insensitive substring. An ambiguous match opens a selection prompt; ambiguity in a
   non-interactive run is an error.
4. Writes a temporary `.bcul` uninstall list that matches the selected display name exactly.
5. Runs `BCU-console.exe uninstall <list>.bcul /Q /U /J=VeryGood`, plus `/N` in a dry run:
   quiet uninstallers, unattended mode, and VeryGood-confidence leftover cleanup of files and
   registry entries.
6. After a real uninstall, lists the installed applications again and fails if the name is still
   present.
7. Deletes the temporary list file.

`--dry-run` runs BCU's preview mode (`/N`): it reports what would be removed and deletes nothing.
`--any` restores substring matching when the exact display name is inconvenient.

> **Warning:** an uninstall without `--dry-run` is permanent. The selected application is printed
> before BCU runs, but there is no second confirmation because the command itself is the request.

## Exit codes

| Code | Meaning |
| ---- | ------- |
| `0`  | Success |
| `1`  | Invalid command line or an invalid package id |
| `2`  | The operation failed (winget, BCU, or the pack file) |
| `3`  | A required tool or file is missing |

Winget and BCU exit codes are shown in the error message when they are non-zero.

## Timeouts

A child process that runs too long is killed together with its process tree, and the command exits
`2`:

| Operation | Limit |
| --------- | ----- |
| `BCU-console list` | 2 minutes |
| `uninstall --dry-run` | 5 minutes |
| `winget install` and `winget upgrade` | 30 minutes |
| A real BCU uninstall | 60 minutes |

## BCU discovery and installation

`uninstall` needs `BCU-console.exe` and the dependency files that ship with it. Either let
`mymanager` install BCU with winget, or place a portable BCU folder at `BCU\` beside
`mymanager.exe`. Copy the whole folder, not only `BCU-console.exe`.

## Continuous integration

[`.github/workflows/build.yml`](.github/workflows/build.yml) runs on every push to `main` and on
every pull request, and can also be started manually. It builds the solution with warnings as
errors, runs the tests and collects coverage, publishes the portable executable, and uploads
`mymanager.exe` as the `mymanager-<version>-win-x64` artifact. It also smoke-tests the published
executable and uploads the coverage report as the `coverage` artifact. Download both from the
Artifacts section of the workflow run.

## Documentation

- [architecture.md](architecture.md) — components, command flows, and design decisions.
- [contributing.md](contributing.md) — development setup and the change workflow.
- [changelog.md](changelog.md) — notable changes.
- [code_of_conduct.md](code_of_conduct.md) — community standards.
- [security.md](security.md) — how to report a vulnerability.
- [AGENTS.md](AGENTS.md) — guidance for AI coding agents working in this repository.

## License

MIT. See [LICENSE](LICENSE).

## Building the portable executable

From the repository root, with the .NET 8 SDK installed:

```powershell
dotnet publish src/MyManager/MyManager.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish
```

The result is `publish\mymanager.exe`: one self-contained executable for Windows x64 that runs
without a .NET installation. The `.pdb` file published next to it is only useful for debugging.
