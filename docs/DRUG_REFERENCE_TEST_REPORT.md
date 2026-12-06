# Governed Drug Reference engineering verification

Verified 24 November 2026 in the permanent E: project workspace. Client 0.7.0, API 0.5.0 and Server Control/installer 0.9.0. Worker remains 0.4.0.

277 automated checks passed: 85 unit, 91 PostgreSQL integration, 21 restored-database, 78 Server Manager and 2 client session-switching checks. TRX files and published-runtime smoke evidence are included under release/Tests.

New coverage includes bounded JSON/CSV/ZIP/XLSX imports; malformed/formula/duplicate rejection; independent content review and Chief approval; publication immutability and rollback history; exact ingredient/product mapping; explicit unknown and stale/conditional coverage; declared severity and original evidence; ingredient duplication and documented allergy; dose unit and IV condition validation; reference-only barcode lookup; concurrent deterministic screening; patient/order/actor/workstation/brand/batch/quantity/content/policy binding; hold/proceed gates; one-use assessment and retry idempotency. Fictional fixtures never seed production data.

Published HTTPS tests passed with a pinned test certificate, anonymous denial, staff authentication, receiving and audit-chain verification. Isolated Server Control tests exercised runtime grants and authenticated encrypted pre-migration backup with a protected recovery-key sidecar. The smoke test selects an available loopback port because Windows reserved the previous fixed test port; the application HTTPS port remains unchanged.

Four new actual WPF component layouts, current role sidebars and audit grids were rendered with synthetic identities and visually reviewed. Published native client sign-in and Server Control preparation-only launch were inspected without staff authentication. All 36 complete-manual pages and 11 reference-guide pages were rendered/reviewed; contents, bookmarks, 20 sidebar sections and 112 glossary terms were checked. Previously reviewed unchanged account, trade, generic and return visual components were compared against the prior release source.

This is engineering verification, not clinical acceptance. No licensed interaction corpus, approved monographs, IV compatibility corpus, real-drug validation evidence or external AI is included. Comprehensive clinical content, pharmacist source validation, four physical hospital workstations, scanners, clean-server installation and hospital/privacy acceptance remain pending. See DRUG_REFERENCE_CAPABILITY_MATRIX.md and DRUG_REFERENCE_CLINICAL_VALIDATION.md. Dispensing with incomplete coverage remains disabled until a Chief Pharmacist explicitly authorizes the documented independent-review policy.


## Topic reference and automatic research verification — 4 December 2026

Client 0.8.0, API 0.6.0 and Server Control/installer 0.10.0 passed 302 checks: 103 unit, 93 PostgreSQL integration, 21 restored-database, 83 Server Manager and 2 client session checks. No extra database migration was needed for this update. New checks verify topic-only presentation, official domain restrictions, attributed citations, rejected invented citations, required complete web-search output, full topic coverage, exact requested identity, source-only request fields, disabled provider storage, concurrent job deduplication and cache reuse. Research is disabled until operator setup; fixture HTTP handlers perform no live provider calls.

Actual WPF component rendering confirmed single-click medicine opening, selection retention across headers and interaction/allergy/renal content separation. Published native client and server preview windows were inspected. All 37 complete-manual pages and 12 reference-guide pages were rendered and reviewed. Existing stock/account/audit behavior and published-runtime HTTPS workflows passed. Research draft isolation leaves the clinical approval and dispensing safeguards intact.

The existing ACI key was not extracted, copied or exposed. Live OpenAI model/web-search operation awaits key entry in the dedicated server's protected Research setup window. Clinical accuracy, hospital deployment acceptance and the approved clinical database remain separate pending activities.


## Research display/citation regression patch — 4 December 2026

A read-only model-access check returned HTTP 200 using the operator's installed encrypted key. One public-generic research request returned HTTP 200; the old parser rejected the otherwise complete 14-topic response because source PDF page fragments did not match exact strings, including references attached to Unknown topics. Replaying that same response through the corrected parser succeeded with 14 topics and 17 source documents, without another paid request. No key values or clinical patient data were printed or transmitted as research input, and no approved clinical content or stock was changed.

New automated regressions cover page-fragment equivalence, preservation of query identity, Unknown-topic source handling, actionable provider failures without secret echo, and displaying available research before a missing hospital-monograph notice. Layout checks use the actual MainWindow with synthetic data; status remains visible and the reference viewport is measured. Clinical acceptance remains pending.

The patch passed 310 distinct automated checks (110 unit, 93 PostgreSQL integration, 21 restored-database, 84 Server Manager and 2 client session checks). The actual MainWindow rendered Interaction, Allergy and Renal topics separately at 1360 by 900 with a 283-pixel reference viewport and a visible research banner. All 37 complete-manual pages and 13 reference-guide pages were rendered and reviewed. Native client 0.8.1 sign-in and preparation-only Server Control 0.10.1 research setup were inspected without staff authentication or security configuration changes.


## Custom medicines and nurse-station verification — 5 December 2026

Client 0.9.0, API 0.7.0 and Server Control/installer 0.11.0 add reference-only checks for 2–30 generic/brand medicines, external identity expansion and unlisted names. New tests cover the dedicated role, broad-role nurse-station cap, forged workstation/forwarded headers, re-registration, contextual input validation, current published rules, combination ingredients, duplicate exposure, private sign-in ownership, audit-body exclusions, attributed pair research and identity/source failures.

Live external identity lookup returned usable identities. One public losartan/ibuprofen combination request returned HTTP 200 and parsed one pair with 18 consulted source documents. This verifies transport/schema/citation behavior, not clinical correctness or complete pair coverage. No real-patient input was used; the public provider response remains only in ignored work storage and is not bundled or approved.

335 checks are required for this release: 128 unit, 98 PostgreSQL integration, 21 restored-database, 86 Server Manager and 2 client session checks. Packaged runtime-role tests also exercise new-role provisioning, restricted access, unlisted checking and changing/restoring workstation policy without DELETE permission. UI review covers nurse-only navigation, external/unlisted inputs, separated AI findings, identity confirmation, updated account editing and existing clinical/role/audit layouts. Physical hospital installation, network/address controls and clinical acceptance remain pending.

## Enhanced AI reference and evidence workflow - 5 December 2026

Client 0.10.0, API 0.8.0 and Server Control 0.12.0 provide concise Concern / Review / Monitor output, with evidence and technical details collapsed. OpenAI reference-only guidance is clearly distinguished from separately checked evidence; incomplete evidence never clears UNKNOWN coverage or dispensing. Tests cover source-body and excerpt failures, redirect restrictions, claim-support rejection, missing-pair enumeration, reference-only separation and owning-sign-in cancellation.

A public-medicine research request and a negative-control support-review request returned HTTP 200 using the operator's existing protected configuration. The live candidate did not pass independent source support and remained explicitly unverified AI reference guidance. The negative control was rejected. These are transport/schema/engineering checks, not a clinical validation or demonstration of comprehensive interaction coverage. No patient data or key values were sent as model input or included in release.

The final enhanced release passed 358 distinct automated checks: 148 unit, 98 PostgreSQL integration, 21 restored-database checks, 89 server/client component checks and 2 client-session checks. Source-support transport and negative-control validation are recorded separately from clinical acceptance.

## Staff role upgrade repair - 6 December 2026

Client 0.10.1, API 0.8.1 and Server Control/installer 0.12.1 add startup role reconciliation and Accounts > Repair staff roles. Isolated PostgreSQL checks remove the Clinical Interaction User definition, exercise both restart and explicit repair, and compare account/security-stamp, existing role ID, membership and protected-credential snapshots. Runtime writes to role definitions are denied. API create/edit regression checks verify that missing roles reject changes without altering the account, and that retry succeeds after the definition is restored. Role catalog alignment has an independent unit check. Release packaging requires all 360 checks and current binary-bound RoleUpgradeRuntime/RoleUpgradeRelease evidence to pass. Dedicated-server installation and hospital acceptance remain pending.
