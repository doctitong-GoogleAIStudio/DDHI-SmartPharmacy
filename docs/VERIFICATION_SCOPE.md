# Verification scope for the clinical report release

The current release is client 0.11.0 / API 0.9.0 / Server Control and server installer 0.13.0. Its source is on the feature/seven-section-clinical-reports branch until explicitly merged.

Current release gates are consolidated in scripts/Package.py and scripts/Record-InteractionReportVerification.py. They require all current automated test suites to pass, current published HTTPS/runtime and role checks, authenticated backup/restore, structured WPF report/document review, final manual review, source provenance and exact installer payload comparisons. Current evidence binds published binary, manual and clinical-package hashes. The release manifest records its actual test counts and remaining limits.

Earlier JSON evidence remains in Tests with its original hashes and original scope. Those receipts cover older UI components, earlier provider protocol versions and prior engineering exercises. They are historical material, not a claim that the new provider protocol ran live or that old binaries equal the current binaries. They are not rebound to a new hash merely because the code compiled.

The live OpenAI transport verification from the earlier protocol remains historical. The new clinical-report-v3 request/response and source-support schema is covered by deterministic contract/source/body tests; a live-v3 request using the hospital's existing protected server configuration remains pending. No new key was created or printed and no paid request is assumed to have run.

Official-label regression tests and source-document checks are not independent clinical acceptance. The supplied limited package is UNAPPROVED, never automatically seeded or published; independent pharmacist review, rights confirmation and authorization remain required. Publishing a fixture in an isolated QA database tests software approval controls only. It does not approve the content for the hospital or change the separate deployed server.

Clean-server install/upgrade/uninstall, physical scanners, multidisciplinary clinical acceptance and real deployment remain hospital operator acceptance tasks. Installer extraction/hash verification does not claim they occurred.
