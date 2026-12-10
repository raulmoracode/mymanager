# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- GitHub Actions workflow (`.github/workflows/build.yml`) that builds the project, publishes the
  portable `win-x64` executable, and uploads `mymanager.exe` as the
  `mymanager-<version>-win-x64` artifact.
- `.opencode/opencode.json`, the shared agent harness configuration.
- `.gitattributes` that normalizes repository text files and checks them out with CRLF.
- `install <winget-id>` command: silent, exact winget install with automatic package and source
  agreement acceptance; an already-installed package counts as success.
- `upgrade` command: silent upgrade of all packages; "no applicable upgrade" counts as success.
- `pack [json_path]` command: installs every winget id from a JSON pack file one at a time with
  progress output and a per-package result summary.
- `uninstall <app_name>` command: locates or installs Bulk Crap Uninstaller, resolves the installed
  application by display name, and runs an unattended BCU uninstall with VeryGood-confidence
  leftover cleanup.
- `uninstall --dry-run` uses BCU's `/N` preview mode and removes nothing.
- `uninstall --any` opts into case-insensitive substring matching when no exact display name
  matches.
- `--version` prints the assembly version.
- Shared process runner with exit-code checks, documented application exit codes, and clean error
  messages for missing tools, invalid pack files, and failed child processes.
- Sample `pack.json`.
- MIT license, readme, architecture notes, changelog, contribution guide, code of conduct, security
  policy, and agent guidance.
- xUnit test project (`tests/MyManager.Tests`) covering pack validation, winget exit-code
  classification, BCU JSON parsing, name matching, `.bcul` generation, and BCU discovery.
- Solution file and a CI test step that runs the suite on every pull request and push to `main`.
- Spectre.Console-based CLI output: a compact help page, styled status lines, default-border
  tables, a confirmation prompt for installing BCU, and a selection prompt for ambiguous
  uninstall names.
- Project version metadata (`0.1.0`, authors, description, repository URL) and CI artifact naming
  that uses the project version.
- GitHub Actions pinned to commit SHAs.
- Issue forms (bug report, feature request), an issue chooser config, and a pull request template.

### Changed

- `uninstall` now requires an exact display-name match by default; substring matching moved behind
  `--any`. Scripts that relied on a substring match must pass `--any`.
- `install` reports `<id> is installed.` instead of `Installed <id>.`, so an already-installed
  package is not described as freshly installed.
- CI now builds with warnings as errors, pins the minimum SDK with `global.json`, collects
  coverage, and smoke-tests the published executable.
- Updated the test packages: `xunit` 2.9.3, `xunit.runner.visualstudio` 4.0.2,
  `Microsoft.NET.Test.Sdk` 18.13.0, and `coverlet.collector` 10.1.1.
- Corrected documentation inaccuracies: the ambiguous-name prompt, the BCU 6.3 or later
  requirement, the CI trigger scope, the `-h`/`--help` aliases, the failure-handling convention,
  and the versioned artifact name.
- Split `BcuRunner` into `BcuLocator`, `BcuApplicationList`, `AppNameMatcher`, and
  `UninstallListWriter`; extracted `PackFile`, `PackageId`, and `AppException`/`ExitCodes`;
  `ProcessRunner` now implements `IProcessRunner` so the logic can be unit tested.
- Moved the application project from the repository root to `src/MyManager/`; every documented
  build, run, and publish command now uses the new path.
- Extended `.gitignore` for `artifacts/` and stopped ignoring `.opencode/`.
- The whole CLI chrome now uses Spectre.Console's default styling (help, tables, prompts and
  diagnostics); console output is UTF-8 and errors stay on stderr.
- The main help page is a compact command list with a one-line exit-code summary.

### Fixed

- `uninstall` now exits with code `3` when Bulk Crap Uninstaller is missing, its installation is
  declined, or the winget installation fails, matching the documented meaning of exit code `3`.
- Application names in the ambiguous-name prompt are escaped, so names containing `[` no longer
  break the selection.
- `uninstall` lists the installed applications again after BCU reports success and fails if the
  application is still present.
- A non-JSON application list now states that BCU 6.3 or later is required.
- Child processes now have a timeout and are killed with their process tree when they exceed it;
  the command fails with exit `2`.
