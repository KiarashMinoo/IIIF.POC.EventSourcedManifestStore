# CLAUDE.md

Project instructions for Claude Code working in this repository (`IIIF.POC.EventSourcedManifestStore`). See
[`README.md`](README.md) for what the app does and how to run it.

## CI and tests

- **Don't check GitHub Actions/CI after a push.** Don't watch, poll or wait for workflow runs or PR
  checks. If something fails, Ahmad will send the error; act on it then.
- **Test only what the change touches.** Run the tests for the part you changed and the parts it
  affects, not the full suite, unless Ahmad asks for it.

This repository has no test project yet. Until it does, check a change with
`dotnet build -c Release` and by exercising the affected pages.
