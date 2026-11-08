# Shared RimWorld context

For RimWorld API, XML definitions, mod lifecycle, saves, compatibility, or in-game testing work, read [the shared game reference](../GAME.md). Keep project-specific requirements in this repository and use TESTING.md for its validation procedures.

The shared reference lives outside this repository. If it is unavailable in a standalone checkout or worktree, use E:/Coding/Rimworld/GAME.md when accessible. Otherwise, report that shared context is unavailable and establish the needed facts from this project's configuration and version-matched sources.

## Agent skills

Before writing test cases, changing the harness or triaging test results, read the short [shared harness agent guide](../RimWorldDevTests/AGENTS.md), using `E:/Coding/Rimworld/RimWorldDevTests/AGENTS.md` as a fallback. It routes to searchable recipes; read only the matching topics.

### Issue tracker

Issues and specs are tracked as local Markdown under `.scratch/`. See `docs/agents/issue-tracker.md`.

### Triage labels

Triage state uses the five canonical status values in local issue files. See `docs/agents/triage-labels.md`.

### Domain docs

Domain documentation uses a single-context layout. See `docs/agents/domain.md`.
