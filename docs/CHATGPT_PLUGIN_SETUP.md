# DDHI ChatGPT plugin: server connection setup

Prepared 9 December 2026. Plugin 0.1.0; client 0.12.0; API 0.10.0; Server Control 0.14.0. Private evaluation use. No public plugin submission or external activation has occurred.

## What is ready

The matching server implements a restricted MCP endpoint at /chatgpt/mcp. The prepared ZIP contains the hospital logo and a usable seven-topic research skill. It has no invented server address or credentials. Without a connected bridge, the skill can assess medicines supplied directly in ChatGPT but cannot retrieve or save DDHI profiles. Automatic checking through the server OpenAI API remains the default DDHI workflow; the manual ChatGPT website option is retained.

## IT network step — still required

Supply an approved HTTPS gateway or supported secure MCP tunnel reachable by the ChatGPT host. Forward ONLY the MCP endpoint to the DDHI server using a trusted TLS connection. A private 192.168.x.x address, localhost, a normal website URL or the project's GitHub address is not a cloud-reachable MCP endpoint. Do not open PostgreSQL, expose the full pharmacy API, disable TLS validation, or forward a workstation directly to the internet. Gateway/certificate/tunnel provisioning remains an IT task; no hostname or certificate was fabricated by this build.

The gateway must preserve Authorization and MCP-Protocol-Version headers and reject arbitrary browser origins. The DDHI endpoint itself rejects Origin-bearing browser requests, requires a private scoped bearer key on all requests and exposes only three tools. GET without a key returns 401 with X-DDHI-MCP-Version: 1. Authenticated GET/DELETE return 405; POST supports stateless JSON-RPC responses and initialized notifications, MCP 2025-06-18/2025-03-26. No SSE subscription or anonymous clinical tools are exposed.

## Prepare and install the connected private package

1. Install the matching server and apply database updates using Server Control as Administrator under the original setup account. Check health, existing accounts and stock first.
2. In a standard System Administrator client, open Drug Reference > Drug Interaction Checker > Report, history and administration > Checker Administration. Enable authenticated ChatGPT plugin exchange only after hospital approval of the account/privacy/network arrangement. This setting is off by default.
3. On the development/IT computer run scripts/Build-ChatGPTPlugin.ps1 with -McpUrl and the REAL approved endpoint ending in /mcp. The script requires a valid trusted certificate, confirms the DDHI unauthenticated response header and creates a timestamped Connected ZIP in release/Plugins. It does not install anything, add a public listing, or package a secret.
4. Install the connected ZIP through the host's supported private plugin flow. If the host does not support the package's bearer API-key authentication, stop and use a supported authenticated MCP connection instead; do not switch authentication to none. Confirm tool discovery in ChatGPT before claiming connection success. A file upload alone does not deploy or authenticate a server.

## Clinician: share one request and receive the answer without copying it

1. Sign in to DDHI using your individual authorized account. Enter medicines, review names/doses/schedules, add only necessary non-identifying context and Confirm Medication Profile.
2. Open Report, history and administration > Prepare ChatGPT plugin connection. Authorize sharing THIS profile. DDHI issues a random scoped key and lets you copy it to the approved plugin authentication form. Never paste it into a ChatGPT conversation, email it or share it with staff. It is not a PostgreSQL password or the OpenAI API key.
3. The key can list/read only this explicitly shared analysis and return a clinical answer to it. It expires at the original DDHI shift deadline, on server restart, after account access/security changes or after Revoke plugin connections. If issued from the normal workstation audit session, ending that session also invalidates its use. New analyses need their own explicit sharing/key. No inventory, dispensing, staff-management or database tools exist.
4. In ChatGPT, invoke DDHI Drug Interaction. Ask it to assess the shared request and return the COMPLETE answer to DDHI. Confirm the write tool when the host requests it. The plugin reads the exact profile, generates the visible seven-topic response and submits its full text through submit_interaction_answer. It must not silently shorten the answer into a summary.
5. In DDHI choose Wait for plugin answer. The server-submitted answer appears inside the application without copying the answer. You can cancel waiting and wait again. Structural validation flags missing content/profile mismatch; incomplete text is retained for correction, not finalized. Clinical review, notes, private opt-in history and output permissions still apply.
6. Revoke plugin connections when finished. If a key was copied to the clipboard, handle/clear the clipboard according to hospital policy; DDHI does not silently monitor clipboard content.

## Verify before using with clinical information

Use fictional medicines and non-identifying fixtures first. Check initialize, the exact three-tool list, wrong-key and wrong-profile rejection, origin rejection, successful full-answer preservation, workstation retrieval, expiry/revocation and disabled-plugin rejection. Verify that the actual ChatGPT host can reach the approved gateway and use its authentication form. Automated local protocol tests are not evidence that the separate hospital gateway or ChatGPT account is connected. No actual consumer-session acceptance has been completed here.

Returned text is labelled ChatGPT plugin submission. An authenticated tool call does not independently prove that submitted text exactly equals every visible word of a browser conversation, nor does structural completeness prove clinical accuracy. Qualified review of recommendations and cited prescribing information remains required. The plugin cannot approve drug substitutions, clinical publications or stock movements.
