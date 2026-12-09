# Security policy

## Supported versions

Only the latest release of `mymanager` receives security fixes. There are no long-term support
branches.

| Version | Supported |
| ------- | --------- |
| Latest release | Yes |
| Older releases | No |

## Reporting a vulnerability

Do not open a public issue for a vulnerability. Use GitHub's private vulnerability reporting:

1. Open <https://github.com/raulmoracode/mymanager/security/advisories/new>.
2. Describe the issue, the affected command, and the impact.
3. Include reproduction steps and the version or commit you tested.
4. If relevant, include the exact `mymanager` output and the tool version from `winget --version`.

The maintainer will review the report, ask for details when needed, and coordinate a fix and a
disclosure date. This is a best-effort project, so response times are not guaranteed.

## Scope

In scope:

- The `mymanager` source code, including argument handling, process invocation, pack file parsing,
  and generated `.bcul` uninstall lists.
- Privilege, quoting, and option-injection issues in how `mymanager` calls `winget` or
  `BCU-console.exe`.
- Cases where a failed operation is reported as success.

Out of scope:

- Vulnerabilities in `winget`, Bulk Crap Uninstaller, Windows, or packages installed through them.
  Report those to their respective projects.
- Issues that require an already-compromised machine, administrator rights gained elsewhere, or a
  tampered `pack.json` supplied by an attacker.
- Missing code signing, SmartScreen warnings, or elevation prompts from the installers that
  `mymanager` invokes.

## Security notes

- `mymanager` runs with the rights of the current user and executes external tools; it does not
  elevate itself.
- Package ids and application names are validated, and arguments are passed through
  `ProcessStartInfo.ArgumentList` rather than a concatenated command line.
- `uninstall` is destructive by design: it removes an application and the leftovers BCU finds. The
  resolved display name is printed before BCU runs.
- The tool stores no credentials, tokens, or telemetry, and sends no data of its own.
- The GitHub Actions workflow runs with `contents: read`, has no secrets, and only uploads the
  built executable; it does not publish a release or deploy anything.
