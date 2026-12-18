# Changelog

## Unreleased — 2026-12-13
- Added the first source-linked Sales Invoice flow from an approved outbound weigh ticket, with provisional-price snapshots and a one-invoice-per-outbound guard.
- Added seller-settlement revisions, nullable row/expense inputs, Rial calculations, preliminary grade-weight analysis, original-file BLOB/hash preservation, and review/approval gates without accounting or inventory posting.
- Added settlement header/row/cost change history, invoice-level browsing of every settlement revision, an audited manager return-to-draft path, reset-preview counts for costs/history rows, and routing of sales approvals through their detail views.
- OCR, operational posting, and production-ready accounting/expense links remain out of scope; the Windows GitHub Actions domain tests and x64 build passed (Run `50304132364`). C# migration execution through the app's SQLite provider, Backup/Restore integration, and Windows 8.1 validation remain pending.

## 0.1.0-foundation — 2026-11-29
- Initialized private product repository and engineering documentation.
- Added WPF/.NET Framework 4.8 x64 solution and local SQLite database.
- Added first-run administrator setup and login.
- Added PBKDF2 password hashing and per-user private-key issuance/rotation (SHA-256 hash stored).
- Added party quick-add, product-group/product quick-add, base bank and operation catalogs.
- Added weigh-ticket intake with gross/tare/net validation and REVIEW status.
- Added manager review queue; approval changes status only, no financial/inventory posting yet.
- Added SQLite online backup, integrity verification, SHA-256, retention and backup on exit.
- Added administrator-only restore with backup-before-restore and schema/admin compatibility checks.
- Added administrator-only reset with preview, exact confirmation, pre-reset backup and audit event.
- Added 9 automated domain tests; Windows Server 2022 CI Build and tests passed.
- Added Inno Setup Foundation Alpha installer with .NET Framework 4.8 offline prerequisite.
- Production modules still pending: purchase, sales, sorting, inventory, basket custody, banking, cheques, settlements, double-entry accounting and Excel/CSV import/export.
