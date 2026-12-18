# Validation report — 0.9.14-alpha.1

## Windows release gate verified for 0.9.14 — 2026-12-17

The canonical release gate passed with exit code 0: 222 tests passed, 0 failed, 0 skipped; validation, both dependency audits, offline-runtime review, both publish modes, and MSI creation passed. Full output: `artifacts/validation/release-0.9.14-gate.log`.

Application `0.9.14-alpha.1`, file/assembly `0.9.14.1` / `0.9.14.0`, MSI `0.9.14`, schema 6. Manifest created `2026-12-17T17:01:46.0416277-07:00`, `UNSIGNED SYNTHETIC-DATA PILOT ONLY`.

- EXE: 70,422,393 bytes; SHA-256 `cdaf2d51bd75e9b95f6ed7a98bdb0017578bb686626acd48f88f5e0463cc0ccb`.
- MSI: 58,302,118 bytes; SHA-256 `40dc81349b40d6a1f176e28cd51d55ae831584548057d126e69180f4253daece`.
- Manifest: SHA-256 `e3ede73a44257f1dd2d367e55d64bfea0d8e54b0a517f0ea7bad78c125964a86`.

`RequiredFieldMarkerTests` renders the real New intake view off-screen and checks which labels carry a star, its color, its size (13, phone 14.3), and that the phone box stays aligned with its row (this check fails without the line-height fix). Not verified: the packaged app on the fielded laptop.

Publication authorized by the user on 2026-12-17 as GitHub pre-release `v0.9.14-alpha.1`.

## Windows release gate verified for 0.9.13 — 2026-12-09

The canonical release gate passed with exit code 0: 221 tests passed, 0 failed, 0 skipped; validation, both dependency audits, offline-runtime review, both publish modes, and MSI creation passed. Full output: `artifacts/validation/release-0.9.13-gate.log`.

Application `0.9.13-alpha.1`, file/assembly `0.9.13.1` / `0.9.13.0`, MSI `0.9.13`, schema 6. Manifest created `2026-12-09T14:59:28.3688205-07:00`, `UNSIGNED SYNTHETIC-DATA PILOT ONLY`.

- EXE: 70,422,123 bytes; SHA-256 `3590e9555e616564a348801d274b72a03a7904aa45baef50d0dcdb6db6df64cc`.
- MSI: 58,314,406 bytes; SHA-256 `65e8077465380b979fe0c76ea5ae3089b2a19b0bb3b5a540231f600e16276311`.
- Manifest: SHA-256 `c26b27a4dc6fceacf1822526aa01aeeb765e209b4bb81bfacd4e7e5e8122e1f0`.

New tests reproduce each field incident with synthetic data (moved records, failed scheduled backup, leftover sidecars, cloud reparse tags, backup banner render, and simulated PIV cards for the CAC read). Not verified: a physical CAC/reader, the packaged app on the fielded laptop, and the startup relink against real records.

Publication authorized by the user on 2026-12-09 as GitHub pre-release `v0.9.13-alpha.1`.

## Windows release gate verified for 0.9.12 — 2026-10-24

The canonical release gate passed with exit code 0 in 76 seconds: 197 tests passed, 0 failed, 0 skipped; validation, both dependency audits, offline-runtime review, both publish modes, and MSI creation passed. Full output: `artifacts/validation/release-0.9.12-gate.log`. The published payload's Pkcs and CoreCLR remain .NET 10.0.13 (10.0.1326.50504).

Application `0.9.12-alpha.1`, file/assembly `0.9.12.1` / `0.9.12.0`, MSI `0.9.12`, schema 6. Manifest created `2026-10-24T04:06:42.7092682-06:00`, `UNSIGNED SYNTHETIC-DATA PILOT ONLY`.

- EXE: 70,408,431 bytes; SHA-256 `ae139ad1ec2f4de3bb366a5bead03b574e06e15276bda269f15f8632ac96e142`.
- MSI: 58,281,638 bytes; SHA-256 `ebb99d95b5849be003d6c2b0d3b1d2234ceb5b06c1aa79107c8f01a9a8957238`.
- Manifest: SHA-256 `02ecda0f1e096e7d5b5e6ec032be5780a5f538a8d4cf88ccd7d92be957a3448a`.

Redesign integration: the handoff bundle, patches, and source folder matched their published SHA-256 values and tree `d8e8fe41`. Every `x:Name`, event handler, command, and binding the code-behind and view models use is present; the only C# change outside tests is the next-step label. Build, tests, validation, security scan, and offline review were run on the branch before merging. Off-screen renders of the Dashboard (1180×700 and 1440×900) and all eight dialogs at default and minimum sizes in Dark, Graphite, and Light found no controls outside their windows or collapsed, compared with 0.9.11 renders. Not verified: physical keyboard shortcuts, high contrast, display scaling, and the packaged app on a workstation.

Publication authorized by the user on 2026-10-24 as GitHub pre-release `v0.9.12-alpha.1`. No installation or operational-data modification was performed by the assistant.

## Published release — 0.9.11-alpha.1 — 2026-10-20

The canonical release gate passed with exit code 0 in 73 seconds: 197 tests passed, 0 failed, 0 skipped; validation, both dependency audits, offline-runtime review, both publish modes, and MSI creation passed. Full output: `artifacts/validation/release-0.9.11-gate.log`.

Application `0.9.11-alpha.1`, file/assembly `0.9.11.1` / `0.9.11.0`, MSI `0.9.11`, schema 6. Manifest created `2026-10-20T00:05:28.8532222-06:00`, `UNSIGNED SYNTHETIC-DATA PILOT ONLY`.

- EXE: 70,405,168 bytes; SHA-256 `c8d6448da5c423097baaa03b254527bb8b6ae95e40a4ed53e2043cbf85797145`.
- MSI: 58,293,926 bytes; SHA-256 `218fe022a90ab6749b24cbd6a516a1b8b801a3e76df230219f6caece592b536c`.
- Manifest: SHA-256 `e143068ac9440897d8bef1b37d038d7c4428bb99087df11ef255d4d560dbfe43`.

Runtime verification: the conventional payload's `System.Security.Cryptography.Pkcs.dll`, `coreclr.dll`, and `hostfxr.dll` are 10.0.1326.50504 (.NET 10.0.13). The portable EXE contains only 10.0.13 runtime version stamps, including its single-file host; the remaining 10.0.1026 string belongs to the Microsoft.Data.Sqlite.Core 10.0.10 package. 0.9.10 and earlier shipped Pkcs/CoreCLR 10.0.1026 (.NET 10.0.10), affected by CVE-2026-84008 and CVE-2026-70162. Tests run on the installed 10.0.10 shared runtime; the shipped app uses the 10.0.13 patch of the same release line. The packaged app was not launched on this workstation because it has no alternate data root.

Ultrareview (cloud, `v0.9.6-alpha.1..9659c64`) reported five findings: four were confirmed and fixed with regression tests; the fifth (catalog/history scan cost on uncatalogued parts) was assessed as negligible for a local single-workstation SQLite database and left unchanged to avoid a schema migration.

Publication authorized by the user on 2026-10-20 as GitHub pre-release `v0.9.11-alpha.1`. No installation or operational-data modification was performed by the assistant.

## Published release — 0.9.10-alpha.1 — 2026-10-12

The canonical `.\scripts\build-release.ps1 -AllowUnsignedPilotBuild` command passed with exit code 0 in 72 seconds: 194 tests passed, 0 failed, 0 skipped; repository validation, both dependency audits, offline-runtime review, both publish modes, and MSI creation passed. Full output: `artifacts/validation/release-0.9.10-gate.log`. Change from 0.9.9: day-range-only legend, hover, and filter labels; the 50-record scenario passed unchanged.

Application `0.9.10-alpha.1`, file/assembly `0.9.10.1` / `0.9.10.0`, MSI `0.9.10`, schema 6. Manifest created `2026-10-12T00:41:53.3423330-06:00`, `UNSIGNED SYNTHETIC-DATA PILOT ONLY`.

- EXE: 70,348,320 bytes; SHA-256 `1ad61055f74039957381978a52b5f166fdf6dbdf94a2709661fb9fe3e575819f`.
- MSI: 58,191,511 bytes; SHA-256 `a58ed39ed212293880b67281064341d567658438859f4f17ae3e9e7d618006c7`.
- Manifest: SHA-256 `ea78a1f4d7cb848e0d22cafd2848a247ad3b4e61c0e6fd5fbbcfd45a9c4fc586`.

Publication authorized by the user on 2026-10-12 as GitHub pre-release `v0.9.10-alpha.1` (source, AI handoff files, MSI, portable EXE, manifest, checksums). No installation or operational-data modification was performed by the assistant.

## Superseded build — 0.9.9-alpha.1 — 2026-10-12

The canonical `.\scripts\build-release.ps1 -AllowUnsignedPilotBuild` command, run through Windows PowerShell, passed with exit code 0 in 72 seconds: 193 tests passed, 0 failed, 0 skipped (25-second test phase); repository validation, both dependency audits, offline-runtime review, both self-contained publish modes, and WiX MSI creation passed. Full output: `artifacts/validation/release-0.9.9-gate.log`. A first attempt stopped at the gate's build-server shutdown step (dotnet exit 1) immediately after a test run; after `dotnet build-server shutdown` the unchanged gate passed.

Application `0.9.9-alpha.1`, file/assembly `0.9.9.1` / `0.9.9.0`, MSI `0.9.9`, schema 6. Manifest created `2026-10-12T00:36:04.0459712-06:00`, tests enabled, `UNSIGNED SYNTHETIC-DATA PILOT ONLY`.

Independent release hashes match `SHA256SUMS.txt`:

- EXE: 70,348,441 bytes; SHA-256 `59734d816c8f4214e9f4bf930ae327eef867a63d97e9048e4b9a6a5d38dfde58`.
- MSI: 58,199,701 bytes; SHA-256 `7545e91ff4b84cb4ca91e90fd62266747eae0af337d2ec1c8917b2ba57463d20`.
- Manifest: SHA-256 `958258a7e1abc4f1c36e628d90f60edebaeffd91c9e81b6b75a327dbb4bc6b7e`.

50-record scenario (`FiftyRecordScenarioTests`): 50 synthetic 1297s with ages 0–60 days including 0/7/8/14/15/28/29, 1–4 devices each, partial returns, 8 archived, and inconsistently written part numbers. Verified summary tiles (active/archived records, active devices, picked up today), every row's days open, age band, device/ready/outstanding counts and status list, Ready/Old/Too old filters (oldest-first), archived rows without age, unique short IDs, search by full ID, short ID, ticket, and every serial, model resolution for each part across case/spacing/#ABA variants, next-step per row, ten QR lookups across Active/Archive, result counts, and chip colors in a real off-screen window. Findings fixed before release: active records listed already-returned devices as "Returned" inside the chip (now outstanding statuses only, comma-spaced, full list on hover). A blank strip seen only in single-pass offscreen rendering did not occur in a real window; no product change was made for it.

Not yet published; publication awaits the user's explicit "Publish". No installation or operational-data modification was performed by the assistant.

## Superseded build — 0.9.8-alpha.1 — 2026-10-12

The canonical `.\scripts\build-release.ps1 -AllowUnsignedPilotBuild` command, run through Windows PowerShell, passed with exit code 0 in 72 seconds: 184 tests passed, 0 failed, 0 skipped (25-second test phase); repository validation, both dependency audits, offline-runtime review, both self-contained publish modes, and WiX MSI creation passed. Full output: `artifacts/validation/release-0.9.8-gate.log`. Existing unrelated analyzer warnings remain; checks were not weakened or bypassed.

Application `0.9.8-alpha.1`, file/assembly `0.9.8.1` / `0.9.8.0`, MSI `0.9.8`, schema 6. Manifest created `2026-10-12T00:18:18.3317765-06:00`, tests enabled, `UNSIGNED SYNTHETIC-DATA PILOT ONLY`. The version was advanced from 0.9.7 because a 0.9.7 MSI had already been handed to the user; Windows Installer and the in-app updater refuse same-version packages.

Independent release hashes match `SHA256SUMS.txt`:

- EXE: 70,347,552 bytes; SHA-256 `19b375b3817e369e0487a5de9113448536cdb9bdc3cd1e6b4cc4025520e9113b`.
- MSI: 58,191,509 bytes; SHA-256 `5138be5f62c7646ce3c684cdf7705b06f2790b7e2c29ac18960fbdafdf5fb7b4`.
- Manifest: SHA-256 `a6ac3e12b423e9aee4dbddaedbd0b45ec301c459ff10e57e6c4dd542d09802f4`.

New coverage: next-step suggestions (pickup when devices are ready, Documents when archived, none while in work), rendered next-step button, context-menu items and Alt/Ctrl shortcut bindings, chart hide/show persistence and the table taking the chart's width, outstanding-device counts, part-number keys, model-name resolution (catalog by key with most-recent wins, consistent saved-device history, option-suffix fallback only when unambiguous, no prefix guesses), database variant lookups, and in-intake model reuse/backfill that never overwrites or crosses part numbers.

Not yet published; publication awaits the user's explicit "Publish". No installation or operational-data modification was performed by the assistant. A transient lock on `installer\EquipmentTracking.Installer\obj` stopped two gate attempts before any build step; it cleared on its own and the gate was rerun unchanged.

## Superseded build — 0.9.7-alpha.1 — 2026-10-11

The canonical `.\scripts\build-release.ps1 -AllowUnsignedPilotBuild` command, run through Windows PowerShell, passed with exit code 0 in 72 seconds: 172 tests passed, 0 failed, 0 skipped (25-second test phase); repository validation, both dependency audits, offline-runtime review, both self-contained publish modes, and WiX MSI creation passed. Full output: `artifacts/validation/release-0.9.7-gate.log`. Existing unrelated analyzer warnings remain; checks were not weakened or bypassed.

Application `0.9.7-alpha.1`, file/assembly `0.9.7.1` / `0.9.7.0`, MSI `0.9.7`, schema 6. Manifest created `2026-10-11T23:54:40.3395807-06:00`, tests enabled, `UNSIGNED SYNTHETIC-DATA PILOT ONLY`.

Independent release hashes match `SHA256SUMS.txt`:

- EXE: 70,342,570 bytes; SHA-256 `50e9c74b150844893c78b8efb34cfba22b0b04ba6d85565ed9e7808cd64842e9`.
- MSI: 58,187,413 bytes; SHA-256 `3bca72fed83addbd78e5e49d32d58c11c2529b7ab397ff7ac250a7aa978cbda2`.
- Manifest: SHA-256 `454b420ea99d7904a84d0046adfbaa53efad3b4e4bb5828a8366429df3a81b5d`.

New coverage: filtered Dashboard queries (ready, overdue threshold and oldest-first order, days open, archived rows), live search with superseded keystrokes, clear, filters, QR exact lookup resetting the filter, saved-search persistence, settings normalization, catalog-suggestion ranking, the Graphite palette and theme names, compact 1297 ID display, Active-view column visibility and unsqueezed columns at the default window width, and a rendered Dashboard/suggestion layout check on a shared resource-only WPF host. The Picked-up-today defect was reproduced on unmodified 0.9.6 code (expected 2, actual 0) before the fix: the Windows-serviced SQLite 3.43.2 returns NULL for the localtime modifier.

Not yet published; publication awaits the user's explicit "Publish". No installation or operational-data modification was performed. Live application launch was not performed because the app has no alternate data root and would use the workstation's real data folder; UI was checked through synthetic offscreen rendering. Physical scanner/printer/Adobe/CAC and disposable-machine MSI acceptance remain outstanding.

## Prior verified release — 0.9.6-alpha.1

## Windows release gate verified for 0.9.6 — 2026-09-25

The canonical `.\scripts\build-release.ps1 -AllowUnsignedPilotBuild` command, run through Windows PowerShell, passed with exit code 0: 154 tests passed, 0 failed, 0 skipped (33-second test phase); repository validation, both dependency audits, offline-runtime review, both self-contained publish modes, and WiX MSI creation passed. Full output: `artifacts/validation/release-0.9.6-gate.log`. Existing unrelated analyzer warnings remain; checks were not weakened or bypassed.

Application `0.9.6-alpha.1`, file/assembly `0.9.6.1` / `0.9.6.0`, MSI `0.9.6`, schema 6. Manifest created `2026-09-25T11:39:07.5697313-06:00`, with tests enabled, offline/self-contained runtime, portable single-file output, and `UNSIGNED SYNTHETIC-DATA PILOT ONLY` classification.

Independent release hashes and sizes match the manifest and checksum file:

- EXE: 70,330,747 bytes; SHA-256 `7d01d2c3b990f5e9c689eb4ecdbe129352c4ca4ec198d481398f60d5240a7a6d`.
- MSI: 58,183,317 bytes; SHA-256 `0e252d1c56a624f175e8e4c4d85af21aeeaca803b08541085c4dd1a5424de9b6`.
- Manifest: SHA-256 `0ea7714d8c0d5709df76378f37d4e48e2f8260ea248562223f0917292c9b86c2`.

All 425 conventional publish payload checksums and the portable payload checksum verified. Read-only MSI inspection confirms ProductVersion `0.9.6`, ProductCode `{3C0AD750-C619-409F-9120-A2F96EA54BB5}`, stable UpgradeCode `{C6534286-9C99-45F3-A3AF-F70508F03208}`, and per-machine `ALLUSERS=1`.

Intake now offers printing only after successful finalization, targeting the saved transaction ID through the existing current-document print service. Starting/resetting intake clears the shortcut; printing does not re-finalize, change signed files, or roll back the record. Five new completion-state/command tests verify initial gating, correct record selection, reset/new-intake replacement, repeat availability, empty-ID rejection, and overlapping-click protection. The actual XAML completion panel was rendered offscreen with synthetic data; ticket text, command binding, visibility, and button bounds were checked. Screenshot: `artifacts/validation/intake-print-qa/intake-completed-print.png`. Existing readable PDF composition, source preservation, and cleanup tests passed unchanged.

The user authorized publishing source, AI handoff files, and matching assets as `v0.9.6-alpha.1`. No software installation or operational-data modification was performed. Physical printer/Adobe/CAC and disposable-machine MSI upgrade acceptance remain outstanding. This unsigned release does not establish operational authorization.

## Prior verified release — 0.9.5-alpha.1

## Windows release gate verified for 0.9.5 — 2026-09-17

The canonical `.\scripts\build-release.ps1 -AllowUnsignedPilotBuild` command, invoked with the explicit Windows PowerShell executable, passed with exit code 0. All 149 tests passed (0 failed, 0 skipped; 25-second test phase), followed by repository validation, application/installer dependency audits, offline-runtime review, both self-contained publish modes, and WiX MSI creation. Full output is retained in `artifacts/validation/release-0.9.5-gate.log`. Existing unrelated analyzer warnings remain; no checks were weakened or bypassed.

Release identity: application `0.9.5-alpha.1`, file/assembly `0.9.5.1` / `0.9.5.0`, MSI `0.9.5`, schema 6. Manifest timestamp: `2026-09-17T23:58:13.9357139-06:00`; `TestsSkipped=false`, `AuthenticodeSigned=false`, `SelfContained=true`, `OfflineRuntime=true`, `PortableSingleFile=true`, and `UNSIGNED SYNTHETIC-DATA PILOT ONLY`.

Independent rehashes match the manifest and release checksum file:

- `EquipmentTrackingPlatform-0.9.5-alpha.1-win-x64-UNSIGNED-PILOT.exe`: 70,329,404 bytes; SHA-256 `f5fdab6588f9ddaa9ba1869e79af7ede3422188175a0eaa40f69a673c5cee725`.
- `EquipmentTrackingPlatform-0.9.5-alpha.1-win-x64-UNSIGNED-PILOT.msi`: 58,175,125 bytes; SHA-256 `76d88ae8b243ab8d7c8321e57d2274522d50c3ca2cfc637e58415a3e53e3a381`.
- `release-manifest.json`: SHA-256 `fdc7faeaeae5b6537802cf9623eada46ac3d858d0837a34d89648cf7c61b9f08`.
- `SHA256SUMS.txt`: SHA-256 `c6f40a54b2fe1070736bd2083a06ff48f307d020e67dd5267c34912faa8f6764`.

All 425 conventional publish payload checksums and the portable EXE checksum verified. Both dependency audits report no vulnerable packages, and offline review has zero findings. Read-only MSI inspection confirms ProductVersion `0.9.5`, ProductCode `{DA8837BA-AC6A-46A5-A3D3-255E7FED60C0}`, stable UpgradeCode `{C6534286-9C99-45F3-A3AF-F70508F03208}`, and `ALLUSERS=1`. Both release binaries are `NotSigned`, as expected.

Root cause: the current-record actions opened/printed the parent path that partial pickup deliberately leaves unchanged; Documents only opened raw pickup receipts and lacked the readable print action. The fix generates disposable current-status reference copies from committed returned-device identities and per-receipt reference copies from that receipt's exact links. The existing print typography is shared between single-copy viewing and two-copy Letter printing; cross-outs are drawn above the text on each copy. Original intake and signed receipt bytes, database paths, and signature verification are unchanged.

Four new automated cases verify successive pickups, cumulative versus receipt-only versus original output, final archive behavior, immutable source hashes, unchanged persisted paths, temporary cleanup, missing/invalid mappings, and rejection of unrelated documents. The documents layout test also verifies minimum-size action visibility. Seven synthetic PDF outputs under `artifacts/validation/pickup-print-qa` were reopened, rendered with Poppler without warnings, and visually checked: cross-outs are present on the correct devices on both print copies, text remains readable, and signature appearances are preserved. Derived reference PDFs intentionally have no interactive widgets/AcroForm; digitally signed evidence remains available through Open preserved PDF. An empty-overlay rendering issue discovered during QA was corrected before the final release gate.

The user authorized committing and publishing this verified source and its matching assets on 2026-09-18 as `v0.9.5-alpha.1`. The build has not been installed. No operational data was used or modified. Physical printer/Adobe/CAC acceptance and disposable-machine MSI upgrade/rollback still require testing. The generated unsigned installer is restricted to synthetic-data pilot testing unless the responsible organization explicitly approves otherwise.

## Prior verified release — 0.9.4-alpha.1

## Windows release gate verified for 0.9.4 — 2026-09-15

The final canonical `.\scripts\build-release.ps1 -AllowUnsignedPilotBuild` command, invoked with the explicit Windows PowerShell executable, passed in 75.3 seconds with exit code 0. All 145 tests passed (0 failed, 0 skipped; 25-second test phase). Repository validation, application and installer dependency audits, offline-runtime review, both self-contained `win-x64` publish modes, and WiX MSI creation passed. Native-command output is retained in `artifacts/validation/release-0.9.4-final-gate.log`. The earlier successful 75.7-second PowerShell 7.6 run is retained separately; its MSI/manifest hashes are not the final package hashes below.

Release identity: application `0.9.4-alpha.1`, file/assembly `0.9.4.1` / `0.9.4.0`, MSI product version `0.9.4`, schema 6. The final manifest was created at `2026-09-15T00:49:09.7567354-06:00` and records `TestsSkipped=false`, `AuthenticodeSigned=false`, `SelfContained=true`, `OfflineRuntime=true`, `PortableSingleFile=true`, and `UNSIGNED SYNTHETIC-DATA PILOT ONLY`.

Independent rehashes match the manifest and release checksum file:

- `artifacts/release/EquipmentTrackingPlatform-0.9.4-alpha.1-win-x64-UNSIGNED-PILOT.exe` — 70,325,790 bytes; SHA-256 `08c563bf7d9554e4b49b598206d074ff7451f8c4a994bba745052a6b6b8b7c90`.
- `artifacts/release/EquipmentTrackingPlatform-0.9.4-alpha.1-win-x64-UNSIGNED-PILOT.msi` — 58,191,509 bytes; SHA-256 `013e6ab28b7314d122d88f99d85bd5e666ab07932fcd891c1f1759fa0e0dc342`.
- `artifacts/release/release-manifest.json` — 1,246 bytes; SHA-256 `80b605f2175d15a46571c0760a3c7bcc8bb50c59ffa0154b55225114139156e2`.

Read-only Windows Installer inspection reports ProductName `Equipment Tracking Platform`, ProductVersion `0.9.4`, ProductCode `{CA30E64E-E597-4B3F-9EDB-BFFF9BCC0210}`, stable UpgradeCode `{C6534286-9C99-45F3-A3AF-F70508F03208}`, Manufacturer `58 SOW`, and `ALLUSERS=1`. Both release files are `NotSigned`, as expected for the pilot path. The conventional publish checksum file verifies all 425 payload files (160,787,103 bytes); including checksums, that directory contains 426 files totaling 160,829,384 bytes. The portable directory verifies its one 70,325,790-byte EXE and contains two files totaling 70,325,890 bytes including checksums. No missing, mismatched, or unlisted payload files were found. Both dependency audit JSONs have zero vulnerable package entries; the offline report has zero findings.

New regression coverage includes exact HP recognition and negative identity cases, conservative local history/catalog lookup, scan/check selection without duplicate toggling, exact device-linked receipt commits, final-subset autoarchive, backup/restore and missing-receipt checks, unsigned-to-signed retry, recovery after commit without a prepared source, pending-workflow guards, and evidence-preserving rollback. The legacy generic status API cannot bypass signed pickup or reactivate returned devices.

Synthetic offscreen WPF layout tests load the pickup selection, signature-confirmation, and document-list screens without starting operational application services. Production-template fixture renders in `artifacts/validation/partial-pickup-qa` confirm independent selected-only marks, original-byte preservation, and return dates. Reopened canonical AcroForm fields and page widgets agree on the three device values and ReturnDate, each has a nonempty appearance stream, and interactive/signature fields remain present. These fixtures are not operational hand receipts and do not exercise a physical CAC or Adobe signing session.

The build-verification task did not install/uninstall software. The user subsequently authorized publishing the source, AI handoff files, and these verified artifacts to `LSmaroff/Equipment-Tracker` as `v0.9.4-alpha.1`. Physical scanner timing, Adobe/CAC signing, target DPI/theme acceptance, and disposable MSI upgrade/rollback still require target-workstation testing. Existing unrelated analyzer warnings remain; no tests, validation, audit, backup, or signature checks were bypassed. Unsigned artifacts remain restricted to synthetic-data testing unless the responsible organization explicitly approves different use.

## Prior verified release — 0.9.3-alpha.1

## Windows release gate verified for 0.9.3 — 2026-08-10

The canonical command `.\scripts\build-release.ps1 -AllowUnsignedPilotBuild` completed successfully in 54.9 seconds. Its 112-test phase completed in 6 seconds (112 passed, 0 failed, 0 skipped); the gate also reran repository validation, completed valid application and installer dependency inventories/vulnerability audits with no reported vulnerable packages, produced an offline-runtime report with no findings, published both self-contained `win-x64` modes, and built the WiX MSI. The publish stage now captures the offline verifier exit status immediately and refuses to start either publish mode when it is nonzero; repository validation enforces that fail-closed order.

The verified release identity is application `0.9.3-alpha.1`, file/assembly `0.9.3.1` / `0.9.3.0`, MSI product version `0.9.3`, database schema version 5, and the stable MSI UpgradeCode. The manifest records `SelfContained=true`, `OfflineRuntime=true`, `PortableSingleFile=true`, `AuthenticodeSigned=false`, `TestsSkipped=false`, release use `UNSIGNED SYNTHETIC-DATA PILOT ONLY`, and creation time `2026-08-10T22:59:13.1198613-06:00`.

Independent Windows Installer inspection reports ProductName `Equipment Tracking Platform`, ProductVersion `0.9.3`, ProductCode `{B49660A9-9AA8-49C9-B4AD-BC29B5B87B7C}`, UpgradeCode `{C6534286-9C99-45F3-A3AF-F70508F03208}`, Manufacturer `58 SOW`, and `ALLUSERS=1`. Independent Authenticode inspection reports both the EXE and MSI as `NotSigned`, matching the manifest and expected unsigned-pilot path.

Release evidence was independently rehashed and matches both `release-manifest.json` and `SHA256SUMS.txt`:

- `artifacts\release\EquipmentTrackingPlatform-0.9.3-alpha.1-win-x64-UNSIGNED-PILOT.exe` — 70,289,687 bytes; SHA-256 `7fc0b209c45404b955878a490f515510c249993e31dc696737bcb380735a5f61`.
- `artifacts\release\EquipmentTrackingPlatform-0.9.3-alpha.1-win-x64-UNSIGNED-PILOT.msi` — 58,154,645 bytes; SHA-256 `71550a1059d586829ae32e96d44787038abe2d4579734d66cca7568c3b606872`.
- `artifacts\release\release-manifest.json` — 1,246 bytes; SHA-256 `fa678706526cecfda633885ab673c6c718d1df0b944ea290d0598ab79b355830`.
- `artifacts\release\SHA256SUMS.txt` — 360 bytes; SHA-256 `7bcc9c6b7ad428d85f9e97f76e8e01213010ae623919037b1e9dadefb8c86a8d`.
- The conventional publish audit verified all 425 advertised payload hashes totaling 160,661,663 bytes. Including its `SHA256SUMS.txt`, the folder contains 426 files totaling 160,703,944 bytes.
- The portable publish EXE and `artifacts\installer\EquipmentTrackingPlatform-0.9.3-win-x64.msi` independently match the versioned release EXE/MSI sizes and hashes.

These artifacts are unsigned and restricted to synthetic-data pilot use. Physical pointer behavior, light/dark-theme and 100%/125%/150%/200% DPI layout, physical scanner/WPF focus timing, and disposable installed-product upgrade/rollback acceptance remain pending target-computer work; this verification did not install or uninstall software.

## Verified release baseline — 0.9.2-alpha.1

## Windows release gate verified for 0.9.2 — 2026-08-10

The final canonical command `.\scripts\build-release.ps1 -AllowUnsignedPilotBuild` completed successfully in 56.7 seconds after the compiled help-text wording correction. It reran repository validation and all 103 automated tests (103 passed, 0 failed, 0 skipped), completed the application and installer dependency inventories/vulnerability audits with no reported vulnerable packages, produced an offline-runtime report with no findings, published both self-contained `win-x64` modes, and built the WiX MSI.

The verified release identity is application `0.9.2-alpha.1`, file/assembly `0.9.2.1` / `0.9.2.0`, MSI product version `0.9.2`, database schema version 5, and the stable MSI UpgradeCode. The release manifest records `SelfContained=true`, `OfflineRuntime=true`, `PortableSingleFile=true`, `AuthenticodeSigned=false`, `TestsSkipped=false`, and release use `UNSIGNED SYNTHETIC-DATA PILOT ONLY`; it was created at `2026-08-10T22:18:58.0745959-06:00`.

Independent Windows Installer inspection reports ProductName `Equipment Tracking Platform`, ProductVersion `0.9.2`, ProductCode `{8D8E7703-8AF8-407A-BC15-D0C27C9F372B}`, UpgradeCode `{C6534286-9C99-45F3-A3AF-F70508F03208}`, Manufacturer `58 SOW`, and `ALLUSERS=1`. Independent Authenticode inspection reports both the EXE and MSI as `NotSigned`, matching the manifest and expected unsigned-pilot path.

Release evidence was independently rehashed and matches both `release-manifest.json` and `SHA256SUMS.txt`:

- `artifacts\release\EquipmentTrackingPlatform-0.9.2-alpha.1-win-x64-UNSIGNED-PILOT.exe` — 70,288,174 bytes; SHA-256 `6aec0fbc1427abf90dd0d2b78961eb13f2546e25d361c3a8f37c210c63667cf5`.
- `artifacts\release\EquipmentTrackingPlatform-0.9.2-alpha.1-win-x64-UNSIGNED-PILOT.msi` — 58,142,357 bytes; SHA-256 `6a307652a38e198561002ab59ac33883be777c8fc557d892eaed2763b6056b6d`.
- `artifacts\release\release-manifest.json` — 1,246 bytes; SHA-256 `6ca6b653e2be45dfab6f1e77253aa2c28b4a7b0f59b6eae1c6e4305c65aa21b6`.
- The conventional publish audit verified all 425 advertised payload hashes, totaling 160,658,591 bytes. Including the publish folder's `SHA256SUMS.txt`, the directory contains 426 files totaling 160,700,872 bytes. The installer intermediate `artifacts\installer\EquipmentTrackingPlatform-0.9.2-win-x64.msi` is 58,142,357 bytes.

These artifacts are unsigned and restricted to synthetic-data pilot use. Physical wedge-scanner/WPF focus timing and disposable installed-product upgrade/rollback acceptance remain pending target-computer work; the source/build verification did not install or uninstall software.

## Verified prior baseline — 0.9.1-alpha.1

### Source and portable checks recorded for 0.9.1

- Compiled all 117 non-generated C# application/test files during the verified Windows release gate; no compiler errors were found.
- Parsed every source XAML, project, WiX, props/config, and JSON file; all were well formed. Each declared XAML code-behind event handler was found.
- Confirmed application version `0.9.1-alpha.1`, file/assembly versions `0.9.1.1` / `0.9.1.0`, MSI product version `0.9.1`, database schema version 5, stable MSI UpgradeCode, and release-manifest schema value 5.
- Exercised migration-5 and model-catalog SQL with SQLite: legacy `Model` values backfilled into `PartNumber`, case-insensitive mapping upsert succeeded, and matching device model names updated.
- Added tests for all eight supplied field scanner samples, record-code validation/PNG generation, model-catalog migration/reuse, and separate PDF model/part output.
- Rendered a representative record ID and QR overlay against the approved 1297 template at 300 DPI. The code fits the unused footer gaps without covering form content.
- Decoded the rendered QR image back to `ETP1297:TX-20260810-143025-1A2B3C4D`.
- Recomputed the clean template SHA-256 as `00daa4ac652d592f03554e1d8e2ea9ec6083b30e9c9659330fe1dad32e599051`; the source template was not modified.
- Confirmed the updater checks MSI ProductName, stable UpgradeCode, strictly newer numeric version, SHA-256/size against the companion manifest, offline Authenticode trust, pending Recovery work, and a verified pre-update backup before starting elevated Windows Installer.
- Added an end-to-end preparation/finalization regression test using entered customer `MSgt Test T Testing` and synthetic PDF signer `MSgt Smaroff, Liam D`; the approved template's `ISSUED TO` name row and saved customer remain the entered identity while signer/certificate metadata is retained separately.
- Visually rendered the approved template and enumerated both canonical AcroForm fields and page widgets to confirm `ISSUED TO SIGNATURE` / `ISSUED TO: NAME, GRADE, ORGN` are customer fields and `ISSUED BY SIGNATURE` is the technician field. Automated tests cover the corrected defaults and legacy-settings repair.
- Confirmed the release safeguards still require application and installer dependency audits, signing, checksums, manifest output, test execution for signed field candidates, build-server shutdown and server-disabled compilation around clean WPF generated state, and the validated shortcut/icon authoring.

### Windows release gate verified for 0.9.1 - 2026-08-10

The complete release pipeline was executed on Microsoft Windows `10.0.26100` x64 with Windows PowerShell `5.1.26100.4652` and the pinned .NET SDK `10.0.110`:

```powershell
.\scripts\build-release.ps1 -AllowUnsignedPilotBuild
```

The command completed successfully with:

- restore and compilation passed;
- 89 automated tests passed, with 0 failed and 0 skipped;
- project validation passed;
- application and installer dependency inventories/vulnerability audits completed without reported vulnerable packages;
- the offline-runtime report contained no findings;
- conventional self-contained and portable single-file `win-x64` publishing passed;
- WiX 6.0.2 built the per-machine MSI successfully; and
- release-manifest sizes and SHA-256 values matched the generated EXE/MSI and `SHA256SUMS.txt`.

The `0.9.1-alpha.1` canonical gate passed after the focused and full Debug test runs. The earlier persistent-build-server correction was also verified by two consecutive `0.9.0-alpha.1` gates in the same working folder with no manual cleanup, retry, or delay; the second run recreated Debug and Release `App.g.cs` and `Views\DashboardView.g.cs` after its recorded start time. The 0.9.1 EXE, MSI, manifest, publish checksums, audit JSON, and offline report were independently rechecked.

Release output:

- `artifacts\release\EquipmentTrackingPlatform-0.9.1-alpha.1-win-x64-UNSIGNED-PILOT.exe`
- `artifacts\release\EquipmentTrackingPlatform-0.9.1-alpha.1-win-x64-UNSIGNED-PILOT.msi`
- `artifacts\release\release-manifest.json`
- `artifacts\release\SHA256SUMS.txt`

The initial run exposed missing `System.IO` imports in the updater/Authenticode services. A failed network audit then left a generated non-JSON report that the next source-validation pass tried to parse. The imports were restored, and source validation was narrowed to non-generated files while retaining strict JSON/XML checks and accurate error paths. Later reruns reproduced both a Windows Explorer handle on an otherwise emptied WiX `obj` directory and intermittent `CS2001` failures for deleted WPF `App.g.cs`/`DashboardView.g.cs` outputs. Cleanup now continues past a locked directory only after proving it empty, stops persistent .NET build servers before deleting WPF intermediates, and disables build-server reuse throughout the release chain. Any residual generated state or failed server shutdown remains a hard failure. No validation rule was suppressed.

Unsigned pilot builds are the normal personal-development path and Windows `Unknown Publisher` is expected. They remain clearly labeled by the build and manifest for synthetic-data pilot use. The optional organization-controlled signing path was not exercised and is **unverified**.

## Required gate for every release

Repeat the canonical command from the repository root and do not accept a build whose tests, validation, dependency audit, offline scan, publish, MSI build, or checksum verification fails. For an organization-signed candidate, use the existing certificate/thumbprint options and verify Authenticode separately; code signing is not required for the unsigned developer/pilot workflow.

## Required target-computer acceptance

- On a disposable target, upgrade installed `0.9.0` products to `0.9.1`; confirm the Program Files DLL is replaced, data is preserved, all older related registrations are removed so exactly one `0.9.1` registration remains, downgrades are refused, and rollback is rehearsed. This source/build verification did not install or uninstall software.
- Upgrade an installed `0.9.1` disposable target to `0.9.2`; confirm the new payload is installed, per-user data is preserved, exactly one related `0.9.2` registration remains, the older version is removed, downgrades are refused, and rollback custody is maintained.
- Scan each supplied device format with the actual wedge scanner, both with and without an Enter suffix; verify one submission, correct values, and focus on the next row.
- Type and commit a multiword common model such as `EliteBook 830 G8`; confirm each space remains while typing and the normalized value persists through SQLite, search, PDF, and Excel output.
- Create and print a synthetic 1297, then with Dashboard open and focus in separate trials on the navigation button, Refresh, a blank Dashboard surface, and a read-only result row, scan both halves of the two-copy Letter sheet without clicking search or pressing Enter. Prove exact active/archive lookup, automatic scope switching, and deferred lookup when a Dashboard refresh is still busy. Separately verify the scope ComboBox keeps native type-selection and the focused search box keeps native editing rather than either input being redirected; also verify active-device lookup from Equipment Status.
- Verify known model reuse, unknown-model prompting/skip, corrected mapping reuse, search, SQLite, Excel, and backup/restore behavior.
- Complete `FIELD-TEST-CHECKLIST.md` and obtain records, security, software-distribution, and operational-owner approval before real records are used.

## Security statement

Static validation and automated tests reduce risk but do not prove vulnerability-free behavior or constitute DISA certification, AFNET approval, RMF authorization, or an Authority to Operate.
