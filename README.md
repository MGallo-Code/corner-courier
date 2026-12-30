# Corner Courier

A small Windows 11 app that takes the morning brief you already get from Microsoft 365 Copilot and
lays it out as a readable newsletter, opened from a companion in the corner of your screen.

**Status:** early test version, on the [Releases page](https://github.com/MGallo-Code/corner-courier/releases).
Not affiliated with Microsoft.

## For IT / reviewers

Corner Courier is a desktop reader for a brief that **Microsoft 365 Copilot** produces. It adds no AI
of its own and holds no credentials. One screenful of what it does and does not do:

**What it does**

- Opens the Microsoft 365 Copilot website (`m365.cloud.microsoft` by default) in an embedded
  Microsoft Edge WebView2 window, signed in as the current user through Windows' own account broker.
- Types one saved text prompt into that page and reads back the response text.
- Saves each response as a Markdown file on the local PC and displays it.
- Optionally watches one user-chosen folder (e.g. a OneDrive folder) for brief files placed there by
  something else.

**What it does not do**

- No mailbox, calendar or file access. It never reads Outlook or the user's documents.
- No password handling. Sign-in happens on Microsoft's own pages inside WebView2; the app never sees
  or stores credentials.
- No servers, accounts, API keys or telemetry of its own. The only site it drives is the Copilot
  address above. It makes no other network calls. (The WebView2 runtime is Microsoft's; its own
  diagnostics are governed by your existing Edge/WebView2 policies.)
- No admin rights. It installs nothing and runs per-user.
- It types into and reads from **only** the Copilot host, never a sign-in page or any other site.

**What it touches on the PC**

| Item | Detail |
| --- | --- |
| Install | None. A single `CornerCourier.exe`, run from wherever the user puts it. |
| Data | `%LOCALAPPDATA%\CornerCourier` — saved settings, past briefs, and the WebView2 browser profile. |
| Registry | One optional value, `HKCU\...\CurrentVersion\Run\CornerCourier`, for "open at startup". Off removes it. Per-user only. |
| Network | The Copilot address only. |
| Signing | Not code-signed yet, so SmartScreen and app-control policies will flag it. |

**Review the source:** it's a small C# / WPF app. The network and data behavior above lives in
[`CopilotRunner.cs`](src/CornerCourier/CopilotRunner.cs), [`App.xaml.cs`](src/CornerCourier/App.xaml.cs)
and [`Store.cs`](src/CornerCourier/Store.cs). Build it yourself with the steps below to get the exact
binary.

## For the user

- **Companion:** a small bird that stays on top of other windows. Drag it anywhere; right-click for
  settings. Click it to open the newsletter.
- **Morning brief:** at the time you pick, it fetches your brief on its own and a chat bubble says
  it's ready. If Copilot needs you to sign in, the bubble tells you, and you sign in on Microsoft's
  page.
- **Newsletter window:** your brief laid out by red, yellow and green priority, with past briefs on
  the left.

On a work computer, check with your workplace before running it. It operates Copilot through your
account, and many workplaces only allow approved apps to run. If it's blocked, ask IT rather than
working around it.

## Build it yourself

With the [.NET SDK](https://dotnet.microsoft.com/download) installed:

```powershell
./tools/publish.ps1
```

The self-contained app lands in `artifacts/`. Run it with `--sample` to see a made-up brief without
Copilot.

Design and scope: [docs/spec.md](docs/spec.md)

## Caveat

Corner Courier reads the brief off the Copilot web page. If Microsoft changes that page, fetching may
stop working until the app is updated.
