# DDHI ChatGPT plugin — prepared package

This package contains a usable report-format skill and hospital branding. The authenticated DDHI MCP server is implemented in the matching server build at /chatgpt/mcp, but this prepared archive intentionally contains no unverified remote URL or credentials. Connection to DDHI is NOT activated.

IT must supply an approved HTTPS gateway or secure tunnel and verify its certificate/network path. Then run scripts/Build-ChatGPTPlugin.ps1 with that endpoint to produce the connected plugin archive. See docs/CHATGPT_PLUGIN_SETUP.md in the main project. The connected package adds portable mcp.json with bearer API-key authentication; it never contains the actual connection key. The host must support the declared authentication and a private MCP connection.

Do not install an unverified remote endpoint or expose PostgreSQL, the full pharmacy API, or a workstation directly to the internet. No public plugin listing, account installation or ChatGPT connection has been performed by creating this package.
