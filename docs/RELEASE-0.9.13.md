# Equipment Tracking Platform 0.9.13-alpha.1 — field-incident fixes

Fixes found while diagnosing a fielded laptop where OneDrive silently moved the Documents folder (and every 1297 with it) and scheduled backups had failed unnoticed for four months.

- **Moved 1297s are found again.** At startup, a 1297 whose saved path is missing is relinked to the same place under the current records folder. Signed records are relinked only when their SHA-256 matches what was recorded; each relink is audited.
- **Each customer's CAC reads as that customer.** New intake reads certificates directly from the inserted card instead of the Windows smart-card provider's cache, which had returned the same person for every card. It warns if the card matches the previous 1297's customer.
- **Failing backups are visible.** A red warning stays above the status bar while the latest scheduled backup has failed, showing the last success and the reason.
- **No more leftover temporary database files** after failed backups; startup removes old ones.
- **No more crash from nested error boxes** after a Windows font error.
- **Files moved back out of OneDrive can be backed up** when their contents are local; links and online-only files are still refused.
- **Startup checks** report missing 1297 files and a Documents folder redirected into OneDrive, and the log names each warning.

Application `0.9.13-alpha.1`; MSI `0.9.13` (upgrades 0.9.12 and earlier); database schema `6` (no migration). Still ships the patched .NET 10.0.13 runtime.

This is an **unsigned synthetic-data pilot pre-release**, not operational authorization. See `VALIDATION.md`.
