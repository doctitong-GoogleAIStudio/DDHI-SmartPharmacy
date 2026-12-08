# Seven-section clinical reports — deployment and clinical review

Release components: client 0.11.1; API 0.9.1; Server Control/server installer 0.13.1. PostgreSQL remains 17.12. This is a hospital evaluation release.

## Staff workflow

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

## Medicine CSV

Use exactly these headers, with 1–30 rows:

`Name,Strength,Dose,Unit,Frequency,Route,Duration,Indication`

Only Name is required. Quote comma-containing fields. Unknown columns (including patient identifiers) are rejected. Imported dose text is per administration; it is never inferred to be a total daily dose. File size is limited to 64 KB. Confirm every imported medicine. Audit stores count and SHA-256 only, without filename or medicine-list body. Live Cerebro import remains disabled until an approved interface exists.

## Clinical evidence package — independent review required

`Database/clinical-evidence/ddhi-official-label-review-2026-12-08.json` is **unapproved review material**, never automatically imported, seeded or published. It contains original factual synopses of 19 specific versioned official labels: ten requested pair scenarios, five explicit cumulative patterns and conditional alternatives. It is a limited reference package, not a comprehensive licensed interaction service.

The supplied source manifest records SPL identifiers, effective dates, versions, verification date and source-document SHA-256. The generation script verifies the downloaded public source hashes before producing the package. Full downloaded label bodies remain outside the release. Source verification is engineering/content traceability, not independent hospital clinical approval. Proposed DDHI severity categories must be reviewed independently; they are not claimed to be FDA-assigned categories.

A pharmacist with clinical-content administration permission should inspect the JSON, source sections and appropriateness for hospital practice, confirm rights, then use **Drug Reference → Database Administration** to preview/import as a draft. A different authorized reviewer must approve publication through the existing workflow. LastReviewed and ReviewDue are provisional content-review dates, not evidence of that person's approval. If this starter package would replace an existing broader clinical publication, merge and review the content first; importing a standalone replacement loses the prior package's coverage. Never publish simply to remove an UNKNOWN banner.

Generic reference entities have no established marketed strength, brand, registration or barcode. The package has no Product records or stock mappings. Its ten limited monographs contain identification, an interaction synopsis and precautions only; other topics remain UNKNOWN. No marketed product is invented. Existing reviewed mappings remain required for fully verified inventory identity. A name-only inventory match is explicitly unverified and does not approve a substitution. Inventory snapshots subtract active reservations and exclude expired, recalled, quarantined and inactive stock; quantities can change after the snapshot.

Only explicitly published cumulative participant patterns run locally. Current review material covers QT prolongation, bleeding, serotonin syndrome, sedation/respiratory depression and nephrotoxicity. Other domains remain insufficient unless additional reviewed rules are published. Numerical effects from different inhibitors are never summed. Unknown coverage is not a negative finding.

## Installation, backup and rollback

1. On the **separate hospital server**, take an authenticated encrypted backup using the existing server tools. Preserve its password/key through the hospital's approved process and test a restore on an isolated machine. The development backup in this project's backups folder is not a backup of the hospital server.
2. Record installed versions, current clinical publication, pairing identity, protected configuration and custom server paths. Stop the DDHI API/worker using Server Control. Install the new server package as Administrator, preserving ProgramData configuration, database and pairing identity. No API key is included or replaced in this release. PostgreSQL credentials are never distributed in the client.
3. Start and verify server/database health. Install client 0.11.1 on the workstations, retaining their paired server identity. Check with an authorized restricted clinical interaction account that only the checker is accessible; printing remains a separate policy.
4. No relational database migration is introduced by this report upgrade. Existing immutable clinical-package JSON stores the optional structured report fields. Old packages remain accepted by the new version.
5. For rollback, stop services and restore the previous application binaries/installers. **Before downgrading**, republish the previous clinical package that contains no new Report/CumulativeRules/extended source properties, or restore the verified pre-upgrade database. Old binaries reject new unknown package fields. A database restore discards post-backup changes and requires explicit hospital approval. Preserve all later activity and follow the hospital recovery plan. Do not overwrite ProgramData or delete database accounts.
6. Confirm HTTPS/pairing and sign-in after upgrade/rollback. No firewall, hostname, certificate or password reset is required merely for this report feature. Existing LAN security continues unchanged.

## Validation and limits

The engineering suite tests all pair counts through 30 ingredients, combination expansion, seven-section ordering, numeric provenance/units, stale/conditional withholding, full-list alternatives, private ownership, role restrictions, metadata-only import/export audit and narrow stock calculation. Factual example regressions compare the review package with checked official-label passages. Synthetic UI and document checks do not constitute real-patient clinical validation. Dedicated clean-server installation, multidisciplinary hospital acceptance and the new live provider protocol acceptance are pending.

No new paid provider or library is added. Existing OpenAI research settings and API/web-search charges apply; richer structured responses can consume more tokens. Per-server request limits and five-minute job deadlines remain. Without internet, the running central server can use its hospital-published local rules; absence of an approved package remains UNKNOWN. It cannot supply exhaustive MIMS/Lexicomp/Micromedex coverage from an API key alone.

## Glossary additions

- **Candidate pair:** One unique unordered pair of distinct identified ingredients; checking it does not imply a rule exists.
- **Cumulative risk:** A source-supported concern involving a specified group of medicines; not the arithmetic sum of pair risks.
- **Magnitude:** A numerical observation with units, comparator and study context, such as AUC or serum concentration.
- **Cmax:** Observed peak concentration in the specified study.
- **AUC:** Area under a concentration-time curve; a measure of exposure, not a probability of harm.
- **Evidence confidence:** Source support and review status, separate from the seriousness of a possible effect.
- **Conditional alternative:** A possible treatment option requiring indication and complete-list review plus clinical authorization.
- **Unknown coverage:** Evidence or identity insufficient to assess; never equivalent to no interaction.
