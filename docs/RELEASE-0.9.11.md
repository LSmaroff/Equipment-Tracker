# Equipment Tracking Platform 0.9.11-alpha.1

**Security update — recommended for every workstation running 0.9.10 or earlier.**

- Security: CVE-2026-84008 (high) and CVE-2026-70162 (moderate) are .NET denial-of-service flaws in System.Security.Cryptography.Pkcs, which the app uses to read PDF signatures. Self-contained builds through 0.9.10 bundled the vulnerable .NET 10.0.10 runtime (the package audit cannot see runtime-bundled libraries). 0.9.11 pins the 10.0.13 servicing runtime and app host for both the MSI payload and the portable EXE, and lifts PDFsharp-WPF's transitive Pkcs 8.0.1.

Fixes from an independent code review:

- Model-name learning no longer treats legacy records whose model field held the part number as a model name.
- Days in shop, status-chip colours, age filters, and Picked up today use each record's local date even when the intake was dated by a UTC signature time.
- Filling models within an intake never overwrites text typed into a row that has not been updated yet.
- The record count reads "250 of N" when more records exist than the list loads.

No interface or workflow changes. Application `0.9.11-alpha.1`; MSI `0.9.11` (upgrades 0.9.10 and earlier); database schema `6`.

This is an **unsigned synthetic-data pilot pre-release**, not operational authorization. See `VALIDATION.md`.
