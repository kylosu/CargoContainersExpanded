# Issue tracker: Local Markdown

Issues and specs for this repository live as Markdown files under `.scratch/`.

## Conventions

- Use one directory per feature: `.scratch/<feature-slug>/`.
- Store the feature specification at `.scratch/<feature-slug>/spec.md`.
- Store each implementation ticket at `.scratch/<feature-slug>/<ticket-slug>.md`.
- Record triage state in a `Status:` line near the top of each ticket. Use the values in `triage-labels.md`.
- Append discussion history under a `## Comments` heading at the bottom of the ticket.

## Publishing an issue

When a skill says to publish to the issue tracker, create the appropriate Markdown file under `.scratch/<feature-slug>/`. Create the feature directory when it does not exist.

## Reading an issue

When a skill says to fetch a ticket, read the referenced Markdown file. The user will normally provide its path or slug.
