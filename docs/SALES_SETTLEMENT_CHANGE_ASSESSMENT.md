# Sales Invoice Settlement Enhancement — Pre-Implementation Assessment

**Change:** Integrated settlement declaration and grade-distribution analysis in the Sales Invoice workflow  
**Assessment date:** 2026-12-13  
**Status:** Historical pre-implementation assessment. A first integrated foundation is now present in the working tree, but its Build, tests, and migration execution have not been verified.  
**Target:** Existing C# / WPF / SQLite desktop application; offline-first; Windows 8.1 required

> **Scope clarification:** this file is a technical readiness note about the current checkout only. It is not a change to the requested product scope. The required feature remains a child workflow of the existing Sales Invoice; do not build a standalone app or replace the invoice with a generic `SALE` form. The owner-facing functional requirements and developer instruction are in `SALES_SETTLEMENT_DEVELOPER_BRIEF_FA.md`.
>
> **Current product-rule authority:** use version 1.1 of `SALES_SETTLEMENT_DEVELOPER_BRIEF_FA.md` for the requested workflow and analysis. It supersedes earlier price-first/price-band classification and optional/deferred OCR suggestions elsewhere in this assessment: the controlling baseline is the company's sent product, grade, and net weight; OCR is numeric-only in an import preview; arbitrary Type rows are user-correctable and may be split/combined without physical row matching; grade uncertainty must remain explicit; and the original image has one canonical binary copy.
>
> This assessment records the checkout before foundation implementation. The current code adds source-linked invoices and settlement revisions as a non-posting foundation; it does not settle accounting policy, enable OCR, or establish production readiness. See `PROJECT_STATUS.md`, `KNOWN_LIMITATIONS.md`, and the Unreleased section of `CHANGELOG.md` for the working-tree status.

## Executive finding / release gate

At the time of this assessment, the requested enhancement **could not be attached to an existing Sales Invoice**: the Foundation Alpha had no invoice, dispatch link, sales service, or settlement schema. The present working tree now adds an integrated, limited Sales Invoice flow from one approved outbound weigh ticket and an invoice-owned seller-settlement workflow with revision snapshots, incomplete inputs, Rial calculations, preliminary grade-weight analysis, a single canonical BLOB, change history, and review/approval gates.

This is still only a foundation. It has no OCR/Import Preview, multi-product or multi-outbound invoice support, shared attachment service, accounting/inventory posting, or production payment/expense linkage. The approved brief remains the product-rule authority, while unresolved tolerances and accounting rules remain unset. The current working tree is unbuilt and untested; it is not production-ready.

The project is located at `MindMazan/` inside the active repository checkout. Its worktree files are currently untracked in Git; this is a repository-tracking condition, not an alternate project path.

## 1. Repository inspection — current implementation, not target design

| Area | Evidence in current checkout | Impact on this change |
|---|---|---|
| Main navigation | `src/Mazandasht.Desktop/MainWindow.xaml` and `.xaml.cs` expose Dashboard, Catalog, Weighbridge, Reports, Settings. There is no Sales Invoice screen or Sales navigation tab. Quick Action offers a generic document and weigh ticket. | There is no existing invoice screen on which to place the requested action. Do not add a standalone settlement route. |
| Generic SALE document | `Views/QuickDocumentWindow.xaml(.cs)` offers `SALE`, but saves through `DocumentService.CreateReviewDocument(...)`. It has only document type, optional party, amount, and notes. | It has no invoice lines, products/grades, outgoing references, salesman, prices, settlement or history semantics. It is not a Sales Invoice. |
| Actual SQLite schema | `Services/Database.cs` creates `Documents`, `WeighTickets`, `Parties`, `Products`, `ProductGroups`, users, settings, etc. It does **not** create `SalesDocuments`, invoice lines, dispatch links, expenses, payment records, journal tables, grade tables, attachments, or `SchemaMigrations`. The `SalesDocuments`/`Settlements` names in design docs are proposed entities, not current tables. | A schema foundation and versioned migration runner are prerequisites; do not assume design-doc table names already exist. |
| Weighbridge | `Services/WeighbridgeService.cs` stores a product, gross/tare/net, party, vehicle and driver against `Documents`. `WeighTickets` has no inbound/outbound direction, grade, dispatch-line identity, or invoice link. The seed list includes operation names, but the weigh-ticket record does not persist an operation/direction. | Current weigh tickets cannot independently establish the authoritative outgoing product/grade/weight baseline requested by this change. |
| Parties and salesman | `Parties` is generic and has no party-role classification. There is no `Employees` or `Salesman` table/service in executable source. `Session` is a logged-in user, not a salesman-account model. | Do not assume a salesman is a party, employee, user, or partner until the owner selects the existing domain identity. |
| Documents and workflow | `DocumentService` creates generic REVIEW records and `Approve` changes status/audits the action. `DocumentWorkflow` is a state/role guard. The UI itself says posting is not implemented. There is no approval-history table, operational posting service, or reversal engine. | These are reusable lifecycle primitives, not a settlement/accounting engine. Approval must not be wired to generic `DocumentService.Approve` as if it posts. |
| Accounting and expenses | Core contains `MoneyMath`, `WeightMath`, and `JournalEntryValidator`; no `JournalEntries`, `JournalLines`, chart of accounts, payment/expense service, or production posting rules exist in the database/application. `KNOWN_LIMITATIONS.md` explicitly confirms no operational accounting posting. | The request’s “existing accounting services” do not exist in this checkout. Posting rules and account mapping need approved architecture and implementation before finalization. |
| Attachment/document management | There is no attachment repository/service/table. `DocumentService` manages generic operational-document headers, not uploaded files. | Byte-preserving storage, access, history, and backup integration need a shared attachment capability; do not claim an existing DMS can be reused. |
| UI architecture | Views inherit `WorkspaceForm` and use WPF event handlers/code-behind. Search found no `ViewModel`, `INotifyPropertyChanged`, `ICommand`, or MVVM toolkit in executable source. | The requested MVVM architecture is not yet present. A settlement should use an explicit ViewModel/Application service boundary, without introducing an unapproved framework dependency. |
| Migrations and backups | `Database.Initialize()` runs inline `CREATE TABLE IF NOT EXISTS`; there is no versioned migration registry. `BackupService.CreateBackup()` backs up one SQLite database file. | Add a migration baseline/runner before changing schema. If original files live outside SQLite, backup/restore must include them in an integrity-checked bundle. |
| Runtime/dependencies | Desktop project targets `net48`, C# 7.3, WPF, x64, `System.Data.SQLite.Core 1.0.119.0`. No chart, PDF-viewer, OCR, or MVVM package is referenced. | Existing declared target is compatible with the requested stack, but Windows 8.1 has not been verified; any new native/chart/PDF/OCR dependency needs explicit verification. |

## 2. Existing files/classes that are conditionally affected

This is an impact inventory, not a commitment to change each file. The final list depends on the approved Sales/Invoice architecture.

### Existing integration points

- `src/Mazandasht.Desktop/MainWindow.xaml` and `MainWindow.xaml.cs` — only after a real Sales Invoice module exists: expose the invoice action and host an integrated closable Workspace tab. Keep the settlement inside that invoice context; do not add an independent sidebar application.
- `src/Mazandasht.Desktop/Views/WorkspaceForm.cs` — current tab-host integration point. The approved design may use an invoice-owned child tab; a modal window is also allowed by the request, but a resizable child tab is recommended for a 60-row grid and analysis panel.
- Existing future Sales Invoice view/service/schema — **not present**; must be identified or approved as prerequisite scope.
- `src/Mazandasht.Desktop/Models/Models.cs` — current models have no invoice/settlement domain. Prefer focused domain/application models rather than adding financial rules to UI row DTOs.
- `src/Mazandasht.Desktop/Services/Database.cs` — current schema bootstrap; replace/augment with a versioned migration runner before adding these tables. Do not keep extending a single inline SQL string as the migration strategy.
- `src/Mazandasht.Desktop/Services/BackupService.cs` and `ResetService.cs` — required only if the approved file-storage design adds external files, because current backup/reset covers the SQLite database and current operational tables, not a settlement attachment store.
- `src/Mazandasht.Desktop/Services/DocumentService.cs` and `src/Mazandasht.Core/Domain/DocumentWorkflow.cs` — lifecycle concepts may be reused, but a settlement approval use case must also validate invoice, attachment, reconciliation, authorization, idempotency, audit, and posting atomically. The current generic `Approve` is insufficient.
- `src/Mazandasht.Desktop/Mazandasht.Desktop.csproj` — change only if an approved PDF/chart/OCR/native dependency is selected; no new package is assumed in this assessment.

### Reusable primitives that exist

- `Database.Open()` — local SQLite connection with foreign keys and busy timeout; it is not a repository/UoW abstraction and does not apply migrations.
- `Session` — current user identity/role context; current authorization is coarse and not a complete permission matrix.
- `MasterDataService.GetProducts()` / `Database.GetParties()` — basic lookups only; neither provides grades, employees, or salesman roles.
- `WeighbridgeService` — weigh-ticket creation/query only; current rows do not identify an outgoing dispatch or grade.
- `MoneyMath.RoundFinalRial()` and `WeightMath` — arithmetic primitives. Financial storage is whole-rial `Int64`, calculations use `decimal`; weight precision is independent.
- `JournalEntryValidator.IsBalanced()` — validates a candidate balanced journal; it does not create journals, select accounts, post, reverse, or prevent duplicate postings.
- `AuditEvents` — basic event logging exists, but not before/after field history or a full approval record.

### Infrastructure that is not reusable because it is absent

There is no executable Sales Invoice/line/dispatch-link model, Salesman account, outgoing-grade registry, expense/payment workflow, settlement repository, attachment/document-file service, accounting transaction engine, journal schema, Posting Rule registry, reversal workflow, or versioned SQLite migration framework. These gaps must not be hidden behind generic `Documents` or simulated with UI-only records.

## 3. Required UI changes — after the invoice prerequisite is approved

1. **Entry point:** add `اعلام صافی` to the existing Sales Invoice view (not the shell’s generic Quick Document form). It opens a resizable child tab for this invoice, or an approved modal. Preserve the invoice identity and selected outgoing references throughout navigation.
2. **Context summary:** invoice number/status, salesman/account, product(s), linked dispatch/weighbridge references, outgoing grade and net-weight totals, and provisional invoice prices. Values are read-only references to their source records; corrections must be made through the owning workflow.
3. **Original document:** prominent `بارگذاری تصویر صافی`; accept image and PDF; allow draft without a file; block final approval until the required original file is linked and verified.
4. **Settlement grid:** editable rows with row number, non-authoritative `Type 1 … Type N` label, product when multi-product, optional quantity/gross/tare, net weight, unit selling price, calculated line total. Net weight and price are mandatory for price classification. Add/remove/edit rows; show imported, corrected and confirmed values distinctly; no row-count or row-name matching to dispatch grades.
5. **Financial section:** commission percentage and amount synchronize using the last-edited field; freight defaults to zero; other expenses are multiple independently traceable rows. Show Gross Sales, Commission, Freight, Other Expenses and Net Settlement separately. Positive net is receivable from salesman; negative is payable to salesman.
6. **Analysis panel:** all six required views (outgoing vs settlement distribution, classified settlement rows, cumulative boundaries, severity, feasible allocation min/max, drill-down) are embedded in the same settlement view. Use actual confirmed input data only.
7. **Review/approval:** preserve provisional invoice prices and show deltas. Corrections after approval create a new audited revision/reversal/adjustment; they do not overwrite approved history.
8. **OCR:** optional local data-entry assistant only. It must never alter the uploaded original, auto-approve extracted values, or become a separate product. It can be deferred until its Windows 8.1/offline dependencies and accuracy workflow are approved.

## 4. SQLite migration and persistence plan

### Migration prerequisite

The current database has no `SchemaMigrations` table/version. First establish a migration baseline for existing Foundation Alpha databases and prove that opening an existing database does not drop, reseed, or rewrite operational data. Then add incremental migrations. Do not assign a migration version number until the approved baseline/upgrade strategy is defined.

### Proposed logical additions (names are provisional; finalize against the approved Sales schema)

- A settlement record that is a **child of the originating Sales Invoice**, with explicit invoice ID, salesman/account reference, status, created/approved metadata, idempotency key, and algorithm/configuration version. If the common `Documents` envelope is retained, use a type-specific extension keyed by its document ID; do not create a second generic document header.
- Settlement line rows with product and exact decimal weights/prices. Preserve the original imported/OCR snapshot separately from each corrected value and the approved value; keep row label as display-only data.
- Price-reference snapshots tied to the authoritative outgoing invoice/dispatch grade lines: original provisional price, confirmed reference price, approved interval/tolerance, confirmation actor/time. Reuse the future authoritative grade/dispatch records; do not duplicate them into a new free-text grade master.
- Expense rows linked to the settlement, with description, amount, category, payee, payer/payment state, and supporting-file link. Reuse the shared expense/payment service if and when it exists; do not create a second expense ledger.
- Attachment metadata and a single shared attachment service: unique ID, original name, verified media type, byte length, SHA-256, storage key, creator/time, and links to settlement and invoice history. Store the uploaded bytes unchanged; do not recompress, normalize, or overwrite the original.
- Persist an approved analysis snapshot (algorithm version, input hash, weight reconciliation, price classifications, cumulative results, allocation bounds, and approval reference) so historical invoice inspection reproduces the result that was approved. Draft analysis can be recomputed from its current inputs.
- Approval/correction/posting references with actor, timestamp, reason, correlation/idempotency keys, and immutable before/after values. Existing `AuditEvents.Details` alone is insufficient to satisfy the requested field-level history.

### Attachment storage / backup decision

Two viable patterns need owner approval:

- Store file bytes as SQLite BLOBs: the current single-file SQLite backup includes the bytes, but databases and backup duration can grow significantly.
- Store immutable original files in an app-managed local file store and metadata/hash in SQLite: this avoids large BLOBs, but requires a new atomic backup/restore bundle (database + attachments + manifest) and missing-file/hash verification. The current `BackupService` alone would not preserve these files.

Recommendation: managed local file store plus an integrity-checked backup bundle, subject to approval and tests. The source must remain byte-identical; a content hash is a verification value, not permission to replace or deduplicate a distinct attachment record.

## 5. Exact grade-distribution and reconciliation algorithm

All calculations are per product. Never combine products into one grade distribution. Dispatch grades and weights are obtained from the authoritative outgoing lines linked to the invoice; settlement row labels are ignored for classification.

### 5.1. Inputs and price-band classification

For each product `p`, define each outgoing grade line `i` with:

- `q_i`: outgoing net weight;
- `g_i`: authoritative grade/dispatch-line identity;
- `r_i`: confirmed final reference price used for this settlement;
- `I_i`: owner-approved price interval/tolerance for that reference;
- the original provisional invoice price as a separately preserved comparison value.

Define each settlement row `j` with product, confirmed net weight `w_j`, and confirmed unit price `s_j`. Net weight and unit price are required for classification; product is required whenever the invoice has multiple products.

Sort reference bands by ascending confirmed reference price. Equal reference prices should share a price band, not create an artificial boundary. Proposed classification rule: assign row `j` only if `s_j` belongs to exactly one approved interval. If it belongs to none, mark **Unclassified/outside reference**; if it belongs to more than one, mark **Ambiguous**. Do not use text labels, row order, or an arbitrary nearest-price tie-break. Interval endpoints, overlaps, ties, and interval creation policy require owner approval.

### 5.2. Separate total-weight reconciliation

For each product:

- `O_p = Σ q_i` — total outgoing net weight;
- `S_p = Σ w_j` — total confirmed settlement net weight;
- `Δ_p = S_p - O_p`;
- `T_p` — configured allowable weight tolerance, defined before implementation.

`|Δ_p| ≤ T_p` may be displayed as **Within tolerance** only after the tolerance policy is approved. If product identity is missing/contradictory or `|Δ_p| > T_p`, mark reconciliation **Unresolved** and suppress a definitive grade-discrepancy conclusion. The tolerance must be product/weight-policy aware; the owner must choose absolute kg, relative percentage, or an explicitly defined combined rule.

A non-zero but in-tolerance delta is not silently distributed across grades. For the transportation model it must either remain an explicit unmatched/loss residual or be reconciled using an approved, auditable adjustment. It must not be made to disappear by scaling settlement weights. The UI may show raw cumulative comparisons as preliminary, but must not call them a confirmed minimum grade shift while mass is unresolved.

### 5.3. Cumulative boundary analysis

Only compute a definitive result when product identity, price-band classification, and total-weight reconciliation are valid under the approved policy. For each boundary `k` between ascending price bands:

```text
DispatchLowWeight(k)   = sum(q_i for bands at or below k)
SettlementLowWeight(k) = sum(w_j for uniquely classified bands at or below k)
Excess(k)              = max(0, SettlementLowWeight(k) - DispatchLowWeight(k))
MinimumNetShift        = max_k Excess(k)
```

Show each `Excess(k)` at its boundary. **Do not sum excesses across boundaries.** With equal/reconciled total mass and uniquely classified rows, the largest positive cumulative excess is the minimum net weight that must have moved into lower-priced categories in aggregate. It does not prove which physical source grade was used for a particular settlement row. Higher-priced settlement categories are not downward-grade violations.

### 5.4. Multi-to-multi feasible allocation ranges

Aggregate settlement weights by confirmed price band and define `s_j` as the aggregate weight in settlement band `j`. Let `x_ij` be weight from outgoing grade `i` assigned to settlement band `j`:

```text
x_ij >= 0
Σ_j x_ij = q_i                 (plus only explicitly modelled loss/residual)
Σ_i x_ij = s_j                 (plus only explicitly modelled unmatched settlement mass)
```

Use a complete bipartite set of allowed edges unless the owner approves real operational constraints. For each cell, solve two linear programs: minimize and maximize `x_ij` subject to the constraints. With exact equal totals `T` and no additional constraints, the bounds have a closed form:

```text
min(x_ij) = max(0, q_i + s_j - T)
max(x_ij) = min(q_i, s_j)
```

If operational constraints or residual-loss limits are approved, use a deterministic transportation LP and return cell-wise bounds. If the problem is infeasible, show **Unresolved**, not an arbitrary allocation. The UI displays ranges, not one selected matrix as physical fact. Record solver/algorithm version and inputs for the approved snapshot.

### 5.5. Severity-state proposal

The labels are required, but numerical thresholds are not supplied. Proposed guardrails pending approval:

- **Normal:** fully reconciled and classified; no positive cumulative excess.
- **Within tolerance:** total and distribution differences are within owner-approved limits.
- **Warning:** positive excess exists but the mass, price interval, classification, or feasible-range uncertainty prevents a confirmed result.
- **Confirmed discrepancy:** only when product identity and total reconciliation are valid, relevant rows are uniquely classified, and the robust excess exceeds an approved grade-distribution tolerance.
- **Unclassified:** a settlement row has no unique approved price band; preserve it visibly and exclude it from a definitive band claim.

Without an approved distribution threshold and interval policy, the application must not generate the “Confirmed discrepancy” state.

## 6. Visualization proposal

1. **Side-by-side weight distribution:** outgoing grade/reference-band bars next to settlement price-band bars, with an explicit unresolved/unclassified series. Use the same band colors as the grid.
2. **Settlement price categories:** each settlement row displays its unique reference band and price; ambiguous/out-of-interval rows have a distinct neutral pattern and text, not a forced grade color.
3. **Cumulative boundary chart:** two step/line series for `DispatchLowWeight(k)` and `SettlementLowWeight(k)` plus labeled `Excess(k)` at each boundary. The maximum is called out; values are not summed.
4. **Severity panel:** show `Δ_p`, configured total tolerance, `Emax`, configured distribution tolerance, and the resulting status. Intensity is a deterministic scale against approved tolerance/threshold, not decorative color. When no threshold is approved, show numeric results and “Threshold not configured,” never a confirmed color severity.
5. **Feasible allocation matrix:** rows are outgoing grades; columns are settlement price bands; each cell shows `[minimum, maximum] kg`. Use a cell bar/range or numeric endpoints, and avoid presenting a midpoint as an actual allocation.
6. **Drill-down:** clicking any bar, boundary, matrix cell, or status filters to the underlying source dispatch and settlement rows and shows their linked invoice, price reference, confirmation state, and audit trail.

Color order maps consistently to the outgoing price hierarchy in both themes. Color intensity is reserved for discrepancy magnitude/uncertainty and accompanied by a numeric label, icon/pattern, and status text so color is not the sole indicator.

## 7. Accounting and posting map — proposal, not an approved rule

There is no current posting engine or chart of accounts to integrate with. The following is a **logical posting contract** for the future shared accounting engine, not permission to post production transactions:

| Component | Required accounting classification | Control |
|---|---|---|
| Gross sales | Sales revenue, once, using the approved final settlement price. Offset the existing invoice/customer or settlement-clearing balance according to the approved Sales Invoice lifecycle. | If provisional prices were already posted, post an approved delta/reversal-and-replacement; never post full final revenue twice. If not posted, recognize final gross only after settlement approval. |
| Commission | Separate salesman-commission expense and/or commission payable to the salesman. | Use the source settlement and approved calculation base. Commission amount is not also included as a second expense transaction when paid. |
| Freight | Transportation expense, once, with payer, payee, payment state and source reference. | If already paid, payment is not a second expense. If unpaid, the approved account map must retain the payable. It is deducted once from settlement proceeds. |
| Other expenses | Separate operational expense by row/category, with optional payee and supporting document. | Each expense source is posted once; later payment clears payable/cash, not the expense again. |
| Net settlement | `N = GrossSales - Commission - Freight - OtherExpenses`; if `N > 0`, debit/track receivable from salesman; if `N < 0`, credit/track payable to salesman. | Use the approved salesman subledger identity and settlement-clearing process. Payments/subsequent settlement are separate linked transactions. |
| Approval/reversal | One immutable posting source per approved settlement; reverse with a compensating document. | Unique source-document/idempotency key; same database transaction for approval, journal, expense references and audit; full rollback on failure. |

A mathematical skeleton **only when deductions are being netted within this settlement** is:

```text
Dr Commission expense                     Commission
Dr Transportation expense                 Freight
Dr Other operational expense              Other expenses
Dr Receivable from salesman               max(NetSettlement, 0)
    Cr Sales revenue                      GrossSales
    Cr Payable to salesman                max(-NetSettlement, 0)
```

This balances because `Commission + Freight + OtherExpenses + NetSettlement = GrossSales` under the stated sign convention. It is not sufficient by itself when an expense is owed to an external payee and remains unpaid; that scenario needs the approved AP/agent-clearing and payment workflow without duplicating the expense. Before implementation, the owner/accountant must decide whether each deduction is netted, paid by the salesman, paid by the company, or owed to a third party, and approve the chart-of-accounts mapping and treatment of any provisional invoice posting. The current `JournalEntryValidator` can verify balance only; it cannot perform any of these postings.

## 8. Windows 8.1 and offline dependency verification

- **Declared target:** WPF on .NET Framework 4.8, C# 7.3, x64, `System.Data.SQLite.Core 1.0.119.0`.
- **Current evidence:** repository release notes explicitly say the Foundation Alpha has not been installed or run on Windows 8.1. Windows Server 2022 CI evidence is not a Windows 8.1 compatibility result.
- **No current dependency:** no chart, PDF rendering, OCR, or MVVM framework is referenced. No such package should be added before its target framework, native x64 payload, license, offline packaging, and Windows 8.1 support are verified.
- **Attachments:** file picking and byte-preserving storage do not require OCR. WPF can show supported image formats; PDF preview is not currently provided. Opening PDFs in an external registered viewer is a separate policy decision; an in-app PDF renderer must be selected and tested explicitly.
- **OCR:** out of the critical path. If later approved, it must be local/offline, run inside this application workflow, preserve original bytes, expose confidence/source values, and require user review. No cloud service or external AI platform is proposed.
- **Required verification gate:** clean Windows 8.1 Update x64 VM, .NET 4.8 prerequisite installed offline, x64 SQLite native library load, database migration/backup/restore, attachment bundle integrity, Persian RTL/fonts, screen scaling, 60-row grid, charts, image/PDF workflow, 4 GB memory target, and offline run. A Windows 10/11 or Server build alone does not satisfy this gate.

## 9. Acceptance test plan (planned; none run)

| # | Scenario | Expected acceptance result |
|---:|---|---|
| 1 | Four outgoing grades and sixty settlement rows | All 60 rows classify independently by confirmed price; aggregate per band matches expected weights; no row-count assumption. Example exact-mass fixture: dispatch `[10,20,30,40] kg`, settlement `[30,10,30,30] kg` split across 15 rows per band gives `E=[20,10,10] kg`, `Emax=20 kg`; the UI does not sum these to 40 kg. |
| 2 | One outgoing grade split across many settlement rows | Weight and price totals aggregate to the one source band; row splitting alone creates no discrepancy. |
| 3 | Multiple outgoing grades contributing to one price category | The allocation matrix returns feasible min/max ranges; it does not invent a single grade assignment. |
| 4 | Higher-priced sale of lower-grade goods | Rows remain in higher-price categories; no false downward-grade violation is reported solely because the source grade was lower. |
| 5 | Excess settlement weight in lower-price categories | Cumulative excess is computed per boundary; `Emax` is the maximum positive excess, never the sum. |
| 6 | Different outgoing and settlement row counts | Link through the invoice and outgoing-dispatch baseline; do not match rows by count/name. Classify settlement rows by confirmed price, aggregate weights by band, and calculate feasible ranges. |
| 7 | Provisional invoice price changes at settlement | Original provisional value remains unchanged; final value and delta are visible and auditable; final price is used only after confirmation. |
| 8 | Commission percentage-to-amount | `Gross × % / 100` uses `decimal`, the approved gross base, and the approved whole-Rial rounding policy. |
| 9 | Commission amount-to-percentage | Reverse calculation returns `Amount / Gross × 100`; last-edited field is the source; gross zero has an explicit approved behavior and no divide-by-zero. |
| 10 | Zero freight | Defaults to zero; totals and postings remain unchanged; no zero/duplicate freight posting. |
| 11 | Multiple other expenses | Each description/amount/category/payee/supporting file is traceable; total equals the individual rows under approved rounding. |
| 12 | Freight accounting without duplication | Expense posts once. Later payment clears the correct payable/cash balance without posting transportation expense a second time; retries are idempotent. |
| 13 | Missing or ambiguous settlement price | Row remains visibly Unclassified/Ambiguous, is not forced into a grade, and blocks a definitive grade claim if required for reconciliation. |
| 14 | Total-weight discrepancy | Reconciliation shows `O`, `S`, `Δ`, and tolerance separately; beyond tolerance or unresolved product suppresses confirmed grade discrepancy. |
| 15 | Settlement image/PDF preservation | Uploaded bytes and SHA-256 remain unchanged; draft without file saves; final approval without required original is blocked; backup/restore retains and verifies the original. |
| 16 | Historical invoice inspection | Opening the source invoice retrieves settlement, original attachment, imported/corrected/confirmed values, analysis snapshot, approval and posting references. |
| 17 | Accounting approval and reversal | Unauthorized/self-approval is rejected per approved policy; approval posts once atomically; failure rolls back; reversal creates compensating entries and retains history. |
| 18 | Windows 8.1 compatibility | Clean Windows 8.1 Update x64 offline install/run succeeds with required dependencies, 60-row grid/visuals, migration and backup/restore. Capture OS/runtime/SQLite versions and logs. |
| 19 | Offline operation | Invoice, settlement, image/PDF, analysis, approval queue, and storage work without network; no cloud/OCR call or mandatory online license. |

Also cover arithmetic boundaries: zero/negative/very large weights, missing gross/tare, net-vs-gross/tare consistency, unit mismatch, price interval endpoint/overlap, equal references, zero gross-sales, rounding midpoint, duplicate original upload, missing file after restore, and LP infeasibility.

## 10. Decisions still open before operational rollout

1. **Sales Invoice scope:** the current foundation links one approved outbound weigh ticket to one single-product invoice. Confirm whether future multi-outbound/multi-product invoices and direct/indirect outbound flows belong in the operational scope. Do not substitute the generic `SALE` document.
2. **Salesman identity:** select the existing authoritative salesman/account entity and how it relates to the invoice; do not equate it with the logged-in user by default.
3. **Outgoing baseline:** confirm the authoritative outgoing weighbridge/dispatch-line identity, product and grade source, and whether direct/indirect outgoing flows use the same link.
4. **Price policy:** confirm how provisional and final reference prices are supplied, who confirms them, interval/tolerance construction, equal-price grouping, interval endpoints, and overlap handling.
5. **Weight policy:** define per-product absolute/relative tolerance, acceptable loss, how a non-zero in-tolerance difference enters the LP, and the threshold for “Confirmed discrepancy.”
6. **Accounting and payment policy:** approve chart-of-accounts entries, whether provisional invoice posting exists before settlement, payer/payee treatment for commission/freight/other expenses, and when each deduction is netted versus posted as payable/cash.
7. **Attachments/OCR:** the current foundation stores one canonical original as a SQLite BLOB and includes it in the existing database backup. Confirm operational file-size limits, PDF viewing/access/retention. Numeric-only OCR/Import Preview remains an unimplemented requirement and must be added in-workflow with offline/Windows 8.1 verification.
8. **Approval controls:** approve manager/role matrix, separation of duties (including self-approval), draft/review states, correction/reversal policy, and audit retention.
9. **Rounding/precision:** confirm unit-price precision, line-total rounding vs aggregate-only rounding, commission percent range/precision, and zero-gross behavior.

### Recommendation

The original recommendation to hold implementation was written before the source-linked Sales/settlement foundation existed and is superseded for this limited, non-posting scope. Keep unresolved tolerances and accounting/payment rules unset. Before treating the module as operational, close the open decisions above, complete numeric-only OCR/Preview, add integration and migration coverage, and verify Windows 8.1 offline behavior. The current working tree has not passed Build or test gates.
