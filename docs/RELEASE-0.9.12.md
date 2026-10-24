# Equipment Tracking Platform 0.9.12-alpha.1 — UI redesign

A cleaner, denser layout with the same workflows. Every command, record, PDF, and signature step works as before.

- **Queue-first Dashboard.** One toolbar row (Active/Archive, search, Show, saved searches), a stat strip with the days-in-shop key, a full-height 1297 table, and a side panel for the selected 1297: full ID with copy, organization, devices, issue date, age, the suggested next step, and every action with its shortcut. Org and Issued moved from the table into the panel.
- **Equipment status** uses the same layout: the update form sits beside the selected device with Save status always visible. Part number, issue date, and the full 1297 ID are in the panel.
- **Device distribution** is a sorted bar list with visible labels, counts, and percentages instead of the pie chart.
- **Slimmer shell:** no separate top bar, slimmer navigation, thinner status bar. Neutral Dark and Light palettes; Graphite unchanged. Denser controls and table rows; long values show in full on hover.
- **New intake** marks finished steps and explains locked sections.
- **Left-hand keyboard map:** Alt+1–5 switch sections and F1 opens How to use. Dashboard: Alt+S pickup, Alt+D documents, Alt+F open PDF, Alt+R print, Alt+C close out, F5 refresh. The 0.9.8–0.9.11 keys (Alt+P, Ctrl+O, Ctrl+P, Enter) still work. How to use has a shortcuts card.
- **Fixed:** drop-down lists were 10 px taller than intended.

Still ships the patched .NET 10.0.13 runtime from 0.9.11.

Application `0.9.12-alpha.1`; MSI `0.9.12` (upgrades 0.9.11 and earlier); database schema `6` (no migration).

This is an **unsigned synthetic-data pilot pre-release**, not operational authorization. Hands-on keyboard, dialog, high-contrast, and display-scaling checks on a test workstation are still recommended (see `FIELD-TEST-CHECKLIST.md`). See `VALIDATION.md`.
