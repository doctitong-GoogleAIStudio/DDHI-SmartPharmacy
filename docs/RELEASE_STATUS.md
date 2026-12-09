# Current evaluation update: complete reports and optional ChatGPT plugin

Client 0.12.0 / API 0.10.0 / Server Control and installer 0.14.0. Default automatic in-app checking uses the existing protected OpenAI API configuration and a complete narrative instead of the old fragment filter. The ChatGPT website remains a second choice. A restricted optional MCP plugin bridge is implemented and disabled by default; the prepared skill package has no unverified endpoint. IT-approved gateway/tunnel and actual ChatGPT connection acceptance remain pending, per the user's instruction to prepare setup first.

The additive BrowserAssistedChatGptHistory migration supports private encrypted opt-in append-only analyses and policies. Existing accounts, stock and catalog are retained. See AUTOMATIC_INTERACTION_GUIDE.md, CHATGPT_CHECKER_GUIDE.md and CHATGPT_PLUGIN_SETUP.md. Current evidence: release/Tests/AutomaticInteractionRelease.json. No real hospital API key was installed, exposed or changed; local transport fixtures are not live-provider or clinical acceptance. Separate-server installation and actual PDF/printer acceptance remain pending.

## Historical release records (not current workflow instructions)

# Current update: interaction checker and session renewal (8 December 2026)

Client 0.11.1 / API 0.9.1 / Server Control and server installer 0.13.1. Background suggestions no longer disable the name editor or block Check interactions. One click starts checking and optional AI research with progress; stale suggestions are cancelled. Reports keep source and study metadata collapsed. OpenAI synthesis includes professional references, specialist interaction resources and peer-reviewed sources beyond government sites.

New sign-ins have a fixed eight-hour workstation session with automatic renewal of the short-lived access token. The original sign-in identity and deadline survive renewal. Account revocation and changed roles still require reauthentication; temporary connection failure alone does not clear the identity. Update both server and clients, then sign in again. No database schema migration or new API-key setup is introduced. See CHECKER_USABILITY_AND_SESSION_UPDATE.md and the actual release/Tests receipts. Current provider protocol is clinical-report-v4; live hospital-provider verification and clean separate-server acceptance remain pending. Evaluation build; no clinical publication or hospital data changed by development checks.

## Previous clinical-report release

# Current update: clinical reports (8 December 2026)

Client 0.11.0 / API 0.9.0 / Server Control and server installer 0.13.0. Hospital evaluation. See INTERACTION_CLINICAL_REPORT_GUIDE.md and release/Tests/InteractionReportRelease.json for actual verification. Current release gates rerun all automated suites, published HTTPS/runtime checks, restored backup, new WPF reports and installer comparisons. Historical provider evidence keeps its original scope and hashes; live provider v3, clinical acceptance and clean dedicated-server acceptance remain pending. No automatic clinical publication or relational migration. Before binary downgrade, republish a compatible prior clinical package or use approved recovery: old binaries reject new JSON fields.

## Previous release record

# Release status - Server/installer 0.12.1 / client 0.10.1 / API 0.8.1

Build date: 6 December 2026 (Asia/Manila).
Hospital: Digos Doctors Hospital, Inc.
Developer: Vicente C. Cavalida Jr. MD.
Permanent workspace: E:\ChatGPT Codex\DDHI-SmartPharmacy.

## Implemented

- Self-contained Windows x64 WPF client, ASP.NET Core central API, EF Core/PostgreSQL migrations, maintenance worker and encrypted backup utility.
- Official original logo retained unchanged; padded PNG/ICO, branded splash, login, dashboard, About screen, installers, manuals and printed reports.
- Individual Identity accounts, strong password rules, lockout, 20-minute bearer sessions, role policies, account locking, rate limits and HTTPS enforcement in Production. Technical administrators do not inherit dispensing privileges.
- Medicine catalog, active status, approved multiple barcode mappings, packaging conversion, receiving by supplier/delivery line, batch, expiry, locations, current balances and FEFO lookup.
- GS1 AI 01/10/17/21, GTIN check digits, AIM/FNC1/group separators, EAN/UPC, explicit Code 128, DataMatrix image decoding and DDHI internal codes. Barcode input never completes a transaction.
- Optional zero-to-many workstation scanner profiles, profile editing, HID/manual input, serial-port capture and diagnostics. HID and image input stay unverified; device presence is never inferred from a configured profile.
- Authorized order-reference recording, pharmacist dispensing confirmation, patient-verification confirmation, exact-medicine matching, expired/recall/quarantine/insufficient-stock blocks, reservations and network-failure handling.
- Approved manual dispensing policy disabled by default; Chief Pharmacist written approval required to enable it. Physical-device attestation is blocked in this build.
- Atomic receiving, transfers, counts, quarantined returns, stock status transitions, approved disposition, recall registration and zero-stock recall closure. Chief Pharmacist approval required for releasing held stock.
- Linked, single-use receiving/count/paired-transfer reversals; dispensing corrections use returns. Immutable movement ledger, nonnegative database constraints, serialized writes, request fingerprints, idempotency and chained audit with database mutation guards.
- Mock Cerebro adapter, fail-closed vendor REST/read-only adapter boundaries, approved catalog CSV import, stock-snapshot comparison API, outbox/manual acknowledgment and reconciliation. No live vendor posting or billing.
- Operational reports, CSV/Excel-compatible export, branded Windows printing/PDF printer support and internal stock-label printing.
- Chunked authenticated encrypted PostgreSQL backup, integrity verification, isolated restore tooling, Windows deployment/service/backup scripts, Linux systemd templates, installers, seven PDF manuals, source archive and release checksums.

## Verified in this development environment

- Latest solution build: zero warnings and zero errors.
- Release gate: all 360 checks must pass (149 unit, 99 real PostgreSQL integration, 21 restored-database, 89 Server Manager and 2 client session checks). Final results are recorded in Checksums/ReleaseVerification.json.
- Tested concurrent final-unit dispensing, negative-stock constraints, role restrictions, wrong medicine, expired/recalled stock, manual-policy blocks, quarantine/returns, transfers, reversal uniqueness, scanner-profile disable, report queries, audit chain and ledger immutability.
- Published self-contained server tested over HTTPS in Production environment using a pinned, temporary test certificate: migration, bootstrap, staff authentication, catalog, receiving, inventory, audit verification and worker startup succeeded.
- Encrypted backup authenticated and restored into an isolated database; medicine, ledger and audit counts plus total stock matched before additional restored-database checks.
- Native Windows client launch and visible hospital branding/login reviewed. No real staff authentication was automated through the desktop UI.
- Installer compilation and extraction-only payload verification are recorded separately in Tests/InstallerPayloadSmoke.json. Extraction testing does not establish full installation acceptance.
- Dependency advisory scan completed against NuGet metadata at build time; see Tests/DependencyAudit.json. This is not an independent security or clinical certification.

## Pending, unverified or blocked

- Hospital IT and pharmacy leadership production acceptance is mandatory. This release is not declared production-ready or clinically validated.
- Four actual hospital workstations, real scanner devices, thermal printers, service recovery, clean Windows Server installation, upgrade/uninstall and off-server disaster-recovery drills require on-site acceptance. Automated concurrent HTTP tests are not physical multi-workstation tests.
- Live Cerebro REST/read-only contracts, credentials, vendor authorization and ownership/reconciliation agreements have not been provided. Those adapters intentionally fail closed. No Cerebro production database or billing record was accessed or modified.
- No hardware-attested physical-scan verification or vendor SDK adapter is supplied. HID/manual/image/serial test input cannot bypass the approved manual verification policy.
- Hospital network approval, off-server secret storage and backup scheduling remain IT responsibilities. The installer includes PostgreSQL 17.12 and desktop Server Control; the confirmed wizard creates the database, separate protected credentials and services on the destination server. Simple LAN creates its own encrypted server identity and scoped firewall rules, with explicit first-time client code confirmation. Hospital DNS and a trusted PFX are needed only for optional Advanced TLS. Actual elevated rule/service behavior still requires destination-server acceptance.
- Code signing certificate was not provided; executables and installers are unsigned.
- Month-only GS1 expiry is rejected pending an approved pharmacy policy. Advanced repackaging/shelf-label layouts and full purchase-order fulfillment need approved hospital specifications; current stock labels preserve source balance/lot traceability.
- Inventory costing uses the batch unit cost captured at initial receiving; cost revaluation and differing purchase-cost policy are not implemented. Financial acceptance must review valuation before relying on accounting reports.
- Linux service templates are supplied for future deployment; no Ubuntu target was selected or Linux runtime acceptance performed. The packaged server target is Windows x64.
- Retention, capacity, accessibility, penetration testing, secure-update signing and a complete hospital privacy/compliance assessment remain acceptance activities.

## Evidence and entry point

Start with Installation Guide.pdf and Administrator Guide.pdf. The release has no default production password or patient data. Test databases, private keys, caches and development backups are excluded from the release ZIP.

Checksums/ReleaseVerification.json records final artifacts and test results. Checksums/SHA256SUMS.txt covers the release contents; the ZIP has a separate .sha256 sidecar.


## Desktop server update

Server Control opens as a desktop window on the dedicated server. Initial setup defaults to Windows services and automatic LAN setup. For an existing prepared instance, use Connect computers > Enable LAN. MSI is preparation/preview only; installation is for a different server. Service secrets are machine-protected with restricted ACLs. The updated client confirms the server's public-key identity once without changing Windows certificate trust. See SERVER_DESKTOP_SETUP.md.

## Existing-instance LAN conversion in 0.3.0

The LAN connection page converts an existing prepared localhost/LAN instance using a valid trusted matching PFX and approved hostname. It verifies local DNS mappings, preserves users, stock and database credentials, saves protected connection snapshots, starts the new endpoint with the selected certificate, and attempts rollback on failed health checks. Manual restoration handles persisted interrupted changes. A custom-profile picker opens existing data without initialization. Existing application users disable first-administrator creation. The installer now validates service ownership and waits for stop completion during maintenance. Automated evidence is recorded in ServerManagerTests.trx and LanUpgradeSmoke.json; elevated service lifecycle and physical hospital-client acceptance remain pending. Tests use an isolated CA and socket route without altering Windows trust or hospital DNS; QA-only initdb skips durability syncing, which is not a production setting.


## Simple automatic connection in 0.4.0

The new default workflow is Enable LAN on the server, then automatic discovery and one-time code confirmation on each updated client. A public .ddhiconnect file is the fallback. Server/client HTTPS is authenticated by the paired public key rather than requiring a hospital CA in simple mode. Keys are generated/protected on the server; client trust metadata is DPAPI-protected per Windows user. DNS, manual PFX import and an approval-reference field are not required for this mode. Discovery never sends staff credentials or silently establishes a new trust identity. Existing accounts and inventory are retained, and repeated enablement retains the server key. A different key and invalid certificate dates are rejected. The worker serves local-subnet UDP discovery metadata only. Default ports are TCP 8443 and UDP 8444; owned firewall rules are scoped to the selected adapter, local subnet and API/worker programs. Advanced TLS remains optional.

All 37 Server Manager tests passed. SimpleConnectionSmoke.json and ServerManagerTests.trx record isolated discovery, pinned HTTPS, key rejection, login, data/credential preservation and restart checks. Windows trust stores are not changed. Actual elevated firewall/service/reboot behavior and physical workstation connectivity still need destination-server acceptance; automated loopback tests do not prove those. Live Cerebro remains disabled.

## Database Access and client role navigation â€” 16 November 2026

Server Control 0.5.0 adds Database Access after Activity, with redacted connection details, health checks, application-authenticated read-only records, CSV/JSON snapshots and explicit IT tool launch. Client 0.3.0 displays the signed-in email/role and filters modules/actions using existing API permissions. A 59-test Server Manager suite passed, including new session, role-menu/action, export, real HTTPS login and permission-denial checks. Role sidebars were rendered using actual client XAML and policy data; no real staff authentication was automated. External SQL Shell/pgAdmin operation, destination-server maintenance and physical client acceptance remain pending. API/worker/database schema are unchanged.

## Separate IT PostgreSQL login â€” Server Control 0.7.0

Database Access includes an elevated, original-setup-account wizard for a new ddhi_it_ login with an operator-chosen password and explicit access level. Read-only inventory views are default; pharmacy schema-owner maintenance requires acknowledgement and explicit role selection in SQL. No superuser is granted. Existing users are refused rather than reset. Provisioning is transactional, validates managed namespaces and effective PUBLIC permissions, uses a salted SCRAM verifier instead of cleartext password SQL, and preserves application credentials, stock and ledger data. All 76 Server Manager tests passed, including real PostgreSQL authentication, wrong-password denial, view access, forbidden writes/credential reads, maintenance scoping, duplicate protection, rollback, namespace collision and unsafe PUBLIC-grant rejection. No actual hospital-server IT login was provisioned by these tests. Client 0.3.0 is unchanged; destination-server installation/tool acceptance remains pending. See IT_DATABASE_LOGIN.md.

## Readable scans and staff editing — 0.7.0

Scan results display named catalog, package and stock fields with explicit missing encoded data. Exact approved mappings, equivalent zero-padded GTIN aliases, distinct packaging indicators and ambiguous mapping denial share one resolver with dispensing. Image decoding preserves GS1 symbology metadata. User Administration supports editable email/name/phone/multiple roles, clearing optional information, and confirmed account deletion with history retained. Live security-stamp validation revokes changed accounts; stale writes, self-role changes and loss of the last active administrator are rejected. Startup applies DELETE only to five Identity account tables, never stock/audit tables. See SCAN_AND_ACCOUNT_GUIDE.md. Isolated tests and synthetic WPF previews are release evidence; physical scanner/workstation and destination-server upgrade acceptance remain pending.

## Medicine importer and distributor — 0.7.1

Optional medicine-level company fields persist in PostgreSQL, appear in the client catalog/export/scan results, and can be added or corrected through catalog-authorized forms. Legacy ten-column and extended twelve-column approved CSV imports are supported. The migration adds empty-default columns while preserving existing catalog and stock. Server status now offers Apply database updates for the selected prepared instance, with a backup/maintenance confirmation and controlled restart. See MEDICINE_IMPORTER_DISTRIBUTOR.md; separate-server service upgrade and physical scanner acceptance remain pending.

## Generic brands, authorized substitution, mixed-source returns and complete manual - 0.9.0

Generic browsing groups existing product definitions without merging IDs/stock. Catalog staff can add a brand under a selected definition. Brand names now appear in inventory/order selectors and stock reports. Explicit pharmacist substitution requires matching recorded generic/strength/form/route/base unit, verification, approval reference and reason; it retains original and actual product/brand identities and existing stock safeguards. Hospital patient returns require source evidence and an original dispensing line, enforce cumulative limits and quarantine the actual dispensed brand. Outside/uncertain items have append-only custody intake with no inventory/outbox credit. Migrations add recording fields/table with defaults for older rows; older returns are not retrospectively asserted as source-verified. Health reports pending schema updates. The complete bookmarked PDF covers all 20 sidebars, server operation, mixed-source examples and 112 glossary terms. Hospital clinical/physical handling, billing, destination-service lifecycle and clean-machine acceptance remain pending; live Cerebro remains disabled.


Audit/timed-session update (19 November 2026): client 0.7.0 and API 0.4.0 add Audit Trail activities, staff/role/computer snapshots, date/time to seconds, safe before/after fields, app file events, timed sessions and daily observed totals in hours/minutes. Server Control remains 0.9.0. Back up the server, install the matching server package, use Server status > Apply database updates as Administrator with the original Windows setup account, then update clients. Existing audit hashes and clinical data are preserved. Session duration is observed connection time, not attendance or active work. Real hospital acceptance remains pending. See COMPLETE_USER_MANUAL.md chapter 21 and AUDIT_TRAIL.md.


## Governed Drug Reference foundation - 24 November 2026

Client 0.7.0 and API 0.5.0 add the central Drug Reference module, 18 inner sections, versioned source/product/ingredient/monograph/rule data, verified inventory mappings, deterministic screening, structured allergy context, pharmacist interventions and exact dispensing-assessment binding. Server Control/installer 0.9.0 adds encrypted pre-schema backup and new least-privilege grants. No real clinical dataset is bundled. Incomplete coverage remains UNKNOWN and its independent-review policy starts disabled. Source licenses, pharmacist clinical validation and hospital acceptance are pending. Advanced calculators, comprehensive licensed interactions/IV data, structured P&T/antibiogram processing and external AI are not enabled. Read DRUG_REFERENCE_GUIDE.md, DRUG_REFERENCE_CAPABILITY_MATRIX.md and DRUG_REFERENCE_CLINICAL_VALIDATION.md.


## Topic-specific reference and automatic research — 5 December 2026

Client 0.9.0 single-clicks a generic/brand to open the current topic and retains that medicine across headers. Interaction, allergy, drug-disease, dosage/renal/hepatic and other pages filter their own content; the full pharmacist decision still retains all safety alerts. Generic/brand directories include existing catalog medicines even without a published clinical package.

API 0.7.0 and Server Control/installer 0.11.0 add optional source-linked OpenAI research with a protected existing API key configured on the dedicated server's Research setup tab. One request gathers 14 public reference topics; shared drafts are cached for seven days with a 20-new-job/hour limit. Official HTTPS citations, date/model, unknowns and failures stay visible. Research sends only generic identity/topics, never patient history, accounts or stock quantities. AI drafts cannot publish clinical records, alter hospital formulary decisions, establish patient allergies or clear dispensing. No key was extracted from AI Clinical Intelligence or packaged. Live API operation awaits operator key entry, model/quota/network access and hospital acceptance. See the updated reference guide.


## Custom Medicine Check release

The checker accepts hospital reference, external NLM RxNorm and explicitly unlisted medicine identities. Combination products expand established ingredients, duplicate exposure is flagged, all input changes invalidate results, and the chosen combination can be researched through the existing protected server API key. Provider response validation, official citations, limited-coverage warnings and clinical-publication/dispensing isolation remain enforced. User-owned checks expire after 30 minutes; medication-list bodies are excluded from audit/idempotency history.

Clinical Interaction User and reserved IPv4 nurse-station restrictions are enforced on direct API requests, not only navigation. Registry updates use existing SystemSettings INSERT/UPDATE grants and do not require DELETE or new database tables. A separate administration computer must configure restrictions. Reserved direct LAN addressing and hospital network controls remain deployment prerequisites; this is not hardware attestation.

A public external identity lookup and one public-medicine combination request succeeded using the existing operator-installed key. The request parsed to attributed, unreviewed findings. This is integration verification, not clinical accuracy or hospital acceptance. No patient identifiers/context/doses were sent, and no live inventory or clinical publication was changed.

## Evidence-checked interaction assistant - 5 December 2026

Client 0.10.0, API 0.8.0 and Server Control/installer 0.12.0 add short Concern / Review / Monitor results with optional collapsed evidence. Cited source bodies are retrieved within bounds and matched to short excerpts; a separate AI support audit checks all finding assertions. Unsupported, inaccessible, PDF-only or budget-limited evidence remains UNKNOWN. Explicit missing-pair coverage and owner-bound cancellation are included. No approved dataset, clinical validation, treatment authorization or live Cerebro capability is added. Existing encrypted API configuration and database/accounts are retained. The two-stage combination workflow can use two charged requests, under the shared 20/hour provider limit; local dose/context stays excluded. Physical hospital and clinical acceptance remain pending.

OpenAI is the AI reference assistant. Concise reference-only guidance remains available when independent source support is incomplete, with an explicit unverified label and AI-rated severity. It is separate from source-checked findings, UNKNOWN coverage flags and approved hospital rules. Source excerpts and technical detail stay collapsed by default.

## Missing staff role repair - 6 December 2026

Server Control reconciles missing role definitions during normal startup and through Accounts > Repair staff roles, using the existing protected migration credential. Existing role IDs, assignments, accounts and credentials are retained. API create/edit checks required role availability before changing an account and gives server-side repair instructions. Runtime access to role definitions is read-only. Install the server update on the actual server, open as Administrator under the original setup account and repair; then retry the workstation account change. Apply database updates remains an alternative. Do not initialize another database or recreate the first administrator.
