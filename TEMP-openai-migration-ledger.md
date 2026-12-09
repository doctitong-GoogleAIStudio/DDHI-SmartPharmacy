# Automatic DDHI interaction reports — approved implementation

9 December 2026. User explicitly approved automatic checking using the existing OpenAI API, complete answers in the three sample formats, no blank sections and no answer copying. Existing protected server credential/model are reused. No new key or credential write. Local development credential not found; actual separate server configuration is retained, not read or modified here.

## Single approved stage

Implement full narrative Responses API generation, automatic in-app result retrieval, complete seven-topic report, explanatory uncertainty, source links, visible failure/retry and bounded automatic completeness repair. Preserve profile confirmation, privacy authorization, roles/nurse-station restriction, clinical review/output policy, private opt-in encrypted history, existing source/original preservation, inventory safety boundaries, and session renewal. No consumer website automation. No API-generated content is automatically published into dispensing safety rules. All approved work proceeds through tests/build/packaging.

## Capability audit

- Model selection: preserve existing configured gpt model (default from existing research settings). No model-tier migration.
- Instruction files: existing AGENTS.md unchanged.
- Responses API: retain direct HTTPS HttpClient boundary; no SDK/provider change.
- Streaming/WebSocket: not needed for finalized clinical output; use short authenticated job polling and visible progress. Never present an interrupted partial answer as a completed assessment.
- Privacy/ZDR/residency: store:false, existing endpoint/region, no retained provider conversation. This is not a Zero Data Retention guarantee. Explicit clinical-context consent, identifiers omitted; configured hospital project retention remains hospital responsibility. No regional assumption or credential transfer.
- Tiers: retain default standard; no priority/flex/batch/reserved change.
- Caching: reusable instruction prefix; no extended-retention opt-in. Existing model varies; no unsupported newer-model cache controls or cross-patient response caching. No model-to-model cache diagnostic IDs retained.
- State/instruction persistence: DDHI-owned private session; each request carries its full confirmed profile and instructions. Follow-up includes only the current session originals. No previous_response_id or provider conversation storage.
- Reasoning/verbosity: retain the configured model default reasoning (no new reasoning override) and comprehensive user-requested readable output. Capability options limited to known supported configured models; reject unsupported models clearly. No hidden reasoning displayed or fabricated replay.
- Output tokens: explicit 32768 ceiling; incomplete status detected, one bounded structural repair request, no unbounded paid retries.
- Phases: render only final completed assistant message text, not commentary/tool fragments.
- Compaction: not needed; bounded full current context, explicit size errors, no silent clinical-summary substitution.
- Structured outputs: replace narrow clinical JSON fields with complete Markdown narrative. Separate local structural checks do not claim factual verification.
- Tools/tool choice: hosted web_search without restrictive domain filter; prefer reliable clinical sources, no commercial bulk scraping. Citations visible/clickable; no source-body whitelist stripping.
- Tool search/additional tools, parallel tools, programmatic calling, model-aligned shell/patch tools: not relevant; no local tools or side effects exposed to model.
- Usage: preserve provider model/id/token/cache usage metadata separately from report text.

## Documentation reviewed

https://developers.openai.com/api/docs/guides/text
https://developers.openai.com/api/docs/guides/tools-web-search
https://developers.openai.com/api/docs/guides/your-data

## Validation

Pending: mocked transport/completeness/error/privacy tests; integration ownership/roles/cancellation; native UI/print and manual review; full regression/build/package verification. Live actual-server API verification depends on the existing separate-server key; no live success claimed from mocked fixtures.


## Scope additions confirmed during implementation

User requested the actual ChatGPT website remain another choice, then requested a ChatGPT plugin. User explicitly answered: no approved gateway/tunnel yet, prepare plugin and server setup first. Implemented authenticated restricted MCP request/answer exchange, native scoped-key sharing/revocation/waiting, default-off policy, a usable skill package, and a verified-endpoint export script. No external endpoint invented, no public gateway/credentials configured, no private plugin account installation or ChatGPT connection claimed. The user's latest steering prioritized continuing this second website choice; automatic in-app remains available as the first choice.


## Verified implementation result

262 unit checks, 118 integration checks, 21 restored-database checks, 112 native server/client checks and 8 client-session checks passed (521 current checks). Published Production HTTPS/runtime-role original preservation, encrypted history roundtrip, explicit API processing consent, MCP authentication, role restrictions, audit chain and worker startup passed on isolated QA data. Current dependency audit succeeded with no reported vulnerable packages. Source credential-pattern check passed. Native display and both paginated print pages were visually reviewed; all 51 complete-manual and 28 drug-reference PDF pages were rendered and reviewed. Technical binding markers are retained in originals/identity review while the clinical display stays direct.

The prepared private skill-only ChatGPT plugin v0.1.0 was created in the user's personal scope and its uploaded skill/branding were verified. It is not claimed installed or connected to DDHI. No verified gateway exists; no external MCP endpoint, ChatGPT tool roundtrip, live hospital API call, clinical acceptance, physical printer or Windows PDF save acceptance is claimed. Installers compiled; final extraction/payload and ZIP verification are recorded separately in release/Tests and Checksums after completion.

Installer extraction/payload comparisons passed for both current installers, including supplemental server files. No actual clean-machine install, registry/service deployment or uninstall acceptance is inferred.
