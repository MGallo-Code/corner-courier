# Corner Courier

A small Windows 11 companion that sits in the corner of your screen and turns the news brief you
already get from Microsoft 365 Copilot into a readable morning newsletter.

**Status:** early test version, on the [Releases page](https://github.com/MGallo-Code/corner-courier/releases).
It has not been tried on the real Copilot website yet.

## What it does

- **Companion:** a small character that stays on top of other windows. Drag it anywhere; right-click
  for settings.
- **Notifications:** your brief arrives on its own at the time you pick, and a chat bubble says so.
- **Newsletter:** a full window that lays the brief out by priority, with past briefs to look back on.

Copilot does the research and writing. Corner Courier opens the Copilot website in its own window, sends
the request you saved and reads the answer. You sign in on Microsoft's own page; the app never sees your
password. Briefs stay on your PC. On a work computer, check that your workplace allows this first.

Not affiliated with Microsoft. If the Copilot website changes, fetching briefs may stop working until an
update.

## Build

```powershell
./tools/publish.ps1
```

The app lands in `artifacts/`. Run it with `--sample` to see a made-up brief without Copilot.

Design and scope: [docs/spec.md](docs/spec.md)
