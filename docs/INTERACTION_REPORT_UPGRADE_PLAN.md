# Interaction checker upgrade audit and implementation plan

8 December 2026. Baseline: e08e177. Permanent workspace: E:\ChatGPT Codex\DDHI-SmartPharmacy.

## Audit findings

The existing application already has a dedicated ASP.NET Core/PostgreSQL server, Windows WPF workstations, 2-30 confirmed medicine entries, NLM identity lookup, barcode-aware catalog search, combination ingredient expansion, nurse-station endpoint restrictions, private 30-minute results, owner-bound cancellation, source-body/excerpt verification, a second AI evidence-support review, and governed clinical import/review/approval/publication. ClinicalRuleRecord.RuleJson and immutable ClinicalContentVersion.PayloadJson retain complete versioned JSON. Existing dispensing safety assessments remain separate from custom checks.

The workstation currently renders Concern / Review / Monitor. Missing features include the seven mandatory report sections, structured numerical observations and source citations, dosage and alternative tables, cumulative rules, approved alternative inventory snapshots/reassessment, filters, and comprehensive report exports. Current custom coverage is primarily AI pair coverage and must distinguish local evaluated rules, unknowns and source-checked but unapproved research. A 30-ingredient list requires 435 explicit pair statuses; unknown pairs belong in a collapsed table. Patient dose/context currently stays local and must continue to do so.

## Accepted implementation direction

1. Preserve source, prior release and authenticated encrypted development database backups. The separate hospital database cannot be backed up from this computer; retain the deployed server backup and pre-migration workflow.
2. Extend the versioned clinical JSON model compatibly with optional structured report data, numeric observations with exact units/context/source anchors, cited dose guidance and conditional alternatives, plus explicit multidrug participant rules. Retain independent clinical approval. No automatic production clinical seeding.
3. Generate reports on the server from private check snapshots. Match every ingredient pair, account for combination products, and evaluate only supported cumulative rules. Never equate incomplete coverage with safety. Include database dates, evidence confidence and approval status separately.
4. Return only alternative-specific inventory fields to checker-only accounts. Subtract active reservations and exclude expired, recalled, quarantined and inactive stock. Reassess each proposed replacement against all remaining medicines; inventory does not authorize substitution.
5. Reuse the current WPF checker. Provide readable seven-section expandable reports, charts only for traceable numeric data, optional reference footers, filterable summaries, copy/print/PDF under existing workstation policy, and optional medication details. Preserve existing API configuration; introduce no new paid service.
6. Add source-checked official-label review material and scenario validation records without presenting it as a hospital-approved or comprehensive commercial database. Obtain qualified clinical review before publication/deployment. Never hardcode medicine combinations into report rendering.
7. Run unit, PostgreSQL integration, restored-backup, server-manager/session, published HTTPS and installer extraction checks. Review actual WPF components and updated manuals. Rebuild and verify required E: release artifacts; retain backup/rollback instructions and explicit coverage/cost limits.

## Boundaries

No autonomous prescription/dose/substitution/stock changes. No patient identifiers or optional patient context sent to external AI. No commercial dataset scraping or new subscriptions. Offline means the workstation can use the central hospital server without internet; it does not authorize disconnected pharmacy dispensing. Live Cerebro remains disabled until authorized vendor integration is available. Existing encrypted server keys are retained; no new key is created or written by this update.
