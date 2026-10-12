# Equipment Tracking Platform 0.9.7-alpha.1

Dashboard search is now live, records are easier to triage, and Intake suggests catalog part/model pairs while typing.

- **Live search and clear.** The 1297 list updates shortly after typing or deleting stops; Enter and Search still work. An **×** inside the search box (or **Esc**) clears the search and shows every record again. Scanned 1297 QR codes still resolve directly to their record, including switching between Active and Archive.
- **Show: Ready for pickup / Overdue.** *(Overdue and its setting were replaced in 0.9.9 by age-colored status chips and Old / Too old filters.)* A new filter lists active 1297s with at least one device ready for pickup, or active 1297s open at least the overdue threshold (oldest first). The threshold is **Settings → Overdue after (days)**, default 14.
- **Days open.** A sortable column shows calendar days since intake; overdue rows are highlighted.
- **Saved searches.** Save the current search text, choose it later from a list, or remove it. Saved searches are stored with application settings (up to 20).
- **Result count.** The list shows "N of M records" when a search or filter is active.
- **Graphite appearance.** A neutral charcoal theme with a teal accent, added next to Dark, Light, and System under Appearance. Nothing changes unless a technician selects it.
- **Readable 1297 table.** At the default window size every column is now fully visible. The 1297 ID column shows only the short unique code (hover for the full ID; scanning and search still use the full ID), headers are shortened to Org, Qty, and Days, and Closed appears only in Archive while Days appears only in Active.
- **Catalog suggestions in Intake.** After two typed characters in Part number or Model name, matching operator-catalog entries appear; Up/Down + Enter or a click fills both fields. Scanned values never open the list, and manual entry is unchanged.

### Fixed

- **Picked up today** always showed 0. The Windows-serviced SQLite returns NULL for its `localtime` date modifier, so the count never matched. Dates are now compared using the local calendar date stored with each timestamp. A regression assertion was added and the validator rejects future use of that modifier.

Application `0.9.7-alpha.1`; MSI `0.9.7`; database schema `6` (no migration). Settings gain `OverdueDays` and `SavedDashboardSearches`; older settings files load with defaults.

This is an **unsigned synthetic-data pilot pre-release**, not operational authorization. Physical scanner/printer/Adobe/CAC and disposable-machine MSI installation/upgrade acceptance remain outstanding. See `VALIDATION.md` for release verification evidence.
