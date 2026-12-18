# Equipment Tracking Platform 0.9.14-alpha.1 — required-field markers

- **Required fields are marked.** New intake shows a red star after every required field: part number, serial number, technician name and grade, first name, last name, duty phone, organization, and ticket number. The duty phone star is 10% larger than the others.
- **Includes all 0.9.13 field-incident fixes:** moved 1297s are relinked at startup (signed files only on a SHA-256 match, audited), failing scheduled backups show a persistent warning, temporary backup files are cleaned up, nested error boxes no longer crash the app, files moved back from OneDrive can be backed up, and CAC certificates are read directly from the card.

Application `0.9.14-alpha.1`; MSI `0.9.14` (upgrades 0.9.13 and earlier); database schema `6` (no migration). Still ships the patched .NET 10.0.13 runtime.

This is an **unsigned synthetic-data pilot pre-release**, not operational authorization. See `VALIDATION.md`.
