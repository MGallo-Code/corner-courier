# Spec: first version

## Goal

Someone who already asks Microsoft 365 Copilot for a regular brief gets it as a morning newsletter,
opened from a companion in the corner of the screen. They download it from the Releases page and run
it. No developer tools, API keys or extra AI plan.

## How a brief gets in

Both ways feed the same newsletter window.

1. **Copy (works with no setup at work).** "Get my brief" copies the saved prompt and opens Copilot in
   the default browser. The user pastes, sends, and presses Copilot's own Copy button. "Open copied
   brief" then shows it.
2. **Folder (hands-free).** The app watches a folder the user picks, such as one synced by OneDrive,
   and announces each new brief saved there. Something on the Microsoft side has to save the file, for
   example a Copilot Studio or Power Automate flow, if the user's workplace allows it.

## Acceptance criteria

1. The companion stays above other windows, can be dragged, remembers its position, and opens
   Settings and Quit on right-click.
2. A chat bubble appears at the reminder time the user sets, and when a new brief lands in the folder.
3. The newsletter opens in its own window, never in the bubble. It groups items under the brief's red,
   yellow and green headings and keeps its summary table, source names and links.
4. Notes and caveats in the brief, such as a mailbox Copilot couldn't read, show at the top.
5. Text that doesn't match the expected layout still opens, shown in full. Nothing is dropped.
6. Past briefs can be reopened by date.
7. A sample brief, with made-up companies, runs the whole app without Copilot.

## Design

- C# and WPF on .NET 10, published as a self-contained Windows build so users don't install .NET.
- `IBriefSource` with clipboard, folder and sample versions; one parser; one newsletter window.

## Rules

- No sign-in, no mailbox access, no scripting of the Copilot page, and no network requests.
- The clipboard is read only when the user presses "Open copied brief", never watched.
- A brief is untrusted text. It is shown as text, and links open only when clicked.
- Briefs stay on the user's PC and are not written to logs.

## Not in the first version

Talking back to the companion, its own AI, reading Outlook, macOS.

## Alternatives rejected

| Option | Why not |
| --- | --- |
| Microsoft 365 Copilot Chat API | In preview, and likely needs the workplace's IT admin to approve the app |
| Copilot page embedded in the app | Puts a work sign-in inside an unknown app; page changes would break it |
| Own AI on the PC (Foundry Local) | Repeats work Copilot already does, without its access to work data |

## To verify

- What Copilot's Copy button puts on the clipboard: headings, table and source links.
- Whether the workplace allows an unsigned app, and a flow that saves briefs to OneDrive.
