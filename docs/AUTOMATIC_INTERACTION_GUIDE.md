# Automatic interaction reports and website choices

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
