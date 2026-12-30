# Spec: first version

## Goal

Someone who already asks Microsoft 365 Copilot for a regular brief gets it as a morning newsletter,
opened from a companion in the corner of the screen. They download it from the Releases page and run
it. No developer tools, API keys or extra AI plan.

## How a brief gets in

Both ways feed the same newsletter window.

1. **Copilot website (hands-free).** At the set time the app opens Copilot in its own off-screen browser
   window, sends the saved prompt and reads the answer. The window appears only when the user has to
   sign in.
2. **Folder.** The app watches a folder the user picks, such as one synced by OneDrive,
   and announces each new brief saved there. Something on the Microsoft side has to save the file, for
   example a Copilot Studio or Power Automate flow, if the user's workplace allows it.

## Acceptance criteria

1. The companion stays above other windows, can be dragged, remembers its position, and opens
   Settings and Quit on right-click.
2. A brief is fetched at the time the user sets, and a chat bubble says when it is ready.
3. The newsletter opens in its own window, never in the bubble. It groups items under the brief's red,
   yellow and green headings and keeps its summary table, source names and links.
4. Notes and caveats in the brief, such as a mailbox Copilot couldn't read, show at the top.
5. Text that doesn't match the expected layout still opens, shown in full. Nothing is dropped.
6. Past briefs can be reopened by date.
7. A sample brief, with made-up companies, runs the whole app without Copilot.

## Design

- C# and WPF, published as a self-contained Windows build so users don't install .NET.
- `CopilotRunner` finds the message box and answer by role and page order, not by class names.
- `Brief` turns the text into the newsletter page; `Store` keeps settings and past briefs.

## Rules

- The app types into and reads only the Copilot site, never a sign-in page.
- It sends only the saved prompt, and makes no other network requests.
- A brief is untrusted text. It is shown as text, and links open only when clicked.
- Briefs stay on the user's PC and are not written to logs.

## Not in the first version

Talking back to the companion, its own AI, reading Outlook, macOS.

## Alternatives rejected

| Option | Why not |
| --- | --- |
| Microsoft 365 Copilot Chat API | In preview, and likely needs the workplace's IT admin to approve the app |
| Copy and paste from the browser | The user would still have to ask for the brief each morning |
| Copilot's own scheduled tasks | Results stay in Copilot's chat list, with no documented way to hand them on |
| Own AI on the PC (Foundry Local) | Repeats work Copilot already does, without its access to work data |

## To verify

- The whole run against the real Copilot website. So far it has only met a stand-in page.
- Whether a workplace's sign-in rules accept the app's browser window.
- Whether the workplace allows an unsigned app, and a flow that saves briefs to OneDrive.
