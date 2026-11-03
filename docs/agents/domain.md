# Domain docs

This repository uses a single-context domain-documentation layout.

## Before exploring

- Read `CONTEXT.md` at the repository root when it exists.
- Read relevant decisions under `docs/adr/` when that directory exists.
- Proceed silently when either location is absent. Domain-modeling work creates these files only when terminology or decisions need to be recorded.

## Layout

```text
CONTEXT.md
docs/adr/
```

## Vocabulary

Use the terms defined in `CONTEXT.md` in issues, plans, tests, and implementation notes. If a required concept is missing, reconsider whether the term belongs to this project or record the gap for domain-modeling work.

## Architecture decisions

Surface conflicts with an existing ADR instead of silently overriding it. Name the ADR and explain why the decision may need to be revisited.
