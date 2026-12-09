> Current evaluation build: client 0.12.0, API 0.10.0, Server Control 0.14.0. [Automatic complete reports](docs/AUTOMATIC_INTERACTION_GUIDE.md) return directly inside DDHI. [ChatGPT website](docs/CHATGPT_CHECKER_GUIDE.md) remains optional; the [restricted plugin setup](docs/CHATGPT_PLUGIN_SETUP.md) is prepared pending an approved gateway/tunnel. Apply matching server updates before updating clients. See [release status](docs/RELEASE_STATUS.md).

# DDHI Smart Pharmacy Barcode Manager

Digos Doctors Hospital, Inc. | Developer: Vicente C. Cavalida Jr. MD

Server Control 0.13.1, client 0.11.1, worker 0.4.0 and API 0.9.1 form a hospital evaluation build. Source, tests, deployment scripts and verified release artifacts live permanently in this E: project. See docs/MASTER_SPECIFICATION.md for the requested target and release/Documentation/RELEASE_STATUS.md for implemented, tested, pending and blocked items. This release must not be represented as hospital-accepted or production-ready.

## Build

Use PowerShell from this project directory. Run scripts/Environment.ps1 to select the local .NET 10 SDK. scripts/Build.ps1 restores, builds, tests, publishes and packages. Set DDHI_TEST_CONNECTION to an isolated PostgreSQL database named ddhi_test* and keep that server alive during testing. Test credentials and production secrets must never be committed.

## Run and deploy

Install the central server on the dedicated computer, enable LAN, and install the updated client on each workstation. The client finds the server automatically; compare its connection code with Server Control once, then sign in. Read release/Documentation/DDHI-Server-and-Client-Connection-Guide.pdf and SERVER_DESKTOP_SETUP.md. The client has no local inventory database and cannot dispense offline. No default production account or password is shipped. Create the first administrator in desktop Server Control only when no application users exist, then create clinical roles separately.

Cerebro live posting is disabled. Vendor-approved adapters require an actual interface contract and written authorization. Scanner keystrokes and images remain unverified; physical-device attestation has not been implemented. Manual dispensing is blocked until a Chief Pharmacist records hospital policy approval.

Installer /EXTRACTONLY=1 is for package payload smoke tests only: it suppresses uninstaller registration and shortcuts. It is not an installation acceptance test. Normal installation supports Start Menu shortcuts, optional desktop shortcut and uninstall. Run Server Control as Administrator to provision PostgreSQL and configure Windows services on the destination server.

Keep the original hospital logo unchanged in assets/branding/DIDH LOGO.jpg.

Install the server update over the existing installation using the same Windows setup account and open the original prepared instance. Enable LAN uses an app-managed HTTPS identity and scoped firewall rules. Connection settings are backed up; failed activation attempts rollback. Database, existing administrator, stock and protected credentials are retained. IT-managed DNS and trusted PFX remain available under Advanced TLS. See docs/SERVER_CLIENT_CONNECTION_GUIDE.md and docs/SERVER_DESKTOP_SETUP.md. PostgreSQL 17.12 is bundled. Elevated service upgrade/reboot behavior and physical client acceptance remain pending on the destination server.

The server's Connection guide tab provides separate server/client steps and opens the bundled PDF. Client installer 0.2.0 adds the same offline PDF, a guide button on the sign-in screen and a Connection guide Start Menu shortcut. Install this client update on every workstation to use app-managed pairing.

For a fresh source checkout, run scripts/Bootstrap-Tools.ps1. Stage-PostgreSQL.ps1 stages the pinned server PostgreSQL distribution. The test helpers require their separate development PostgreSQL fixture. The packaging gate also requires current published-server and manual desktop-launch evidence. Test-Local.ps1 and Test-PublishedServer.ps1 are helpers for this project-local development fixture; destination-server installation uses the desktop setup guide.


## Simple automatic connection update

Server Control 0.4.0 and client 0.2.0 add local-network discovery and one-time code-confirmed pairing. On the server click Enable LAN; clients find it automatically, confirm the matching code once and then sign in. Future launches remember the public key and can rediscover the same identity at a new IP. A small connection file is the fallback. HTTPS remains encrypted; no staff password, database password or private key is shared in that file. Simple mode needs no DNS name, manual PFX import or approval-ticket field. Existing accounts, stock and database credentials are retained. Install the new client on every workstation. See the four-page Connection guide. Same-network connectivity and first-time identity confirmation are still required; physical firewall/service/reboot and hospital acceptance remain pending.

Client 0.2.1 fixes sidebar readability. Normal menu labels use light text; hovered, selected and keyboard-focused items use dark text on pale green. Close the client and install the updated client installer on each workstation. The existing server 0.4.0 and paired connection remain compatible.

## Server Control 0.5.0 and client 0.3.0

Database Access follows Activity in Server Control: connection/health details, role-authorized read-only record viewing and CSV/JSON snapshot export, plus optional IT SQL Shell/pgAdmin launch with a separate database login. Client 0.3.0 shows the signed-in role and email below the hospital name and filters both navigation modules and action buttons using the existing API role policies. Sign-out/account changes clear role menus and record caches. See docs/DATABASE_ACCESS.md and docs/CLIENT_ROLE_NAVIGATION.md. Existing pairing and database records are retained; API/worker versions are unchanged.

## Server Control 0.7.0: separate IT database login

Database Access now lets the original Windows setup administrator create a separate ddhi_it_ PostgreSQL login with an operator-chosen password. Read-only inventory views are the default; explicit database maintenance access is optional. Existing application credentials and database networking are retained. Passwords are converted to salted SCRAM verifiers before SQL execution and are not retained by Server Control. See docs/IT_DATABASE_LOGIN.md. Client 0.3.0 is unchanged.

## Readable scans and account editing

See [Scan and Account Guide](docs/SCAN_AND_ACCOUNT_GUIDE.md) for named scan results, catalog/package matching and System Administrator profile/role editing and deletion. Update both the server and client; start through the updated Server Control to apply the account-management permissions.

Medicine Master includes optional Imported by / Distributed by fields, an editor for existing medicines, scan display and extended CSV import. Back up and use Server status > Apply database updates after installing the server update. See docs/MEDICINE_IMPORTER_DISTRIBUTOR.md.

Generic groups now browse several separate brand products, with explicit documented pharmacist brand substitution. Patient discharge returns distinguish verified hospital issue (original line to quarantine) from outside/uncertain custody intake (no hospital stock or billing credit). Back up and apply server database updates before using matching clients. Read docs/COMPLETE_USER_MANUAL.md or the bookmarked complete PDF in client Documentation.


Audit/timed-session update (19 November 2026): client 0.7.0 and API 0.4.0 add Audit Trail activities, staff/role/computer snapshots, date/time to seconds, safe before/after fields, app file events, timed sessions and daily observed totals in hours/minutes. Server Control remains 0.9.0. Back up the server, install this matching server package, use Server status > Apply database updates as Administrator with the original Windows setup account, then update clients. Existing audit hashes and clinical data are preserved. Session duration is observed connection time, not attendance or active work. Real hospital acceptance remains pending. See COMPLETE_USER_MANUAL.md chapter 21 and AUDIT_TRAIL.md.


## Governed Drug Reference foundation - 24 November 2026

Client 0.7.0 and API 0.5.0 add the central Drug Reference module, 18 inner sections, versioned source/product/ingredient/monograph/rule data, verified inventory mappings, deterministic screening, structured allergy context, pharmacist interventions and exact dispensing-assessment binding. Server Control/installer 0.9.0 adds encrypted pre-schema backup and new least-privilege grants. No real clinical dataset is bundled. Incomplete coverage remains UNKNOWN and its independent-review policy starts disabled. Source licenses, pharmacist clinical validation and hospital acceptance are pending. Advanced calculators, comprehensive licensed interactions/IV data, structured P&T/antibiogram processing and external AI are not enabled. Read DRUG_REFERENCE_GUIDE.md, DRUG_REFERENCE_CAPABILITY_MATRIX.md and DRUG_REFERENCE_CLINICAL_VALIDATION.md.


## Topic-specific reference and automatic research — 4 December 2026

Client 0.9.0 single-clicks a generic/brand to open the current topic and retains that medicine across headers. Interaction, allergy, drug-disease, dosage/renal/hepatic and other pages filter their own content; the full pharmacist decision still retains all safety alerts. Generic/brand directories include existing catalog medicines even without a published clinical package.

API 0.7.0 and Server Control/installer 0.11.0 add optional source-linked OpenAI research with a protected existing API key configured on the dedicated server's Research setup tab. One request gathers 14 public reference topics; shared drafts are cached for seven days with a 20-new-job/hour limit. Official HTTPS citations, date/model, unknowns and failures stay visible. Research sends only generic identity/topics, never patient history, accounts or stock quantities. AI drafts cannot publish clinical records, alter hospital formulary decisions, establish patient allergies or clear dispensing. No key was extracted from AI Clinical Intelligence or packaged. Live API operation awaits operator key entry, model/quota/network access and hospital acceptance. See the updated reference guide.


## Custom interaction checker and nurse-station access

Client 0.9.0 / API 0.7.0 / Server Control 0.11.0 adds Drug Reference > Drug Interaction Checker > Custom Medicine Check. Enter 2–30 generic/brand medicines, including external NLM identities or unlisted names absent from hospital inventory. Reviewed rules and source-linked AI combination drafts stay separate; unresolved identities and missing coverage are never safety clearance.

Clinical Interaction User accounts are checker-only. Administrator-approved, reserved private IPv4 nurse-station connections cap broader roles too. Direct API enforcement ignores client-reported computer identity for the cap. IT must maintain the reserved direct LAN address; shared/NAT addresses and physical-device attestation are outside this address-based policy. Optional printing is controlled separately. Existing database/accounts/key configuration are retained; Apply database updates seeds the new role on upgrade. See chapter 24 of the complete user manual and the Drug Reference guide.

## Evidence-checked AI interaction research

Client 0.10.0 / API 0.8.0 / Server Control 0.12.0 extends Custom Medicine Check with a simple Concern / Review / Monitor report. Evidence and sources is collapsed by default. Source-body excerpts and an additional grounded AI support review are required for source-checked findings. OpenAI reference-only guidance remains available with an explicit unverified label when evidence is incomplete; checked coverage remains UNKNOWN. Coverage identifies every missing ingredient/name pair, and owner-bound cancellation stops queued/running work within a five-minute overall deadline. At most 12 source bodies and 40 concerns are reviewed per job. HTML/XML/plain-text retrieval is supported; PDF-only evidence remains unverified. This is not a validated clinical interaction dataset. Custom research can consume two provider requests under the shared 20/hour quota; only public medicine/finding/evidence content is sent. Existing key, database, role caps and dispensing boundaries remain in place. Update server and clients together; older unchecked research is withheld by the new client.

OpenAI is the AI reference assistant. Concise reference-only guidance remains available when independent source support is incomplete, with an explicit unverified label and AI-rated severity. It is separate from source-checked findings, UNKNOWN coverage flags and approved hospital rules. Source excerpts and technical detail stay collapsed by default.


## Seven-section clinical reports — 8 December 2026

Client 0.11.0 / API 0.9.0 / Server Control and server installer 0.13.0 add structured interaction reports, all ingredient-pair accounting, supported cumulative rules, evidence-linked quantitative charts, general dose guidance, conditional whole-list alternative reassessment, narrow inventory snapshots, medicine-only CSV/barcode inputs and policy-controlled copy/print/PDF. See [the report guide](docs/INTERACTION_CLINICAL_REPORT_GUIDE.md). Update the separate server first and the clients next. Existing protected API configuration, database, pairing, roles and dispensing safeguards remain in place.

The official-label package in database/clinical-evidence is unapproved independent-review material and is never auto-published. Ten pair scenarios and five multidrug patterns are covered in that limited review material; this is not comprehensive clinical coverage or hospital clinical acceptance. Source/document regression tests do not establish real-patient safety. The new clinical-report-v3 provider contract is fixture-tested; live-v3 acceptance remains pending because this development computer has no installed server research key. Prior v2 live verification is historical. No new paid service is introduced; existing AI/web-search costs apply.


## Seven-section interaction reports (8 December 2026)

Client 0.11.0 / API 0.9.0 / Server Control and server installer 0.13.0 add seven-section reports, all ingredient-pair accounting, supported cumulative rules, source-linked charts, general dose guidance, conditional full-list alternatives, narrow stock snapshots, CSV/barcode input and policy-controlled copy/print/PDF. See [the report guide](docs/INTERACTION_CLINICAL_REPORT_GUIDE.md). Update the separate server first, then clients. Existing protected settings, pairing and dispensing safeguards remain.

The database/clinical-evidence package is UNAPPROVED review material, never auto-published. Its ten pair scenarios and five multidrug patterns provide limited coverage, not hospital clinical acceptance. The new clinical-report-v3 provider contract is fixture-tested; live-v3 acceptance is pending. Prior v2 live verification is historical. No new paid service; existing AI/web-search charges apply.


Checker usability and workstation session patch (8 December 2026): name suggestions keep typing enabled, stale lookups are cancelled, and one Check interactions click runs the local/AI report pipeline with progress. OpenAI research can use professional references and peer-reviewed medical sources beyond government sites. Study metadata stays collapsed. Automatic token renewal prevents the old 20-minute sign-out; new workstation sessions have a fixed eight-hour maximum. Update both server and clients, then sign in again. See [the patch guide](docs/CHECKER_USABILITY_AND_SESSION_UPDATE.md). Existing database, protected key configuration, clinical review and access controls remain in place.
