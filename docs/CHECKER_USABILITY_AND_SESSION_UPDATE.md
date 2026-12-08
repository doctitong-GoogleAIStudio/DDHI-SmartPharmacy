# Interaction checker and workstation session update

Client 0.11.1; API 0.9.1; Server Control and server installer 0.13.1.

## Medicine entry

Type a generic or brand name in Add Medicines. Hospital suggestions appear after a short pause while the name field stays enabled. A later keystroke cancels the older lookup; stale results cannot replace current suggestions. Search external (NLM) remains available, and Use unlisted name accepts medicines outside the catalog with explicit identity review.

## One-click checking

Confirm two or more medicine identities, then click Check interactions once. The banner shows checking, research and evidence-review progress. Background name searches cannot block that click. When Include AI research is selected and the server has research enabled with its existing key, the same click checks hospital rules, starts the AI research, waits for completion, and displays the combined report. Do not repeatedly click while research runs. Cancel research is available during a working job; the overall server deadline remains five minutes. Network/provider errors are reported explicitly; they do not mean no interaction exists.

## Readable research

Results use a concise ChatGPT-style medical synthesis with a summary and the seven clinical headings, supported quantitative figures, management tables and conditional alternatives where evidence supports them. Source and study details are collapsed. Research includes professional medical references, specialist interaction resources and peer-reviewed journals, alongside prescribing information and public health sources. Accessible sources are checked separately; inaccessible or unverified claims remain labelled AI reference only. A source allowlist still protects server-side document retrieval; blogs, forums, arbitrary private URLs, proprietary database scraping and paywall bypasses are not enabled. No claim of comprehensive coverage is made.

The existing OpenAI API integration powers this feature; a ChatGPT subscription or browser chat is not the application backend. Results may differ from a ChatGPT conversation, and API charges still apply. The supplied screenshot is a presentation example, not a clinical publication. Numeric observations and dose guidance must be supported by evidence; missing values are not invented. Only public medicine identities/evidence are sent; optional patient context and entered doses remain local. Research never changes a prescription, dispensing decision or inventory automatically.

## Workstation sign-in

Update both the server and clients, then sign out and sign in once. New logins have an eight-hour maximum workstation session. The client renews its short-lived access token before expiry, including during heartbeat/checker polling, without asking for a password. The fixed shift deadline and original sign-in ownership survive renewal, so reports remain available to their owner. Refresh credentials stay in memory and are cleared on sign-out. Existing pre-update sessions keep their original expiry and require a new sign-in.

Manual sign-out, account lock/deletion, security stamp/password changes, role changes and the eight-hour deadline still require a new sign-in. A temporary network failure does not itself clear the signed-in identity; server operations remain unavailable until connection returns. This change does not reconnect an offline workstation or remove hospital access controls.

## Deployment

Back up the separate server using the established server backup process, install server 0.13.1 and client 0.11.1, restart the server processes, and sign in again. The existing database/accounts and protected research-key configuration are reused. No relational schema migration is introduced by this patch. Clean separate-server and live AI acceptance must be performed on the actual deployment; local synthetic tests do not establish clinical approval.
