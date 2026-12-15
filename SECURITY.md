# Security Policy

## Privacy Guarantee

BunBot is an offline-first desktop application:
- No telemetry, crash reporting, or analytics are collected.
- All conversations, settings, and downloaded GGUF models stay locally in `%APPDATA%\BunBot\`.
- Network connections are made **only** when explicitly fetching the model catalog, downloading a selected model, or checking/downloading application updates over HTTPS.

## Reporting a Vulnerability

If you discover a security vulnerability in BunBot (such as unsafe deserialization, path traversal during import/download, or update verification issues):

1. **Do not** open a public GitHub issue with exploit details.
2. Open a private GitHub Security Advisory under **Security → Advisories → Report a vulnerability** on `OussamaSpring/BunBot` (or contact the maintainer privately).
3. Include steps to reproduce, affected version, and potential impact. We will investigate and respond promptly.
