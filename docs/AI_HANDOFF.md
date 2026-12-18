# AI and developer handoff

Start with [../AGENTS.md](../AGENTS.md), then read [PROJECT_STATUS.md](PROJECT_STATUS.md) in full. Those files contain repository rules, architecture, workflow guarantees, verification evidence, and outstanding acceptance work. The checked-out source is authoritative; do not replace it with an older release archive or generated output.

## Published baseline

Current verified build: **0.9.14-alpha.1 / MSI 0.9.14**, 222 tests, published as `v0.9.14-alpha.1` (2026-12-17). Adds red required-field stars on the eight required New intake fields (duty phone star 10% larger) (`RequiredMarkStyle`/`RequiredMarkLargeStyle` Runs; the phone label pins LineHeight so its box stays aligned).

Previous build: **0.9.13-alpha.1 / MSI 0.9.13**, 221 tests, published as `v0.9.13-alpha.1` (2026-12-09). Field-incident fixes: startup relink of moved 1297s (signed files only on SHA-256 match, audited), persistent failed-backup banner, backup temp-file cleanup, single unhandled-error box, OneDrive-tagged local files accepted by backup, new startup checks, and CAC certificates read directly from the card (PIV) instead of the Windows smart-card cache. CAC reads use `PivCardReader` first; the CSP path is a fallback and a logged cross-check. Not verified on real CAC hardware.

Previous build: **0.9.12-alpha.1 / MSI 0.9.12**, 197 tests, published as `v0.9.12-alpha.1` (2026-10-24). UI redesign: queue-first Dashboard/Equipment status with a side panel, bar list instead of pie chart, left-hand keymap with old keys as aliases. The PieChart control and `MainWindowViewModel.PageTitle` remain in source but are unused.

Earlier build: **0.9.11-alpha.1 / MSI 0.9.11**, 197 tests, published as `v0.9.11-alpha.1` (2026-10-20). It pins the .NET 10.0.13 runtime and app host for self-contained builds (CVE-2026-84008 / CVE-2026-70162); the NuGet audit cannot see runtime-bundled libraries, so check shipped file versions when runtime advisories appear.

Published release: **0.9.10-alpha.1 / MSI 0.9.10**, 194 tests, published as `v0.9.10-alpha.1` (2026-10-12); age labels shown to users are day ranges only (the user asked not to name the colours).

Prior verified build: **0.9.9-alpha.1 / MSI 0.9.9**, schema 6, 193 tests and the full canonical release gate passing on 2026-10-12; not yet published. Status chips are colored by `ShopAge` bands, replacing the overdue highlight/setting; `FiftyRecordScenarioTests` covers 50 records end to end. Use a real off-screen window when asserting DataGrid star-column widths.

Superseded build: **0.9.8-alpha.1 / MSI 0.9.8**, schema 6, 184 tests and the full canonical release gate passing on 2026-10-12; not yet published. It adds the Dashboard next-step note, row menu/shortcuts, Hide/Show chart, and part-to-model learning (equal keys only). Dashboard shortcuts must use Alt/Ctrl because plain letters route to search.

Superseded build: **0.9.7-alpha.1 / MSI 0.9.7**, schema 6, 172 tests and the full canonical release gate passing on 2026-10-11; not yet published. It adds Dashboard live search/clear, Show filters, Days open, saved searches, result counts, a Graphite theme, a compact 1297 table, and Intake catalog suggestions, and fixes Picked up today. Never use SQLite's localtime modifier here (it returns NULL on winsqlite3). See `PROJECT_STATUS.md`.

Prior verified release: **0.9.6-alpha.1 / MSI 0.9.6**, schema 6, with all 154 tests and the full canonical release gate passing. Intake now offers Print two 1297 copies after successful finalization, using the existing readable printing and signed-original safeguards. New/reset intake clears the completed print target; errors do not undo finalization. Publication is authorized on 2026-09-25 as `v0.9.6-alpha.1`. See `PROJECT_STATUS.md` and `VALIDATION.md`. The 0.9.4 baseline below is historical context. No installation was performed.

- Repository: https://github.com/LSmaroff/Equipment-Tracker
- Branch: `main`; release tag: `v0.9.4-alpha.1`.
- Application `0.9.4-alpha.1`, MSI `0.9.4`, SQLite schema `6`.
- Canonical unsigned release gate: 145 tests passed, zero failed/skipped; validation, dependency audits, offline-runtime review, both EXE publish modes, and MSI creation passed.
- Exact artifact hashes, MSI identity, limitations, and historical evidence: [../VALIDATION.md](../VALIDATION.md).
- Feature history: [../CHANGELOG.md](../CHANGELOG.md); user instructions: [../README.md](../README.md).

## Preserve these behaviors

New Intake customer text remains authoritative independently of signer identity. Model names support spaces, Dashboard typing/scanning routes to search, and the redesigned Dashboard keeps every command and named element the code-behind uses (Device distribution is now a bar list; the PieChart control is unused). Existing check-in and full closeout workflows are unchanged.

Partial pickup selects/scans multiple devices from one 1297, prepares a separate copy from the preserved signed intake, crosses out only that pickup's selected devices, and requires a new verified Pickup Signature before marking them Returned. All signed receipts stay beneath the same parent record; the final subset archives the parent. Preserve transactional persistence, recovery, original signed documents, audit evidence, migration, backup, and restore protections.

Recognition stays offline and conservative: exact known identity, unambiguous exact serial history, and operator-maintained part/model catalog. Never infer a device model from a serial prefix alone.

## Next verification work

Use synthetic data for physical scanner timing, real Adobe/CAC signing, target DPI/theme checks, and disposable-machine MSI install/upgrade/rollback tests. These physical acceptance checks have not been completed by the automated gate. Do not modify operational records or claim organizational approval.

## Build and publication

From the root in Windows PowerShell, run `./scripts/build-release.ps1 -AllowUnsignedPilotBuild`. Do not bypass tests, validation, security, offline review, signatures, or backup safeguards to obtain a pass.

Release assets contain the verified MSI, portable EXE, manifest, and SHA-256 checksums. Generated build output and local QA transcripts are intentionally excluded from Git; the source-controlled validation record contains their results. No private AI chat/session exports, credentials, operational databases, or operational PDFs belong in this repository. Only the approved cleaned PDF template is included.

The unsigned build is `UNSIGNED SYNTHETIC-DATA PILOT ONLY`. Publishing it does not establish operational authorization. Any future commit, push, or release publication requires user authorization under AGENTS.md.
