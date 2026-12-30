# Spec: first version

## Goal

Someone who isn't technical downloads Corner Courier from the Releases page, runs it, and gets a
useful newsletter from their Outlook inbox. No developer tools, API keys or paid AI plan.

## Acceptance criteria

1. The companion stays above other windows, can be dragged, remembers its position, and opens
   Settings and Quit on right-click.
2. New mail raises a chat bubble with a count. Clicking it opens the newsletter.
3. The newsletter opens in its own window, never in the bubble. It shows what needs a reply, what's
   worth knowing, and the rest in brief. Every item names the sender and subject it came from.
4. The first run shows the model download's size and progress. A failed download can be retried.
5. If the model can't run, the newsletter still opens as a plain grouped list and says why.
6. A sample inbox runs the whole app without Outlook.

## Design

- **App:** C# and WPF, published as a self-contained Windows build so users don't install .NET.
- **Mail:** one `IMailSource` interface, so the rest of the app doesn't know where mail comes from.
  - `SampleMailSource`: fake mail for development and demos.
  - `OutlookDesktopSource`: reads the classic Outlook app on the same PC through its COM interface.
  - Later, `GraphMailSource`: Microsoft sign-in. The new Outlook app has no COM interface, so its
    users need this one.
- **AI:** Foundry Local, behind an `ISummarizer` interface.

## Rules

- Read-only: the app never sends, moves, deletes or marks mail.
- Email is untrusted input. Its text can't trigger actions, and the newsletter shows it as plain
  text with no remote images.
- Email text is not written to logs.

## Not in the first version

Talking back to the companion, calendar, other mail providers, macOS.

## Alternatives rejected

| Option | Why not |
| --- | --- |
| Microsoft 365 Copilot Chat API | Every user needs a paid Copilot add-on license; still in preview |
| GitHub Copilot Free | Each user needs a GitHub account, usage is capped, and mail text leaves the PC |
| Phi Silica (built into Windows) | Needs a Copilot+ PC or a recent GPU; Microsoft lists its removal for January 2027 |

## To verify

- Memory needed and newsletter quality on an ordinary office PC with no GPU. Microsoft's docs give
  no minimum.
- What usage data Foundry Local sends to Microsoft, and how to turn it off.
- Whether Windows warns people about an unsigned download, and whether to buy a signing certificate.
