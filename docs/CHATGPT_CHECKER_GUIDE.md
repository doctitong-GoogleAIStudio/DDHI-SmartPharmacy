# Optional ChatGPT website workflow

Client 0.12.0 | API 0.10.0 | Server Control 0.14.0 | 9 December 2026

This is the optional manual website choice. The default automatic API choice is documented in AUTOMATIC_INTERACTION_GUIDE.md. A connected plugin can avoid copying the website answer; see CHATGPT_PLUGIN_SETUP.md.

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
