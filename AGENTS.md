# Equipment Tracking Platform repository instructions

## Authority and scope

- The files currently in this working folder are the source of truth. Do not replace them with ZIP archives, generated files, or remembered code from another task.
- Preserve unrelated user changes and every existing feature. Never remove or materially change a feature without explicit approval.
- Keep fixes narrowly scoped. Reproduce reported failures before fixing them when practical.
- This is an offline-first Windows desktop application. Do not introduce a mandatory cloud service, external API, telemetry, listener, or runtime Internet dependency.

## Repository layout

- `EquipmentTrackingPlatform.sln`: application and automated-test solution.
- `src/EquipmentTracking.App`: .NET WPF application, models, views/view models, services, assets, configuration, and the approved PDF template.
- `tests/EquipmentTracking.Tests`: xUnit unit and integration tests.
- `installer/EquipmentTracking.Installer`: WiX MSI project and authoring.
- `scripts`: restore, build, validation, security, offline-review, publish, signing, and release automation.
- `artifacts`: generated publish, installer, security, validation, and release evidence. Do not treat generated output as source.
- `docs/PROJECT_STATUS.md`: living architecture, verification, limitations, and handoff record.

## Supported baseline

- Windows x64 only; the verified host reports Microsoft Windows `10.0.26100` x64.
- .NET SDK `10.0.110`, pinned by `global.json` with `latestPatch` roll-forward in the 10.0.1xx band.
- C#/.NET 10 WPF `WinExe`, target `net10.0-windows`, `UseWPF=true`, self-contained `win-x64` release output.
- SQLite through `Microsoft.Data.Sqlite.Core 10.0.10` and `SQLitePCLRaw.bundle_winsqlite3 2.1.11`, using the Windows-serviced `winsqlite3.dll`.
- WiX Toolset SDK `6.0.2`; x64, per-machine MSI under Program Files. Installation and MSI update may elevate, but normal application operation remains `asInvoker` for a standard user.
- Verified build baseline: application `0.9.14-alpha.1`, file/assembly `0.9.14.1` / `0.9.14.0`, MSI `0.9.14`, schema `6`; 222 tests passed. Adds red required-field stars on the eight required New intake fields (duty phone star 10% larger) to 0.9.13. Keeps the .NET 10.0.13 runtime/app-host pins. Publication authorized by the user on 2026-12-17 as GitHub pre-release `v0.9.14-alpha.1`.
- Published baseline: application `0.9.13-alpha.1`, file/assembly `0.9.13.1` / `0.9.13.0`, MSI `0.9.13`, schema `6`; 221 tests passed. Field-incident fixes: startup relink of moved 1297s (signed files only on SHA-256 match, audited), persistent failed-backup banner, backup temp-file cleanup, single unhandled-error box, OneDrive-tagged local files accepted by backup, new startup checks, and CAC certificates read directly from the card (PIV) instead of the Windows smart-card cache. Keeps the .NET 10.0.13 runtime/app-host pins. Publication authorized by the user on 2026-12-09 as GitHub pre-release `v0.9.13-alpha.1`.
- Published baseline: application `0.9.12-alpha.1`, file/assembly `0.9.12.1` / `0.9.12.0`, MSI `0.9.12`, schema `6`; 197 tests passed. UI redesign: queue-first Dashboard and Equipment status with a side panel, bar-list distribution, left-hand keymap (Alt+S/D/F/R/C, Alt+1–5, F1, F5; old keys kept as aliases). Keeps the .NET 10.0.13 runtime/app-host pins. Publication authorized by the user on 2026-10-24 as GitHub pre-release `v0.9.12-alpha.1`.
- Published baseline: application `0.9.11-alpha.1`, file/assembly `0.9.11.1` / `0.9.11.0`, MSI `0.9.11`, schema `6`; 197 tests passed. Security update: win-x64 builds pin the .NET 10.0.13 runtime and app host (CVE-2026-84008 / CVE-2026-70162 in System.Security.Cryptography.Pkcs); keep those pins until the pinned SDK bundles 10.0.13 or later. Includes the four confirmed ultrareview fixes. Publication authorized by the user on 2026-10-20 as GitHub pre-release `v0.9.11-alpha.1`.
- Published baseline: application `0.9.10-alpha.1`, file/assembly `0.9.10.1` / `0.9.10.0`, MSI `0.9.10`, schema `6`; 194 tests passed. Legend, hover, and filter labels show day ranges only (no band names). Publication authorized by the user on 2026-10-12 as GitHub pre-release `v0.9.10-alpha.1` (source, AI handoff files, MSI, portable EXE, manifest, checksums).
- Prior verified build (superseded, not published): application `0.9.9-alpha.1`, file/assembly `0.9.9.1` / `0.9.9.0`, MSI `0.9.9`, schema `6`. The canonical unsigned release gate passed 193 tests (0 failed/skipped), including `FiftyRecordScenarioTests`. Status chips are colored by `ShopAge` bands (New 0–7, Average 8–14, Old 15–28, Too old 29+ days); the overdue highlight and `OverdueDays` setting were removed; Show offers Old/Too old. Active rows list only outstanding device statuses. Not yet published.
- Prior verified build (superseded, not published): application `0.9.8-alpha.1`, file/assembly `0.9.8.1` / `0.9.8.0`, MSI `0.9.8`, schema `6`. The canonical unsigned release gate passed 184 tests (0 failed/skipped). Adds the Dashboard next-step note, row context menu, double-click/Enter actions, Alt+P/C/D and Ctrl+O/P shortcuts (plain letters stay with type-anywhere search), remembered Hide/Show chart, and part-to-model learning via `PartNumberKey`/`ModelNameResolver` (equal keys only, never prefixes). Not yet published.
- Prior verified build (superseded, not published): application `0.9.7-alpha.1`, file/assembly `0.9.7.1` / `0.9.7.0`, MSI `0.9.7`, schema `6`. The canonical unsigned release gate passed 172 tests (0 failed/skipped), validation, dependency audits, offline review, both publish modes, and MSI creation. Adds Dashboard live search/clear, Ready-for-pickup/Overdue filters, Days open, a Graphite theme alongside Dark/Light/System, a compact 1297 table (short ID, full ID on hover), saved searches, result counts, Intake catalog suggestions, and fixes Picked up today (SQLite localtime returns NULL on the Windows-serviced build; compare stored local dates instead). Not yet published.
- Prior verified/published baseline: application `0.9.6-alpha.1`, file/assembly `0.9.6.1` / `0.9.6.0`, MSI `0.9.6`, schema `6`. The canonical unsigned release gate passed 154 tests (0 failed/skipped), validation, dependency audits, offline review, both publish modes, and MSI creation. Intake offers Print two 1297 copies after successful finalization, reusing the readable layout without changing signed records. Publication is authorized as `v0.9.6-alpha.1`; no installation was performed.
- Prior verified/published baseline: application `0.9.5-alpha.1`, file/assembly `0.9.5.1` / `0.9.5.0`, MSI product version `0.9.5`, and SQLite schema version `6`. Standalone validation and the canonical unsigned release gate pass; the suite reports 149 tests with 0 failed and 0 skipped. The manifest classifies generated files as `UNSIGNED SYNTHETIC-DATA PILOT ONLY`. Current views and prints show cumulative completed-pickup cross-outs; per-receipt views/prints show only that pickup's devices. Derived readable copies never overwrite signed evidence or database paths. Publication is authorized under GitHub tag `v0.9.5-alpha.1`; the build has not been installed.
- Prior verified/published baseline: application `0.9.4-alpha.1`, file/assembly `0.9.4.1` / `0.9.4.0`, MSI product version `0.9.4`, and SQLite schema version `6`; 145 tests passed with 0 failed and 0 skipped. Signed partial-pickup receipts are child documents under one parent 1297; return statuses commit only after new-signature verification, with automatic archive on the final subset.
- Prior verified baseline: application `0.9.3-alpha.1`, file/assembly `0.9.3.1` / `0.9.3.0`, MSI product version `0.9.3`, and SQLite schema version `5`. Its preserved canonical gate evidence records 112 tests passed with 0 failed and 0 skipped.
- Prior verified baseline: application `0.9.2-alpha.1`, file/assembly `0.9.2.1` / `0.9.2.0`, MSI product version `0.9.2`, and SQLite schema version `5`. Its preserved canonical gate evidence records 103 tests passed with 0 failed and 0 skipped.
- Release publishing is fail-closed on the offline-runtime review: a nonzero verifier exit stops the process before either publish mode, and repository validation enforces that ordering.

## Required commands

Run from the repository root in Windows PowerShell.

~~~powershell
# Restore, dependency audit, Debug build, and tests
.\scripts\build.ps1 -Configuration Debug

# Repository structure and semantic validation
.\scripts\validate.ps1

# Standalone dependency and offline-runtime checks
.\scripts\security-scan.ps1
.\scripts\verify-offline.ps1 -FailOnFinding

# Canonical complete unsigned developer/pilot release gate
.\scripts\build-release.ps1 -AllowUnsignedPilotBuild
~~~

NuGet restore and vulnerability auditing require access to the configured feed even though the published application operates offline. On a managed network, use the scripts' `-NuGetSource` option with an approved mirror.

Unsigned pilot output and the Windows `Unknown Publisher` prompt are expected for this personally maintained development path. Do not make code signing mandatory. Keep `UNSIGNED-PILOT` artifacts restricted to synthetic-data testing unless the responsible organization explicitly approves a different use.

## Definition of a completed change

- The reported failure was reproduced when practical and the root cause, not merely the symptom, was corrected.
- Behavioral changes include relevant source and automated tests; shared changes also update validation, release notes, installer authoring, and documentation as applicable.
- Relevant tests run after every behavioral change.
- Security, backup, restore, migration, signed-PDF preservation, offline-runtime, and installer checks are not weakened or bypassed to obtain a pass.
- Release work is complete only after the canonical release command passes tests, validation, security/offline checks, both publish modes, and MSI creation, with expected files under `artifacts/release`.
- If several errors appear, continue through the complete repair and release cycle rather than stopping after the first fix.

## User publishing shorthand

- When the user says "Publish" as a request, treat it as explicit authorization to publish the current working version to `https://github.com/LSmaroff/Equipment-Tracker`: commit and push the complete current source and repository-local AI handoff files, and publish the matching verified MSI, portable EXE, release manifest, and checksums as GitHub release assets.
- Use this working folder as the source of truth, including current intended changes. Run the canonical release gate before publishing changed application code; never publish stale binaries as the current version. Preserve remote history and prior releases, and use a new version/tag when needed rather than overwrite an existing published release.
- Continue to exclude credentials, private keys, operational records, private AI session exports, temporary files, and generated build caches from source control. Retain unsigned-pilot labeling and all validation/security requirements. This shorthand does not authorize unrelated deletion, deployment, or installation.
- Recording this preference is not itself a request to publish; act when the user requests "Publish" or otherwise explicitly asks for publication.

## Safety and authority boundaries

- Use only synthetic records, PDFs, databases, scanner values, and backups during development and validation. Never modify real operational data.
- Do not commit, push, publish a GitHub release, delete files, alter deployment systems, or distribute artifacts without explicit permission.
- Do not commit PFX files, certificates, passwords, private keys, signing tokens, operational PDFs, or operational databases.
- Preserve original signed intake PDFs, working/status PDFs, finalized closeout PDFs, audit evidence, migration guarantees, and backup/restore safeguards.
- The local SQLite database is a single-user, single-workstation store. Do not place it on a shared drive for concurrent use.
- CAC signatures provide evidence of signature and signer identity metadata; certificate-chain, revocation, and trusted-timestamp validation are intentionally outside the application.
- The installed app must remain usable by a non-administrator. Elevation is limited to legitimate machine-wide installation/update operations.
