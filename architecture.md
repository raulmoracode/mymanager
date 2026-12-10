# Architecture

`mymanager` is a single-process console front end for two external tools. It owns argument
parsing, orchestration, name resolution, and exit-code reporting; it does not reimplement package
installation or uninstallation.

## Components

| File | Responsibility |
| ---- | -------------- |
| `src/MyManager/Program.cs` | Command parsing, usage, pack orchestration, result summaries, process exit code. |
| `src/MyManager/PackFile.cs` | Reads and validates the pack JSON before anything is installed. |
| `src/MyManager/PackageId.cs` | Shared winget package id validation. |
| `src/MyManager/WingetRunner.cs` | Builds the winget command lines for install and upgrade and classifies winget exit codes. |
| `src/MyManager/BcuRunner.cs` | Orchestrates BCU discovery or installation, application listing, selection, and the uninstall. |
| `src/MyManager/BcuLocator.cs` | Locates `BCU-console.exe` in the bundled and default install folders. |
| `src/MyManager/BcuApplication.cs` | The BCU JSON list model and its parser. |
| `src/MyManager/AppNameMatcher.cs` | Exact-then-substring display-name matching. |
| `src/MyManager/UninstallListWriter.cs` | Writes the temporary `.bcul` exact-match uninstall list. |
| `src/MyManager/ProcessRunner.cs` | `IProcessRunner` and its implementation: start, wait, and optionally capture a process. |
| `src/MyManager/AppException.cs` | `AppException` and the documented `ExitCodes`. |
| `src/MyManager/Ui.cs` | Spectre.Console output helpers; errors go to stderr. |
| `tests/MyManager.Tests/` | xUnit tests for pack validation, exit-code classification, BCU parsing, matching, list generation, and discovery. |
| `MyManager.csproj` (in `src/MyManager/`) | `net8.0`, nullable enabled, assembly name `mymanager`. |

```text
mymanager.exe
   |
   +-- Program.cs ---------- parses argv, owns exit codes
   |      |
   |      +-- PackFile ----------> pack JSON validation
   |      |
   |      +-- WingetRunner -----> winget.exe
   |      |
   |      +-- BcuRunner --------> BCU-console.exe
   |             |
   |             +-- BcuLocator, BcuApplicationList, AppNameMatcher, UninstallListWriter
   |
   +-- ProcessRunner ---------> shared process start / wait / capture
```

## Repository layout

| Path | Purpose |
| ---- | ------- |
| `src/MyManager/` | The application project and its sources. |
| `tests/MyManager.Tests/` | xUnit test project. |
| `MyManager.sln` | Solution tying the app and test projects together. |
| `global.json` | Minimum .NET SDK (`8.0.100`) with `latestMajor` roll-forward. |
| `Directory.Build.props` | Repo-wide build settings: warnings are errors. |
| `.github/workflows/build.yml` | CI: build, test with coverage, publish the portable executable, smoke-test it, upload the artifacts. |
| `.github/ISSUE_TEMPLATE/`, `.github/PULL_REQUEST_TEMPLATE.md` | Repository issue forms and pull request template. |
| `.opencode/opencode.json` | Agent harness configuration, committed with the repository. |
| `pack.json` | Sample pack file; the default `pack` path, so it stays at the root. |
| `*.md`, `LICENSE` | User and contributor documentation, plus the MIT license. |

## Command flows

### `install <id>` and `upgrade`

1. `Program` validates the arguments. Package ids are rejected when empty, prefixed with `-`, or
   containing whitespace or control characters.
2. `WingetRunner` runs winget with `UseShellExecute = false` and no redirection, so winget's
   progress output streams directly to the console.
3. The exit code is checked. Two codes are treated as expected states rather than failures:

   | Code | Meaning | Handling |
   | ---- | ------- | -------- |
   | `0x8A150061` | The package is already installed | Success with a note |
   | `0x8A15002B` | No applicable update | Success with a note |

Any other non-zero code is printed in decimal and hexadecimal and mapped to exit code `2`.

### `pack [json_path]`

1. The pack file is read and validated by `PackFile` before anything is installed.
2. Every entry is trimmed and validated before the first install, so a typo fails the whole run
   without installing anything.
3. Packages are installed sequentially through `WingetRunner`. A failure does not stop the run.
4. A summary lists every package with its result; the command exits `2` if any package failed.

Sequential execution keeps winget output readable and avoids concurrent installer contention.

### `uninstall [--dry-run] [--any] <app_name>`

1. **Locate BCU.** `BcuLocator` checks `BCU\BCU-console.exe` next to `mymanager.exe`, then
   `%ProgramFiles%\BCUninstaller\BCU-console.exe`.
2. **Install BCU when missing.** Interactive sessions are asked first. Non-interactive sessions
   install `Klocman.BulkCrapUninstaller` with winget automatically, then look again at the same two
   locations.
3. **List installed applications.** `BCU-console.exe list /Q /U /F=json`. With `/F=json` BCU writes
   progress messages to stderr and only the JSON array to stdout, so the stdout stream is parsed
   by `BcuApplicationList` with `System.Text.Json`.
4. **Resolve the name.** `AppNameMatcher` requires an exact, case-insensitive display-name match
   by default. With `--any` it also returns case-insensitive substring matches when no exact match
   exists. A single match is used directly; multiple matches open a Spectre selection prompt;
   non-interactive ambiguity is an error rather than a guess.
5. **Write the uninstall list.** `UninstallListWriter` generates a `.bcul` list in the temporary
   folder with an exact-match filter:

   ```xml
   <?xml version="1.0" encoding="utf-8"?>
   <UninstallList>
     <Filters>
       <Filter>
         <Name>mymanager: Notepad++</Name>
         <Exclude>false</Exclude>
         <ComparisonEntries>
           <FilterCondition>
             <InvertResults>false</InvertResults>
             <ComparisonMethod>Equals</ComparisonMethod>
             <FilterText>Notepad++</FilterText>
             <TargetPropertyId>DisplayName</TargetPropertyId>
             <Enabled>true</Enabled>
           </FilterCondition>
         </ComparisonEntries>
         <Enabled>true</Enabled>
       </Filter>
     </Filters>
     <Enabled>true</Enabled>
   </UninstallList>
   ```

6. **Uninstall.** `BCU-console.exe uninstall <list>.bcul /Q /U /J=VeryGood`, plus `/N` in a dry
   run.

   | Switch | Effect |
   | ------ | ------ |
   | `/Q` | Use the application's quiet uninstaller where one exists |
   | `/U` | Unattended: no confirmation prompt |
   | `/J=VeryGood` | Delete leftover files and registry entries with VeryGood confidence |
   | `/N` | Dry run: simulate the uninstall and remove nothing |

7. **Verify.** After a real uninstall, the installed applications are listed again and the exact
   display name is checked. Dry runs skip this step. If the name is still present, the uninstall is
   reported as a failure, because BCU returns `0` even when its filter matched nothing.
8. **Cleanup.** The temporary `.bcul` file is deleted in a `finally` block, so it is removed even
   when the uninstall fails.

BCU's own progress output is inherited from the console and streams live. Exit code `0` is
success, `1223` means the user cancelled, and anything else is reported as a failure.

### `help` and `--version`

`help` (and its `-h`/`--help` aliases) prints the command list and the exit-code summary with exit
`0`. `--version` prints the assembly version and exits `0`.

## Continuous integration

`.github/workflows/build.yml` runs for pushes to `main` and for every pull request, and on manual
dispatch. On a `windows-latest` runner with the .NET 8 SDK it builds the solution with warnings as
errors, runs the xUnit tests and collects coverage, publishes the portable executable, and uploads
`artifacts/publish/mymanager.exe` as the `mymanager-<version>-win-x64` artifact, where the version
comes from the project's `Version` property. It also smoke-tests the published executable (`help`
exits `0`, and a missing pack file exits `3`) and uploads the coverage report. The actions are
pinned to commit SHAs and the job has `contents: read`; it publishes no release, deploys nothing,
and uses no secrets.

## Error handling and exit codes

| Code | Constant | When |
| ---- | -------- | ---- |
| `0` | `ExitCodes.Success` | The requested operation completed |
| `1` | `ExitCodes.Usage` | Bad arguments, unknown command, invalid package id |
| `2` | `ExitCodes.Failure` | Non-zero winget/BCU result, invalid pack file, unresolved application |
| `3` | `ExitCodes.EnvironmentError` | Pack file or BCU missing, external tool could not be started |

Expected failures raise `AppException(message, exitCode)`, which `Main` prints as
`error: <message>` and returns the carried code. Unexpected exceptions are printed once and mapped
to `2`; stack traces are not shown to keep console output readable.

## Design decisions

- **External processes, not libraries.** winget has no stable in-process API, and BCU's
  `UninstallTools` assembly is not published as a consumable package. Calling the shipped tools is
  the only supported integration and keeps BCU's own uninstall logic in charge.
- **Stream live output; capture only machine-readable output.** Install, upgrade, and uninstall
  inherit the console so the user sees real progress. The application list is the single case
  where output must be captured, because it is parsed.
- **Exact display-name filters for uninstall.** Unattended mode cannot ask BCU to confirm its
  matches, so the `.bcul` list targets a display name that was already resolved and shown.
- **Verify the outcome, not just the exit code.** After BCU reports success, the application list
  is read again; a still-installed display name turns the operation into a failure. This covers
  BCU returning `0` when its filter matched nothing.
- **Bounded child processes.** Every external tool runs with a timeout; on expiry the process tree
  is killed and the command fails with exit `2`. The limits are 2 minutes for `BCU-console list`,
  5 minutes for a dry run, 30 minutes for `winget install`/`upgrade`, and 60 minutes for a real BCU
  uninstall.
- **No elevation logic.** winget and each product's uninstaller request whatever elevation they
  need. Handling UAC inside a console app would duplicate what Windows already enforces.
- **No string-built command lines.** `ArgumentList` passes each argument separately, which avoids
  quoting bugs and option injection.
- **Testable seams.** `IProcessRunner` and the extracted BCU helpers keep unit tests away from real
  winget and BCU invocations.
- **One approved UI dependency.** Spectre.Console renders the CLI chrome — help, tables, prompts
  and diagnostics. Hand-rolling that presentation would be more code for a worse result;
  everything uses Spectre's default styling, console output is UTF-8 for the box-drawing
  characters, and errors still go to stderr.
- **`src/` layout and a solution.** Source lives in `src/MyManager/`, tests in
  `tests/MyManager.Tests/`, and `MyManager.sln` ties them together; docs and the sample pack stay
  at the root. This is the standard .NET shape.
- **64-bit assumption.** The documented publish command targets `win-x64`, so
  `SpecialFolder.ProgramFiles` resolves to `C:\Program Files`. A 32-bit build would read
  `C:\Program Files (x86)` instead.

## Security considerations

- Package ids are validated before they reach winget, and arguments are never concatenated into a
  command line.
- Display names come from BCU's own output and are written into XML through `XDocument`, which
  escapes them; user input never becomes XML markup.
- Text is escaped before it is written as Spectre markup, so a package id or application name
  cannot inject markup into the console.
- The tool runs with the current user's rights. `uninstall` is destructive by design; the selected
  display name is printed before BCU runs.
- No credentials, tokens, or telemetry are stored or transmitted by `mymanager` itself.

## Known limitations

- One application per `uninstall` invocation.
- The BCU fallback assumes the default per-machine install folder. A portable BCU must live in
  `BCU\` beside `mymanager.exe`.
- BCU 6.3 or later is required: `BCU-console list /F=json` was added in that version, and the
  application list is parsed as JSON.
- Only the two winget exit codes listed above are interpreted; every other code is reported
  verbatim.
- winget and BCU output is localized and is never parsed except for BCU's JSON list.
- The interactive prompts (BCU installation confirmation and candidate selection) are exercised
  manually, not by the unit tests.
