# ChatGPT browser-assisted checker: codebase audit

Audited 9 December 2026, Asia/Manila. Active permanent project: E:\ChatGPT Codex\DDHI-SmartPharmacy. Baseline 8953d499c04b322427d69b61992cf87d7a1f852e; existing client 0.11.1, API 0.9.1, Server Control 0.13.1. Source and verified release backed up under backups/before-browser-chatgpt-*; a checkpoint branch preserves the baseline. Other C: directories are chat/tool locations, not the project.

## Architecture and preserved workflows

.NET 10 WPF desktop; ASP.NET Core central HTTPS API; EF Core/PostgreSQL; background worker. Medicine master and approved clinical mappings are central. Source folders separate Contracts, Application, Infrastructure, Domain, Desktop, API, Worker and Tools. Existing inventory/receiving/dispensing/returns/barcode/report/audit/Cerebro file exchange remain separate. Existing nurse-station restrictions enforce a narrow API route allowlist. Opaque bearer tokens renew within a fixed eight-hour workstation session. Existing printing uses WPF FlowDocument and the Windows print/PDF dialog with output policy and audit checks.

DrugReferenceView hosts topic views and CustomInteractionView; MainWindow also exposes that checker directly to interaction-only roles. CustomInteractionEndpoints uses per-sign-in ownership for ephemeral checks. Existing research runs on the central server using its protected OpenAI API key. ClinicalResearchService supports other reference topics and must remain operational. Browser-assisted interaction analysis will not call that engine, substitute its answers, or merge its findings into an imported ChatGPT answer.

## Why previous sections appeared blank or incomplete

InteractionResearchService uses a structured clinical-report-v4 response with 24,000 output tokens and a five-minute overall job limit. InteractionEvidenceVerifier fetches at most twelve source bodies and supports forty concerns within a text budget; PDF-only/unavailable bodies and unmatched excerpts cannot become source-checked evidence. Source assertions and clinical fields are stripped when body/support checks fail. InteractionResearchCoverage keeps separate reference-only guidance, while InteractionResearchReportBuilder withholds its numeric, dose and alternative arrays. The desktop then displays deterministic missing-evidence statements in the seven-section shell. The primary causes are withholding/coverage and structured parsing/rendering, not a proven single token-setting defect. These controls must not be described as clinical validation.

The replacement renders the complete, user-imported ChatGPT answer without clinical rewriting. Deterministic completeness checks are structural only. They must reject incomplete/mismatched answers and preserve the original for re-import/recovery; they must not fabricate a missing section.

## Official access investigation

Reviewed the official OpenAI Terms of Use, ChatGPT/API billing distinction, and Apps SDK overview on 9 December 2026:

- https://openai.com/policies/terms-of-use/
- https://help.openai.com/en/articles/9039756-managing-billing-for-chatgpt-and-the-api-platform
- https://help.openai.com/en/articles/12515353-building-with-the-apps-sdk

The Apps SDK describes apps running inside ChatGPT. It is not evidence of an authorized outbound consumer-chat submission/extraction API for this WPF installation. No such authorization or configured direct bridge exists in the repository. ChatGPT authentication must not be treated as API access. Use the requested browser-assisted fallback: review/copy, open the official website, user submits/waits/copies, explicit import. No cookies, passwords, scraping, hidden automation, undocumented endpoints, or account sharing. Imported source attribution is user-attested, not cryptographic proof of ChatGPT origin. The app cannot observe browser generation/completion. No live consumer ChatGPT or clinical acceptance is inferred from software fixtures.

## Data, storage and output plan

Keep unsigned medicine-entry/context drafts private to the current sign-in. Use confirmed catalog identities where available, explicitly acknowledged unresolved names otherwise. Keep original dose/frequency wording and do not convert QID into Q6H. Protect any explicitly authorized saved analysis using server data-protection keys and dedicated append-only PostgreSQL records; do not put clinical text in SystemSettings, operation result caches or audit bodies. Save is opt-in and policy-controlled. Backups must preserve database, data-protection keys and required certificate recovery material. Rendering must use native controls, not executable HTML/XAML. Print/copy/PDF must observe existing workstation output permissions. Original answer, follow-ups, clinician notes and review attribution remain separate.

## Acceptance boundaries

The supplied request ends mid-sentence after its eighth final directive; all substantive sections 1–27 are available. Its three scenarios specify expected characteristics rather than complete original transcripts. Tests will exercise those input profiles plus labelled synthetic structural fixtures; they will not be presented as actual new ChatGPT clinical answers or hospital approval. Actual human-operated ChatGPT, OS PDF-save/physical-print and multidisciplinary clinical acceptance remain explicit deployment checks.


## Official desktop-link review

The documented desktop command https://learn.chatgpt.com/docs/reference/commands supports a composer-prefill deep link. It does not submit a prompt or return an answer. Clinical query URLs also introduce URL/history exposure and Windows length constraints. This release uses the reviewed clipboard handoff instead; no undocumented chatgpt.com query parameter is relied on. Official consumer terms https://openai.com/policies/terms-of-use/ restrict programmatic extraction, and API/consumer billing are separate (https://help.openai.com/en/articles/9039756-managing-billing-for-chatgpt-and-the-api-platform). No authorized outbound consumer-chat answer bridge was configured. No live consumer session was read, submitted or scraped during development.


## Superseding user decision, 9 December 2026

After this initial browser audit, the user explicitly chose automatic checking through the existing OpenAI API, requested no blank answers, retained the actual ChatGPT website as another choice, and requested a ChatGPT plugin. They answered that no approved gateway/tunnel exists and asked to prepare plugin/server setup first. The current build therefore adds an automatic full-narrative Responses route, retains the manual website workflow, and implements a disabled-by-default scoped MCP bridge. Earlier API-disabled statements above describe the initial audited/requested browser design and the still-disabled legacy fragment route; they do not describe the new automatic narrative route. See AUTOMATIC_INTERACTION_GUIDE.md and CHATGPT_PLUGIN_SETUP.md for current behaviour and actual acceptance limits.
