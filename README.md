# Corner Courier

A small Windows companion that sits in the corner of your screen, tells you when there's new mail
worth a look, and writes you a morning newsletter from your inbox.

**Status:** early development. There is no download yet.

## What it will do

- **Companion:** a small character that stays on top of other windows. Drag it anywhere; right-click
  for settings.
- **Notifications:** a chat bubble with a count when new mail needs review.
- **Newsletter:** a full window, opened on request, that groups and summarizes recent mail and
  points out what needs a reply.

Summaries are written by an AI model running on your own PC through Microsoft's
[Foundry Local](https://learn.microsoft.com/en-us/azure/foundry-local/what-is-foundry-local). There
are no usage fees, and email text is not sent to an online AI service. The model downloads once, the
first time you use it.

Design and scope: [docs/spec.md](docs/spec.md)
