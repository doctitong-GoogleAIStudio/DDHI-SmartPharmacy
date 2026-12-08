# DDHI Drug Reference & Interaction Checker

Client 0.11.1 / API 0.9.1 / Server Control and server installer 0.13.1. Foundation evaluation edition, 6 December 2026.

## What this release provides

The new Drug Reference sidebar is part of SmartPharmacy, using its hospital logo, accounts, role permissions, central server, inventory IDs, barcode resolver, HTTPS connection and audit trail. All workstations use the same published local content. Internet access is not needed for routine searches/screens; the hospital server must be available. Historical dispensing is never automatically treated as the current medication list.

The user selected a governed workflow without a licensed clinical dataset. No approved real-drug interaction rules, copied commercial monographs or IV compatibility tables are shipped. Optional source-linked AI research drafts are separate from published clinical data. The supplied source registry is informational metadata, not clinical knowledge. Unknown coverage stays UNKNOWN. The application is not equivalent in coverage to a licensed comprehensive reference.

## Install and migrate

1. Retain a verified independent encrypted database/configuration backup and the original server setup Windows account. Close pharmacy clients for the maintenance window.
2. Install the matching server package over the existing installation. Do not initialize a new instance over existing data.
3. Open Server Control as Administrator under the original setup account and choose Server status > Apply database updates. This now stops the owned server, creates an authenticated encrypted local pre-schema backup under its protected migration-backups folder, applies additive migrations and restarts. A backup failure stops the migration.
4. Update all clients to 0.11.1. Older clients cannot silently bypass the new dispensing review gate.
5. Check health, existing accounts/catalog/stock and Audit Trail. Existing clinical/stock/audit history is retained. The idempotency-result field is widened to text without rewriting results.
6. Initially clinical coverage is empty and manual handling of incomplete coverage is disabled. A Chief Pharmacist may enable Drug Reference > Database Administration > Hospital safety policy ONLY after obtaining the hospital's written medication-safety policy. Otherwise hold/escalate incomplete assessments. The development build never enables this policy on the hospital server.

If assigning Clinical Interaction User reports that the role does not exist, install server 0.13.1 on the actual server. Open Server Control as Administrator under the original setup account, select Accounts > Repair staff roles, then retry the account change. Updating only a workstation does not update the server database. Normal server startup now restores missing role definitions without changing existing role assignments.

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

1. Install server 0.13.1 and client 0.11.1. On the dedicated server open Server Control as Administrator using the original setup Windows account.
2. Open Research setup. Enter the existing OpenAI API key directly in the password field. Do not put it in chat, connection files, source files or screenshots. Leave the field empty on later saves to retain the saved key.
3. Keep or select an OpenAI GPT model supporting Responses, web search and structured output (default gpt-5.4). Enable automatic source-linked AI research and save. API/web-search charges apply to your OpenAI project; the application does not use your ChatGPT subscription as an API credential.
4. On a workstation open Drug Reference, search for the generic and single-click it. Research gathers all 14 public reference topics in one request and caches them on the central server for seven days. Changing headers displays only the relevant topic and does not repeat the paid request. If the server was enabled after the client opened, refresh or choose Research selected medicine.
5. Research may take a few minutes. Official HTTPS source links, model and research date appear with each topic. Unknown identity, missing evidence, unverified citations, provider errors and unavailable internet stay explicit; no unsupported information is manufactured. Up to 20 new research jobs per server per hour are allowed. Existing cached drafts and published local information remain accessible within their stated limits.

The key is encrypted with Windows machine protection in the prepared instance's protected research-key.dpapi file. Settings are in research.json and draft cache files in research-cache. Only the server uses the key; Windows service access is scoped to the pharmacy API. SmartPharmacy never reads or changes AI Clinical Intelligence's vault. Disable automatic research in Research setup to stop new external requests. Back up these sensitive settings separately with the server's protected configuration procedure; research cache is not a clinical publication or a database backup.

For topic research, only the public generic name and requested reference topics are sent as research input. Custom combination research sends the selected public medicine/ingredient names as described below. Patient data, reconciliation/allergy histories, staff accounts and stock quantities are excluded. AI drafts are visibly unreviewed, never written into clinical publications or used by the dispensing engine. Export research draft saves source-linked JSON for a pharmacist's reference; it is not an import-ready approved package. A pharmacist must independently validate source evidence and normalize authorized content through the existing import/review/Chief approval/publication workflow.

Hospital formulary decisions, institution safety policy, content administration, audit history and clinical approval remain local hospital functions. Internet research cannot invent hospital approvals or patient allergy facts. Renal/dose/IV research is general source-based reference, not a validated calculator, individualized regimen or compatibility clearance.

Implementation references: https://developers.openai.com/api/docs/guides/tools-web-search and https://developers.openai.com/api/docs/guides/structured-outputs . Consult official source documents directly; research summaries can be incomplete or wrong. Live API verification requires a key entered by the operator and was not performed during the software fixture checks.

## Research visibility and citation patch

Client 0.11.1 and server 0.13.1 include fixes for the small workstation results area and an intermittent citation-validation failure. The existing API key is retained; do not create a new key or initialize a new database. Research status is always shown above the results. Secondary actions (favorites, exports, printing and expanded view) are under More reference tools. The medicine grid adjusts to the number of results, leaving more room for the topic. Reading window still opens a larger view.

When no hospital-reviewed monograph exists, the available AI draft is shown first. No approved monograph describes the separate hospital-reviewed database; it does not mean the API research is empty. AI drafts remain unreviewed and cannot clear dispensing. Clicking the same medicine or Refresh after enabling research rechecks the server configuration and retries when needed. Working requests are shared instead of duplicated. Provider/key/model/quota/request-format errors are visible in the research banner.

Citations that differ only by a document page fragment (for example a PDF URL and the same URL ending in #page=1) identify the same source document. Query parameters and document paths remain distinct. Unsupported citations on Unknown topics are removed without rejecting valid topics. Unattributed Supported content is still downgraded to Unknown. The patch was checked against an actual public-generic provider response; this validates the integration, not clinical accuracy or hospital approval.

## Custom Medicine Check and external medicines

Open Drug Reference > Drug Interaction Checker > Custom Medicine Check. Nurse-station users open this checker directly after sign-in.

1. Enter a public generic or brand name. Search hospital checks the catalog/reference; Search external (NLM) looks up medicines outside hospital inventory. Neither requires stock to be present. Refine the strength/formulation when several matches appear.
2. Select an exact result and choose Review identity / add. Check the ingredients, product name, formulation and source against the prescription/package. Combination products expand to all established ingredients. Confirm the review and optionally enter total daily dose, explicit unit, route and frequency.
3. For any name missing from both searches, choose Use unlisted name. This accepts medicines outside both catalogs without creating a hospital medicine record. Its ingredients remain unresolved for approved local rules. Source-linked AI research must establish identity from official references; it cannot guess a brand composition or turn this entry into approved content.
4. Add 2–30 distinct medicines. Different brands of the same ingredient are allowed and flagged for duplicate exposure. At most 60 established ingredients are expanded. Expand Add / replace medicines and edit context to use Edit dose / route, Replace selected, Remove and Clear. The editor collapses after a check to leave room for the findings; Reading window opens a larger view. These actions change the list. Any list/context change invalidates previous results.
5. Optional clinical context accepts age, eGFR, pregnancy and liver status without names or patient identifiers. These fields and dose/route/frequency values remain on the hospital server; absent context stays unknown.
6. Click Check interactions. Hospital-reviewed DrugDrug rules and ingredient-duplication flags appear first. The main report has a concise summary and seven numbered expandable clinical sections. Scientific references and study details stay collapsed until requested. With server research enabled, Include AI source-linked research is selected initially and the actual combination is researched automatically. Uncheck it to use only the available local rules. Research this combination explicitly retries or retrieves the current sign-in's result; API/web-search charges apply.
7. AI findings appear separately as unreviewed drafts. Expand Evidence and sources for supporting references; Research details contains the model and research time. Public medicine/ingredient names and public finding/evidence text for the chosen combination are sent to OpenAI; local patient context, doses, staff details and stock are excluded. Unreturned pairs, unknown brands, unestablished ingredients and inadequate source coverage remain UNKNOWN. No interaction identified within checked sources never means safe.
8. Review the concise concern, suggested professional review and monitoring with the responsible prescriber/pharmacist. Expand Evidence and sources only when deeper explanation is needed. The checker does not change a prescription, authorize substitution, publish clinical content or clear dispensing.
9. Print / PDF is available under account/workstation policy. The report includes the entered list/context, staff, computer, check time, findings and draft labels. Treat it as clinical information. Print completion is client-reported; physical delivery is not verified.

## Source checks and incomplete coverage

The AI Research Assistant first searches allowed prescribing, professional and peer-reviewed medical sources, then the server retrieves cited HTML/XML/plain-text bodies and checks short supporting excerpts. An additional model request assesses whether that retrieved text supports the clinical assertions. A valid URL alone is insufficient. Failed retrieval, unsupported claims, conflicting evidence without qualification or an incomplete support review withholds source-checked status and keeps coverage UNKNOWN. OpenAI-generated reference guidance can still appear for clinician review, explicitly labelled AI reference only and not independently verified. This guidance never becomes an approved finding or dispensing clearance. This is engineering validation of source support, not independent clinical or pharmacist approval. PDF-only or inaccessible evidence cannot currently pass automatic body verification; any AI reference guidance remains unverified. Up to 12 source bodies and 40 concerns are reviewed within a bounded evidence budget; any remaining pairs stay explicitly unassessed.

Coverage and unresolved pairs lists missing identities and the pairs without sufficient evidence. Counts of source-supported AI concerns do not mean the other pairs are safe. Cancel research stops a queued/running custom request; jobs have a five-minute overall deadline. Completed private results remain available for 30 minutes. There is no silent paid retry. A custom job can make two charged provider requests, sharing the server's 20-request hourly limit with topic research. Patient-specific dose/context remains excluded from external research and its support-review request.

Results are private to this sign-in, expire after 30 minutes and are periodically removed from server memory. Medication-list bodies are not stored in audit/idempotency records; counts, check/job identifiers, request hashes, database versions and outcomes are audited. NLM identity/search metadata may be cached in memory for 12–24 hours; it is terminology data, not an approved interaction dataset. International brand coverage is limited.

## Restricted nurse-station setup

Use a separate standard pharmacy administration computer. In User Administration create an individual Clinical Interaction User account for each doctor, nurse or pharmacist. Enter the staff name and professional designation. A designation does not grant pharmacist dispensing powers. Existing staff may be assigned additional roles by an authorized administrator.

In Workstation Management select the registered nurse computer, choose Set nurse-station access, enter its reserved private IPv4 address as observed by the server, select restriction and separately approve printing if hospital policy permits it. Save with a reason. The nurse-station cap overrides broader account roles and permits only Custom Medicine Check and session/help functions. Other main headers and clinical administration are unavailable; direct API requests are blocked too. Changing a client-supplied computer name/header or re-registering it at that address does not remove the server cap.

IT must maintain a DHCP reservation/static address and a direct IPv4 LAN connection. This is an address-bound access policy, not hardware attestation. Shared/NAT addresses restrict every connection behind that address and cannot identify one physical computer. A change of network address requires IT review and an updated restriction; network controls must prevent users bypassing the reserved connection. Do not configure the administration computer as a nurse station. Access restrictions take effect on server requests immediately; clients refresh their menu on heartbeat or a restriction response. Re-sign-in is required to lift a restriction embedded in an existing bearer ticket.

The Clinical Interaction User role alone is restricted on every computer. On a standard pharmacy workstation, broader assigned roles retain their authorized access. Clinical publication/dispensing and the custom reference-only check remain separate workflows.


Identity source documentation: https://lhncbc.nlm.nih.gov/RxNav/APIs/api-RxNorm.getDrugs.html and https://lhncbc.nlm.nih.gov/RxNav/APIs/api-RxNorm.getRelatedByType.html . RxNorm supplies identity only; no external interaction dataset or PH registration is inferred.


## Seven-section interaction reports (8 December 2026)



1. Open Drug Reference → Drug Interaction Checker (restricted clinical interaction users open the checker directly).
2. Add 2–30 medicines. Use a generic or brand search, hospital reference search, external NLM terminology search, scan/enter barcode, or medicine-only CSV import. Confirm identity and ingredients from the actual prescription/package. A barcode does not prove provenance or contain a complete clinical record.
3. Optional strength, dose per administration, total daily dose with explicit units, frequency, route, duration and indication remain separate. Missing values show **Not provided**. Do not enter patient names or identifiers. Exact unambiguous hospital-published names can resolve to ingredient definitions; ambiguous names remain unresolved. International brands may require manual identification and reviewed source research.
4. Click **Check interactions**. The server evaluates every distinct ingredient pair, including known combination-product ingredients. Thirty distinct ingredients produce 435 pairs. More ingredients in combination products produce more pairs. The complete table accounts for unsupported pairs as unknown.
5. Review the summary, then expand an interaction. Every report has exactly seven numbered sections: mechanism; adverse effects; magnitude; management; Alternative Medicines; precautions; practical recommendation. Severity and evidence confidence are separate. A reported exposure increase is not the same percentage increase in adverse-event risk.
6. Use **Filter reports** for medicine, severity, risk, confidence or action. Source references and study context are expandable. Missing clinical history, absent rules, overdue review and unavailable inventory remain explicit limitations.
7. If enabled by IT, AI research uses only public medicine/ingredient names and source text. It does not receive the optional patient context or dose fields. Its source-checked results and unverified reference guidance remain labelled separately from hospital-published rules. Research cannot approve prescribing, substitution, inventory movements or dispensing.
8. Conditional alternatives are re-evaluated against the complete remaining ingredient list using available local rules, including known cumulative patterns. Unresolved coverage remains unknown; no option is cleared automatically. Review diagnosis, susceptibility, formulation, allergies and contraindications. A medicine being in stock does not make it clinically preferable.
9. **Reading window**, **Copy report**, **Print report** and **Export PDF** use the same structured report. Copy/printing/export require the hospital's workstation print policy. PDF uses Windows **Microsoft Print to PDF** and its Save dialog. Cancelling creates no confirmed output. Audit records are client-reported print/export status, not proof of a physical print or saved PDF. Complete pair coverage is available in the app; routine print/PDF includes the summary and significant findings, rather than hundreds of unknown-pair rows.
10. Editing the list/context invalidates old results. Results expire after 30 minutes; sign-out clears the current report and its reading windows. Recheck after a clinical publication change. No disconnected dispensing is introduced.

### Medicine CSV

Use exactly these headers, with 1–30 rows:

`Name,Strength,Dose,Unit,Frequency,Route,Duration,Indication`

Only Name is required. Quote comma-containing fields. Unknown columns (including patient identifiers) are rejected. Imported dose text is per administration; it is never inferred to be a total daily dose. File size is limited to 64 KB. Confirm every imported medicine. Audit stores count and SHA-256 only, without filename or medicine-list body. Live Cerebro import remains disabled until an approved interface exists.

### Clinical evidence package — independent review required

`Database/clinical-evidence/ddhi-official-label-review-2026-12-08.json` is **unapproved review material**, never automatically imported, seeded or published. It contains original factual synopses of 19 specific versioned official labels: ten requested pair scenarios, five explicit cumulative patterns and conditional alternatives. It is a limited reference package, not a comprehensive licensed interaction service.

The supplied source manifest records SPL identifiers, effective dates, versions, verification date and source-document SHA-256. The generation script verifies the downloaded public source hashes before producing the package. Full downloaded label bodies remain outside the release. Source verification is engineering/content traceability, not independent hospital clinical approval. Proposed DDHI severity categories must be reviewed independently; they are not claimed to be FDA-assigned categories.

A pharmacist with clinical-content administration permission should inspect the JSON, source sections and appropriateness for hospital practice, confirm rights, then use **Drug Reference → Database Administration** to preview/import as a draft. A different authorized reviewer must approve publication through the existing workflow. LastReviewed and ReviewDue are provisional content-review dates, not evidence of that person's approval. If this starter package would replace an existing broader clinical publication, merge and review the content first; importing a standalone replacement loses the prior package's coverage. Never publish simply to remove an UNKNOWN banner.

Generic reference entities have no established marketed strength, brand, registration or barcode. The package has no Product records or stock mappings. Its ten limited monographs contain identification, an interaction synopsis and precautions only; other topics remain UNKNOWN. No marketed product is invented. Existing reviewed mappings remain required for fully verified inventory identity. A name-only inventory match is explicitly unverified and does not approve a substitution. Inventory snapshots subtract active reservations and exclude expired, recalled, quarantined and inactive stock; quantities can change after the snapshot.

Only explicitly published cumulative participant patterns run locally. Current review material covers QT prolongation, bleeding, serotonin syndrome, sedation/respiratory depression and nephrotoxicity. Other domains remain insufficient unless additional reviewed rules are published. Numerical effects from different inhibitors are never summed. Unknown coverage is not a negative finding.

### Installation, backup and rollback

1. On the **separate hospital server**, take an authenticated encrypted backup using the existing server tools. Preserve its password/key through the hospital's approved process and test a restore on an isolated machine. The development backup in this project's backups folder is not a backup of the hospital server.
2. Record installed versions, current clinical publication, pairing identity, protected configuration and custom server paths. Stop the DDHI API/worker using Server Control. Install the new server package as Administrator, preserving ProgramData configuration, database and pairing identity. No API key is included or replaced in this release. PostgreSQL credentials are never distributed in the client.
3. Start and verify server/database health. Install client 0.11.1 on the workstations, retaining their paired server identity. Check with an authorized restricted clinical interaction account that only the checker is accessible; printing remains a separate policy.
4. No relational database migration is introduced by this report upgrade. Existing immutable clinical-package JSON stores the optional structured report fields. Old packages remain accepted by the new version.
5. For rollback, stop services and restore the previous application binaries/installers. **Before downgrading**, republish the previous clinical package that contains no new Report/CumulativeRules/extended source properties, or restore the verified pre-upgrade database. Old binaries reject new unknown package fields. A database restore discards post-backup changes and requires explicit hospital approval. Preserve all later activity and follow the hospital recovery plan. Do not overwrite ProgramData or delete database accounts.
6. Confirm HTTPS/pairing and sign-in after upgrade/rollback. No firewall, hostname, certificate or password reset is required merely for this report feature. Existing LAN security continues unchanged.

### Validation and limits

The engineering suite tests all pair counts through 30 ingredients, combination expansion, seven-section ordering, numeric provenance/units, stale/conditional withholding, full-list alternatives, private ownership, role restrictions, metadata-only import/export audit and narrow stock calculation. Factual example regressions compare the review package with checked official-label passages. Synthetic UI and document checks do not constitute real-patient clinical validation. Dedicated clean-server installation, multidisciplinary hospital acceptance and the new live provider protocol acceptance are pending.

No new paid provider or library is added. Existing OpenAI research settings and API/web-search charges apply; richer structured responses can consume more tokens. Per-server request limits and five-minute job deadlines remain. Without internet, the running central server can use its hospital-published local rules; absence of an approved package remains UNKNOWN. It cannot supply exhaustive MIMS/Lexicomp/Micromedex coverage from an API key alone.

### Glossary additions

- **Candidate pair:** One unique unordered pair of distinct identified ingredients; checking it does not imply a rule exists.
- **Cumulative risk:** A source-supported concern involving a specified group of medicines; not the arithmetic sum of pair risks.
- **Magnitude:** A numerical observation with units, comparator and study context, such as AUC or serum concentration.
- **Cmax:** Observed peak concentration in the specified study.
- **AUC:** Area under a concentration-time curve; a measure of exposure, not a probability of harm.
- **Evidence confidence:** Source support and review status, separate from the seriousness of a possible effect.
- **Conditional alternative:** A possible treatment option requiring indication and complete-list review plus clinical authorization.
- **Unknown coverage:** Evidence or identity insufficient to assess; never equivalent to no interaction.


## Medicine-entry and sign-in fixes (0.11.1 / 0.13.1)

Medicine-name suggestions run in the background and keep the typing cursor available. A changed query cancels the older suggestion request. Click Check interactions once: the banner shows local checking, AI research and evidence review. Keep Include AI research selected to research the combination automatically when the server has its existing research key enabled.

Research uses the existing OpenAI API for concise ChatGPT-style synthesis. Sources include professional medical references, specialist interaction resources and peer-reviewed journals as well as current prescribing information. Scientific references and study context remain collapsed. ChatGPT website conversations are not imported as verified clinical evidence. Unsupported figures, doses and safety conclusions are not invented. See CHECKER_USABILITY_AND_SESSION_UPDATE.md for source and deployment limits.

The client automatically renews its short-lived login token. A new sign-in lasts up to eight hours, including while waiting for research. Manual sign-out, account access changes and the fixed shift deadline still require sign-in. Update both server and clients, then sign out and sign in once to replace old 20-minute sessions. Network interruption alone does not erase the signed-in identity.
