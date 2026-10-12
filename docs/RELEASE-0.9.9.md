# Equipment Tracking Platform 0.9.9-alpha.1

Dashboard status chips now show at a glance how long each active 1297 has been in the shop.

- **Age-colored status chips.** The Status column shows the status text inside a chip colored by days since intake: green **New** (0–7), blue **Average** (8–14), amber **Old** (15–28), red **Too old** (29+). A legend sits above the table. Hover over a chip for every status and the exact age.
- **Old / Too old filters.** Show now offers Ready for pickup, Old (15+ days), and Too old (29+ days); the age filters list the oldest first.
- **Overdue replaced.** The overdue row highlight and the Overdue after (days) setting from 0.9.7 are removed; the fixed age bands replace them.
- **Cleaner status lists.** An active record no longer lists "Returned" for devices already picked up.
- **50-record scenario test.** Every query, filter, search path, QR lookup, next-step suggestion, model lookup, and rendered chip color is checked against 50 synthetic 1297s.

Application `0.9.9-alpha.1`; MSI `0.9.9` (upgrades 0.9.8 and earlier); database schema `6` (no migration). Includes everything in 0.9.7 and 0.9.8.

This is an **unsigned synthetic-data pilot pre-release**, not operational authorization. Physical scanner/printer/Adobe/CAC and disposable-machine MSI acceptance remain outstanding. See `VALIDATION.md`.
