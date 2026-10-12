# Equipment Tracking Platform 0.9.8-alpha.1

Fewer steps on Dashboard and better model-name learning at intake. Layout, navigation, and the signed pickup/closeout workflows are unchanged.

- **Next-step note.** Selecting a 1297 shows a short note above the table with the likely next action, e.g. Start pickup (Alt+P) when devices are ready or Documents for archived records. It only offers the existing commands.
- **Row actions and shortcuts.** Right-click a row for Start pickup, Close out, Documents, Open PDF, Print, or Copy full 1297 ID. Double-click opens Documents; Enter opens the PDF. Alt+P, Alt+C, Alt+D, Ctrl+O, and Ctrl+P work anywhere on Dashboard; plain letters still go to search.
- **Hide/Show chart.** Device distribution can be folded away so the 1297 table uses the full width; the choice is remembered on the workstation.
- **Smarter part/model learning.** A model entered once in an intake fills the other devices with the same part number; matching ignores capitals, spaces, and dashes and falls back from an option suffix such as #ABA; consistent models from saved records are reused when the catalog has none. Nothing is guessed from prefixes, and a typed model always wins.

Application `0.9.8-alpha.1`; MSI `0.9.8` (upgrades 0.9.7 and earlier); database schema `6` (no migration). Settings gain `DashboardChartCollapsed`; older settings files load with the chart shown. Includes everything in 0.9.7 (see `RELEASE-0.9.7.md`).

This is an **unsigned synthetic-data pilot pre-release**, not operational authorization. Physical scanner/printer/Adobe/CAC and disposable-machine MSI acceptance remain outstanding. See `VALIDATION.md`.
