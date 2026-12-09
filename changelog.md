# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- GitHub Actions workflow (`.github/workflows/build.yml`) that builds the solution, runs the unit
  tests, publishes the portable `win-x64` executable, and uploads `mymanager.exe` as the versioned
  `mymanager-<version>-win-x64` artifact.
- xUnit test project (`tests/MyManager.Tests`) covering pack validation, winget exit-code
  classification, BCU JSON parsing, name matching, `.bcul` generation, and BCU discovery.
- Spectre.Console-based CLI output: styled status lines, ASCII-bordered help and pack summary
  tables, and a selection prompt for ambiguous uninstall names.
- Project version metadata (`0.1.0`, authors, description, repository URL) and CI artifact naming
  that uses the project version.
- Pinned GitHub Actions commits and issue forms plus a pull request template.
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
- Shared process runner with exit-code checks, documented application exit codes, and clean error
  messages for missing tools, invalid pack files, and failed child processes.
- Sample `pack.json`.
- MIT license, readme, architecture notes, changelog, contribution guide, code of conduct, security
  policy, and agent guidance.

### Changed

- Split `BcuRunner` into `BcuLocator`, `BcuApplicationList`, `AppNameMatcher`, and
  `UninstallListWriter`; extracted `PackFile`, `PackageId`, `AppException`/`ExitCodes`, and `Ui`;
  `ProcessRunner` now implements `IProcessRunner` so tests do not start real processes.
- Console output now uses Spectre.Console while keeping ASCII table borders and errors on stderr.
- Moved the application project from the repository root to `src/MyManager/`; every documented
  build, run, and publish command now uses the new path.
- Extended `.gitignore` for `artifacts/` and stopped ignoring `.opencode/`.
