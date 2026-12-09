# DDHI Drug Reference & Interaction Checker

Client 0.12.0 / API 0.10.0 / Server Control and server installer 0.14.0. Foundation evaluation edition, 9 December 2026.

## What this release provides

The new Drug Reference sidebar is part of SmartPharmacy, using its hospital logo, accounts, role permissions, central server, inventory IDs, barcode resolver, HTTPS connection and audit trail. All workstations use the same published local content. Internet access is not needed for routine searches/screens; the hospital server must be available. Historical dispensing is never automatically treated as the current medication list.

The user selected a governed workflow without a licensed clinical dataset. No approved real-drug interaction rules, copied commercial monographs or IV compatibility tables are shipped. Optional source-linked AI research drafts are separate from published clinical data. The supplied source registry is informational metadata, not clinical knowledge. Unknown coverage stays UNKNOWN. The application is not equivalent in coverage to a licensed comprehensive reference.

## Install and migrate

1. Retain a verified independent encrypted database/configuration backup and the original server setup Windows account. Close pharmacy clients for the maintenance window.
2. Install the matching server package over the existing installation. Do not initialize a new instance over existing data.
3. Open Server Control as Administrator under the original setup account and choose Server status > Apply database updates. This now stops the owned server, creates an authenticated encrypted local pre-schema backup under its protected migration-backups folder, applies additive migrations and restarts. A backup failure stops the migration.
4. Update all clients to 0.12.0. Older clients cannot silently bypass the new dispensing review gate.
5. Check health, existing accounts/catalog/stock and Audit Trail. Existing clinical/stock/audit history is retained. The idempotency-result field is widened to text without rewriting results.
6. Initially clinical coverage is empty and manual handling of incomplete coverage is disabled. A Chief Pharmacist may enable Drug Reference > Database Administration > Hospital safety policy ONLY after obtaining the hospital's written medication-safety policy. Otherwise hold/escalate incomplete assessments. The development build never enables this policy on the hospital server.

If assigning Clinical Interaction User reports that the role does not exist, install server 0.14.0 on the actual server. Open Server Control as Administrator under the original setup account, select Accounts > Repair staff roles, then retry the account change. Updating only a workstation does not update the server database. Normal server startup now restores missing role definitions without changing existing role assignments.

Automatic local migration backups use an encrypted archive and a CurrentUser DPAPI-protected key sidecar. Keep that folder and original Windows account protected. They support local authorized rollback, not independent off-site disaster recovery. Continue the existing portable backup/recovery procedure. Direct advanced CLI migrations require an independently verified backup; the automatic backup described above is the Server Control workflow.

## Search, stock, barcode and monographs

Open Drug Reference. The inner navigation includes Drug Search, Generic Drug Directory, Brand Directory, Therapeutic Classification, Drug Interaction Checker, Drug Allergy Checker, Drug-Disease Checker, Dosage Reference, Renal Dosage Guide, Hepatic Dosage Guide, Pregnancy and Lactation, Antibiotic Reference, IV Compatibility, DDHI Hospital Formulary, AI Drug Assistant, Drug Safety Alerts, Database Administration, and Clinical References and Updates.

Type generic/brand/ingredient/synonym/class/manufacturer/registration text or a registered barcode. Search updates after a short pause. Spelling suggestions require explicit exact-product verification; they never create an ingredient mapping. Results are bounded to 200 displayed rows; narrow the query when the limited-results flag is shown. Inventory scans use existing approved package mappings and GTIN checks. Unknown/ambiguous codes do not become products. The stock filter excludes expired/recalled unavailable stock; final quantity/reservation checks still apply.

Single-click a generic or brand: its selected topic opens automatically. The medicine stays selected when you move between reference headers. Drug Interaction Checker shows interaction content; Drug Allergy Checker shows allergy/hypersensitivity and cross-reactivity content only. Dosage, renal, hepatic and the other medicine topics each filter their own published sections and research draft. Use Open selected topic to reopen it. Concise / expanded switches the amount of approved content shown. Missing monographs/sections and overdue reviews are explicit. Catalog descriptions and unit costs are not clinical advice or selling prices. Current stock is read from the central inventory, with reservations and batch/location/status shown. Reference-only ingredients/drugs/products do not create inventory records. Generic grouping never authorizes clinical substitution by itself.

The existing Scan Medicine screen and Medicine Master also have an Open drug reference / Clinical reference action. Scanners remain optional. Favorite/unfavorite stores your own reference choices. Recent searches are held only in that client session and cleared at sign-out. Source links and FDA verification dates are shown as supplied in published content. Philippine registration and hospital formulary approval remain separate; neither is inferred from an international medicine name.

## Build and review a clinical database

Only Chief Pharmacists and Pharmacists author/import/review clinical packages. Technical System Administrators can inspect permitted status/history but cannot grant clinical approval. Existing roles are reused; a pharmacist acts as clinical reviewer. Separate Physician/reviewer identity roles are not introduced in this foundation release.

1. Start from samples/clinical-reference. Use a schema-1 JSON package, Kind/Json CSV, CSV-bundle ZIP or an .xlsx workbook with Manifest, Sources, Ingredients, Drugs, Products, Packages, Monographs and Rules worksheets. Array/complex cells contain JSON; dates are ISO yyyy-MM-dd text. Do not use formulas, macros, external links or Excel date serial numbers. Limits: 20 MB input archive, 2,000,000-character clinical package and 5,000 records per collection. See the import README.
2. For every clinical section/rule, record the source key, organization, document, public HTTPS URL/identifier, revision/retrieval dates and lawful-use basis. Preserve original severity separately from the hospital's mapped severity. Do not place access tokens, patient identifiers or secret URLs in source records. Do not import unlicensed vendor data.
3. Use Import / preview package. Verify counts, SHA256, references, duplicates, reversed ingredient-pair duplicates, required conditions, review dates and license permissions. Confirm rights and enter the authorization reference. Commit creates a Draft transactionally; failed imports do not partially populate content.
4. Select the draft in Content versions and Submit it. A different pharmacist must Review it. The author cannot review or approve their own package. A Chief Pharmacist other than the author must Approve it; the reviewing Chief may also be the approver. None of these actions is performed automatically by AI or by importing.
5. Publish only after actual clinical/source validation. Empty/source-only and overdue packages cannot be published. Publishing creates an append-only publication revision. Drafts and unpublished changes do not screen medications.
6. Edit source package creates a new version; change Version before preview/import. Published payloads/rules/reviews cannot be edited in place. Restore publication appends a pointer to an earlier approved, non-overdue published version. It preserves history and invalidates existing pending assessments.
7. Map inventory medicine to an exact published product after verifying ingredients, generic/approved synonym, brand, strength, form, route and package evidence. Mismatches are rejected. New versions require current verified mappings; no name-based auto-mapping occurs. Inventory stock is not duplicated or altered by mapping.

The current schema supports ingredients, combination-drug ingredients, products, packages/barcodes, source records, structured monographs, original/normalized severity, ingredient/class/disease/food/supplement/allergy/duplication rules, IV condition predicates, publication/review history, mappings, screenings and interventions. Original package content is pinned and checksum-verified. Review dates, sources, absent sections and limited coverage remain visible.

## Run a reference safety screen

Select medicines and choose Add selected, or use barcode lookup. You can add published reference-only drugs/products, including outside brands, without creating hospital stock. Remove individual medicines or clear the list. Choose Run safety check.

Enter only the minimal encounter reference. Reconcile the actual active medication list, including outside/OTC/supplement use; the app does not infer it from old issues. Enter optional daily dose, explicit units, route and frequency. Daily dose is not the quantity being dispensed. Ambiguous decimal/group separators are rejected or marked incomplete. The application does not invent missing doses or calculate cumulative exposure/dose conversions in this foundation release.

Keep allergy history Unknown unless reviewed. Document exact ingredient/class/brand identity, reaction, severity/date, confirmed/suspected status, intolerance, information source and verification state. A brand allergy needs its exact reference/inventory ID and a current verified ingredient mapping; unresolved identities remain incomplete. Intolerance is distinguished from confirmed allergy. Class cross-reactivity requires a published rule and is not assumed for every medicine in a broad class. Add relevant condition/food/supplement keys and rule context; unrecognized terms and missing conditions remain unknown.

The server evaluates every entered medication pair, resolves verified combination products, checks exact ingredient duplication and declared allergies, and applies only published rules. Directional effects retain their source orientation regardless of list-entry order. Conditional missing data or stale rules retain UNKNOWN status and the potential severity. A missing pair rule is UNKNOWN, not a negative interaction. An explicit NoKnownInteractionFound rule applies only to its cited scope and is never a guarantee of safety.

Results show counts, severities, original source classification, evidence, mechanisms/consequences, management/monitoring, supported dose/alternative text, conditions and review dates. Contraindicated/major findings are prominent; moderate findings use amber, minor/unknown findings use neutral styles. Incomplete coverage is prominent. The source identities/version are retained.

Pharmacists can record Hold, Escalate or Proceed with documented review. Management and an authorization/reference are required. Incomplete coverage requires the approved Chief policy plus explicit independent review. Contraindicated or potentially contraindicated findings additionally require documented prescriber clarification/authorized escalation. No AI decides or overrides the decision. Technical/read-only users cannot record a pharmacist decision.

## Dispensing integration

Verify and dispense still checks the original order, actual brand, patient, manual-dispensing policy, barcode/package/batch, expiry, recall, reservation and quantity. After the transaction form, the client adds the actual issue product to the screening list and opens the reconciliation/context screen, then the pharmacist review window. Cancel/Hold/Escalate performs no stock movement.

A proceeding assessment is pinned to the pharmacist, workstation, encounter, exact order/balance/quantity, actual medicine, dataset publication, policy and medicine/brand-allergen mappings. It expires after 15 minutes and can support only one committed issue. A changed context, mapping, policy, publication or batch requires re-screening. The idempotency key still prevents duplicate committed issues on a retry. Old clients/direct calls missing the assessment are refused.

## IV, dosage, formulary and advanced sections

IV compatibility is a separate mode. Rules require exact concentration values with units for both medicines, diluent, temperature, container and contact conditions. Ordinary drug-interaction results do not establish IV compatibility. No validated IV dataset is supplied; without it the result is UNKNOWN.

Dosage/renal/hepatic/pregnancy/lactation/antibiotic/formulary sections display approved sourced monograph sections. Missing content stays unavailable. This foundation does not implement validated dose calculators, CrCl/eGFR/Child-Pugh calculators, cumulative-exposure arithmetic, automatic dose maxima, infusion calculations, susceptibility generation, automated antibiogram processing, a normalized P&T committee/restriction enforcement system or clinical photos. Do not infer guidance from an empty section. Source-specific renal methods and narrative pregnancy/lactation information must be provided and reviewed.

AI Drug Assistant provides optional source-linked draft research when enabled on the server. It is separate from approved clinical content and cannot make patient-specific decisions or clear dispensing.

## Reports, audit and privacy

Drug Safety Alerts exposes role-authorized screening/intervention history. Open your own screening; Chief Pharmacists/Auditors have the permitted investigation access. Immutable screenings retain the medicine resolution, entered context, results, digest and dataset pointer. Interventions retain actor/role, decision, management, clarification and authorization. Audit Trail also records central actions/access with workstation and server date/time.

Print / PDF uses the Windows print system. Export report writes the visible clinical report, including uncertainties and source/version context. Delivery to paper/PDF/local disk is client-reported, not independently verified by the server. Use only authorized hospital interfaces; keep patient names out of free text. Cerebro's existing CSV exchange and live-posting-disabled state are preserved. There is no direct Cerebro database access.

## Validation and acceptance

Automated synthetic engineering tests cover import/permissions/approval separation, ingredient combinations, declared severities, missing/conditional/stale coverage, dosage-unit ambiguity, allergies/intolerances, immutable records, publication rollback, exact dispensing binding, idempotency and concurrent server clients. They do not validate real clinical claims. See the clinical validation checklist and capability matrix. Hospital pharmacist validation, source permissions, real four-workstation/LAN testing, physical scanners, clean-server installation and DPO/production acceptance remain pending.

## Enable automatic research using your existing key

1. Install server 0.14.0 and client 0.12.0. On the dedicated server open Server Control as Administrator using the original setup Windows account.
2. Open Research setup. Enter the existing OpenAI API key directly in the password field. Do not put it in chat, connection files, source files or screenshots. Leave the field empty on later saves to retain the saved key.
3. Keep or select an OpenAI GPT model supporting Responses, web search and structured output (default gpt-5.4). Enable automatic source-linked AI research and save. API/web-search charges apply to your OpenAI project; the application does not use your ChatGPT subscription as an API credential.
4. On a workstation open Drug Reference, search for the generic and single-click it. Research gathers all 14 public reference topics in one request and caches them on the central server for seven days. Changing headers displays only the relevant topic and does not repeat the paid request. If the server was enabled after the client opened, refresh or choose Research selected medicine.
5. Research may take a few minutes. Official HTTPS source links, model and research date appear with each topic. Unknown identity, missing evidence, unverified citations, provider errors and unavailable internet stay explicit; no unsupported information is manufactured. Up to 20 new research jobs per server per hour are allowed. Existing cached drafts and published local information remain accessible within their stated limits.

The key is encrypted with Windows machine protection in the prepared instance's protected research-key.dpapi file. Settings are in research.json and draft cache files in research-cache. Only the server uses the key; Windows service access is scoped to the pharmacy API. SmartPharmacy never reads or changes AI Clinical Intelligence's vault. Disable automatic research in Research setup to stop new external requests. Back up these sensitive settings separately with the server's protected configuration procedure; research cache is not a clinical publication or a database backup.

For topic research, only the public generic name and requested reference topics are sent as research input. Custom combination research sends the selected public medicine/ingredient names as described below. Patient data, reconciliation/allergy histories, staff accounts and stock quantities are excluded. AI drafts are visibly unreviewed, never written into clinical publications or used by the dispensing engine. Export research draft saves source-linked JSON for a pharmacist's reference; it is not an import-ready approved package. A pharmacist must independently validate source evidence and normalize authorized content through the existing import/review/Chief approval/publication workflow.

Hospital formulary decisions, institution safety policy, content administration, audit history and clinical approval remain local hospital functions. Internet research cannot invent hospital approvals or patient allergy facts. Renal/dose/IV research is general source-based reference, not a validated calculator, individualized regimen or compatibility clearance.

Implementation references: https://developers.openai.com/api/docs/guides/tools-web-search and https://developers.openai.com/api/docs/guides/structured-outputs . Consult official source documents directly; research summaries can be incomplete or wrong. Live API verification requires a key entered by the operator and was not performed during the software fixture checks.

## Research visibility and citation patch

Client 0.12.0 and server 0.14.0 include fixes for the small workstation results area and an intermittent citation-validation failure. The existing API key is retained; do not create a new key or initialize a new database. Research status is always shown above the results. Secondary actions (favorites, exports, printing and expanded view) are under More reference tools. The medicine grid adjusts to the number of results, leaving more room for the topic. Reading window still opens a larger view.

When no hospital-reviewed monograph exists, the available AI draft is shown first. No approved monograph describes the separate hospital-reviewed database; it does not mean the API research is empty. AI drafts remain unreviewed and cannot clear dispensing. Clicking the same medicine or Refresh after enabling research rechecks the server configuration and retries when needed. Working requests are shared instead of duplicated. Provider/key/model/quota/request-format errors are visible in the research banner.

Citations that differ only by a document page fragment (for example a PDF URL and the same URL ending in #page=1) identify the same source document. Query parameters and document paths remain distinct. Unsupported citations on Unknown topics are removed without rejecting valid topics. Unattributed Supported content is still downgraded to Unknown. The patch was checked against an actual public-generic provider response; this validates the integration, not clinical accuracy or hospital approval.

## Drug Interaction Checker — automatic and optional website

The primary checker automatically generates a complete narrative through the existing server OpenAI API; the optional website choice preserves actual imported ChatGPT answers. Catalog membership is optional. The old fragment-based combination analysis remains disabled. See the ChatGPT-assisted chapter below for the current steps. Local published reference remains a separate reference tab and does not synthesize a substitute answer.

## Restricted nurse-station setup

Use a separate standard pharmacy administration computer. In User Administration create an individual Clinical Interaction User account for each doctor, nurse or pharmacist. Enter the staff name and professional designation. A designation does not grant pharmacist dispensing powers. Existing staff may be assigned additional roles by an authorized administrator.

In Workstation Management select the registered nurse computer, choose Set nurse-station access, enter its reserved private IPv4 address as observed by the server, select restriction and separately approve printing if hospital policy permits it. Save with a reason. The nurse-station cap overrides broader account roles and permits only Drug Interaction Checker and session/help functions. Other main headers and clinical administration are unavailable; direct API requests are blocked too. Changing a client-supplied computer name/header or re-registering it at that address does not remove the server cap.

IT must maintain a DHCP reservation/static address and a direct IPv4 LAN connection. This is an address-bound access policy, not hardware attestation. Shared/NAT addresses restrict every connection behind that address and cannot identify one physical computer. A change of network address requires IT review and an updated restriction; network controls must prevent users bypassing the reserved connection. Do not configure the administration computer as a nurse station. Access restrictions take effect on server requests immediately; clients refresh their menu on heartbeat or a restriction response. Re-sign-in is required to lift a restriction embedded in an existing bearer ticket.

The Clinical Interaction User role alone is restricted on every computer. On a standard pharmacy workstation, broader assigned roles retain their authorized access. Clinical publication/dispensing and the custom reference-only check remain separate workflows.


Identity source documentation: https://lhncbc.nlm.nih.gov/RxNav/APIs/api-RxNorm.getDrugs.html and https://lhncbc.nlm.nih.gov/RxNav/APIs/api-RxNorm.getRelatedByType.html . RxNorm supplies identity only; no external interaction dataset or PH registration is inferred.


## Automatic interaction reports and website choices

Client 0.12.0 | API 0.10.0 | Server Control 0.14.0 | 9 December 2026

## Choose your workflow

The workflow selector offers Automatic in-app check (OpenAI API) and ChatGPT website (manual submit/import). Automatic is the default. The optional ChatGPT plugin bridge can return an authorized website assessment without copying the answer, once IT connects its approved gateway/tunnel. It is off until explicitly enabled and connected. See CHATGPT_PLUGIN_SETUP.md.

## Automatic checking — no answer copying

Enter two or more generic/brand medicines, review parsed fields and Confirm Medication Profile. Names outside the hospital catalog are accepted; unknown brands/ingredients require explicit uncertainty acknowledgement. Keep package strength, prescribed dose, schedule, route and duration separate. QID and Q6H remain distinct; PRN and concentrations are not converted to invented daily doses.

Click Check interactions once. Review the exact medicine profile and optional non-identifying context, remove identifiers and authorize processing by the hospital's existing server OpenAI configuration. The server researches and prepares the report; the completed answer returns directly inside DDHI. The key stays on the server. Typing does not issue API requests. A busy check does not start duplicate paid requests; after a brief connection failure, use Check interactions to resume the existing job.

The complete narrative replaces the old evidence-fragment projection. All seven topics must contain explanation: Mechanism of interaction, Potential adverse effects, Magnitude of interaction, Recommended management, Alternative medicines, Clinical precautions and Practical recommendation. The report also includes the confirmed input profile, summary, overall assessment, final assessment and limitations. Sources are not limited to a fixed domain whitelist. Advice must explain uncertainty instead of leaving blank sections or inventing figures, sources, doses or reassurance. References appear after the main guidance. A complete software format is not a guarantee of clinical accuracy or exhaustive coverage.

If the provider leaves topics incomplete, the server makes at most one automatic completion-repair request. Both requests use the existing server limit; API/web-search charges apply. Network, authentication, quota and provider failures do not trigger unbounded paid retries. Empty/refused/interrupted responses never become a blank finalized report. An incomplete original is retained where available, clearly labelled with the problem and explicit retry guidance. Cancel checking stops the job; a canceled or failed assessment cannot clear dispensing.

Follow-up questions can also be checked automatically within the same current analysis. A new patient requires New Analysis, which clears previous context. The original full answer, model/response ID, usage and source metadata are retained separately from clinician notes and review status. Private saved history remains opt-in and encrypted; it requires the matching database AND data-protection key/certificate backup for recovery.

## Server requirements and privacy

Use Server Control > Research setup to enable the existing research service, retain the approved configured model and protected API key, and verify outbound access to api.openai.com. Updating a workstation alone does not update the separate server. No API key is included in installers, plugin ZIPs, logs or Git. This build did not install or replace the actual hospital server's credential.

Requests use store:false with DDHI-owned current-session context; no provider conversation or previous_response_id is retained. This does not by itself establish Zero Data Retention or a regional-processing guarantee. Optional clinical context and doses are sent only after explicit authorization, unlike the old public-name-only topic pipeline. Hospital account/privacy/retention arrangements must cover that processing. Unrelated reference-topic research keeps its existing settings.

Qualified clinical review, role/nurse-station restrictions, output policy and no automatic clinical publication remain in force. Use Print/Export PDF only when authorized; verify the actual Windows PDF save dialog/printer output. Automated synthetic checks do not establish clinical or clean separate-server acceptance. No live consumer conversation or actual-server provider success is inferred from transport fixtures.

## Second choice — actual ChatGPT website

Select ChatGPT website (manual submit/import). DDHI prepares the full question from the same confirmed entries. Review/copy it, open the official website, submit it and wait for completion; then Import website answer. Exact imported text is preserved inside DDHI. No hidden browser automation or automatic scraping is used. The detailed optional workflow is in CHATGPT_CHECKER_GUIDE.md.

To avoid copying the website answer, use the authenticated plugin described in CHATGPT_PLUGIN_SETUP.md. Prepare ChatGPT plugin connection shares only the current confirmed profile and issues its scoped connection key. After IT configures the endpoint and ChatGPT tool discovery is verified, ask the plugin to assess and return the complete answer. Wait for plugin answer retrieves it directly into DDHI. The prepared package alone does not establish that connection.


## ChatGPT-assisted Drug Interaction Checker

Client 0.12.0 | API 0.10.0 | Server Control 0.14.0 | 9 December 2026

## Enter once, read the answer in DDHI

1. Open Drug Reference > Drug Interaction Checker. Restricted clinical accounts open this checker directly.
2. Type two or more medicines in the medication box. Separate medicines with new lines or semicolons. Include the actual prescribed doses and schedules. Choose Review parsed medicines, edit any proposed fields and confirm the medication profile. Catalog lookup is optional; names outside the hospital catalog are accepted with explicit identity uncertainty. Brand ingredients are never guessed. Package strength is separate from prescribed dose.
3. Choose Analyze with ChatGPT. Review the complete question, remove identifiers and confirm hospital authorization. DDHI copies the reviewed question and opens the official ChatGPT website. No clinical information is placed in a browser URL.
4. In an authorized ChatGPT account, start a new conversation for each patient/context. Paste and submit the copied question once. Wait until ChatGPT finishes and use its normal Copy answer action. DDHI cannot observe or control generation.
5. Return to DDHI and choose Import ChatGPT Answer. Confirm that generation finished and the answer belongs to this exact medication profile. The full answer opens in the formatted report. Original ChatGPT Answer retains the exact imported text and its SHA-256 fingerprint. No API report replaces or rewrites it.

ChatGPT submission and answer copying remain user actions. Automatic submission, scraping, account-cookie reuse and automatic answer extraction are not implemented. The app does not embed a signed-in ChatGPT browser. The completed answer is displayed inside DDHI after import. ChatGPT subscriptions and OpenAI API billing are separate; the server API key is not a consumer ChatGPT login. Unrelated drug-reference research may continue using its existing API settings and charges.

## Complete report and follow-ups

The prepared question requests the seven clinical sections, medication profile, summary, overall classification, final assessment and limitations from the requested report format. Dosage, schedule and optional non-identifying clinical context are included after your authorization. QID and Q6H remain distinct. PRN has no invented fixed daily total. Calculations are displayed only for an explicit unambiguous dose and schedule; slash strengths, concentrations and conflicting instructions require review.

An incomplete answer is retained as an Incomplete ChatGPT Clinical Report. Inspect Completeness / identity review, choose Copy Completion Request, ask ChatGPT in the same conversation for the complete corrected answer, then re-import. Missing binding/completion markers require an authorized qualified reviewer to attest the profile/origin; a marker is not proof of origin or clinical accuracy. Wrong profile, dose or schedule is rejected, with the pending original still recoverable or discardable. Re-imports preserve superseded originals separately. Large reports that exceed safe display limits remain available as originals; no partial document is presented as final.

Ask Follow-up Question prepares a separately identified request for the same conversation. Submit it in ChatGPT, then Import Follow-up Answer. Follow-ups stay separate from the original report and invalidate prior review. For a different patient, choose New Analysis: previous medicines, context, answers, follow-ups and notes are cleared from the current view. A browser conversation is not cleared by DDHI; start a new one yourself. Account sign-out clears the workstation view.

## Review, print and policy

Add Clinical Notes stores the clinician's own comments separately. Mark as Clinically Reviewed requires an assigned Pharmacist, Chief Pharmacist or Clinical Reviewer role, qualification attestation, critical-recommendation verification and a review comment. System Administrator alone is not clinical approval. New notes or answers invalidate the current review and preserve past review metadata. Imported origin and completion remain user-attested, not independently authenticated ChatGPT provenance.

Report controls provide complete-answer copying, authorized original recovery, print and PDF through Windows Microsoft Print to PDF. Hospital policy and workstation permissions are checked on the server, including after the print dialog. Printing may require clinical review. The app records job submission; operators must confirm actual printer delivery or the Windows PDF save dialog. No physical-print or PDF-save acceptance has been claimed. Unsafe HTML is never executed; links require explicit clicks and public HTTP(S) destinations. Remote images and scripts are not loaded.

Scientific references remain in the original report. They are not stripped, silently shortened or converted to invented evidence. Exposure charts are only derived from explicit source-labelled numeric tables after a qualified reviewer separately attests source/condition verification. Percent change and fold change are separate units; bars never represent invented adverse-event probabilities.

System Administrators can open Report, history and administration > Checker Administration to enable/disable the feature, authorize storage, restrict roles, choose qualified review roles, control copy/print/PDF, require review before output and edit the complete prompt template. Mandatory sections, profile markers and the completion marker are retained. API fallback is permanently off for this checker. The server audit contains staff, role, workstation, timestamps and action identifiers/hashes, not raw medicine lists, answers or patient context.

## History, privacy and recovery

Central history is OFF by default. Save Analysis requires enabled hospital policy and explicit consent each time. Saved revisions are append-only, encrypted using the server data-protection keys and private to the owning staff account. Analysis History displays the 100 most recent saved revisions and filters those displayed rows by medicine or analysis ID. Older revisions remain stored but are not browsable in this release. Saved history is not automatically reused as a new assessment; choose New Analysis for a new context.

Unsaved analyses exist in server memory for at most eight hours, subject to bounded session/memory capacity. They are not durable drafts and can be lost on restart. Save/recover authorized material before leaving. The operating system clipboard and the separate ChatGPT conversation follow their own retention; DDHI does not silently clear or monitor them. Use only hospital-approved account/privacy settings, omit all identifiers and consider re-identification from detailed clinical context. Public medicine names do not make accompanying context non-sensitive.

Back up the database AND matching server data-protection key ring and the certificate/private key protecting that ring through the existing approved protected configuration recovery procedure. Database backup alone cannot recover encrypted analyses. Retain key/certificate access under approved IT custody. Immutable history requires a separate approved retention/disposal process; there is no per-user delete or automatic retention purge in this build. A missing key produces a recovery error, not an empty substitute answer.

## Upgrade and rollback

Take an independently verified encrypted database/configuration/key backup before installation. Upgrade the actual server to 0.14.0 and use Server Control as Administrator under the original setup account to apply database updates. Existing accounts, catalog, stock and pairing identity stay in place. The migration adds ChatGptPolicyRecords and ChatGptAnalysisRecords and their runtime grants/immutability triggers; it does not replace clinical rules. Repair staff roles if needed to add Clinical Reviewer. Then update clients to 0.12.0 and verify health and existing operations.

Rollback application binaries using the checkpoint backup only in an approved maintenance window. The old API checker can become available again in old binaries; disable research/close checker access before rollback. Do not drop the new immutable tables or claim a destructive down-migration is supported. Keep the additive schema and protected keys, or perform a coordinated full database/configuration restore with IT. Do not mix old and new client/server versions for this workflow.

## Acceptance still required

Automated fixtures verify software parsing, role access, completeness, original preservation, encryption, policy and rendering. They are fictional and are NOT clinical validation or actual ChatGPT transcripts. The three supplied examples are scenario descriptions, not full original answers. Before hospital acceptance, an authorized clinician must submit each scenario in the hospital-approved ChatGPT account, import the complete actual response, compare every section/table/original, verify high-risk recommendations against current authoritative prescribing information, test follow-ups/new-patient isolation, save/reload after protected-key recovery, and confirm actual printer/PDF output on separate hospital computers. Do not infer clinical coverage or prescribing permission from a successful software test.

## Glossary

Browser-assisted: DDHI prepares and imports; the user operates the official ChatGPT conversation.
Original: the exact imported text; formatting does not alter its stored value.
Binding markers: analysis/profile identifiers used to detect mismatched imports; not proof of source authenticity.
Complete: structurally complete, with required sections and profile checks; not a medical accuracy rating.
Clinically reviewed: a named authorized clinician attested review of the current content fingerprint.
Uncertainty: missing or unestablished identity/evidence; never equivalent to a safe interaction.
