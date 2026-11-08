Status: ready-for-human

# In-game developer test runner

Created: 2026-11-08. CCE batches for the shared developer runner at `E:/Coding/Rimworld/RimWorldDevTests`, extracted from Lumen Stones (`DevTests/`, `tools/lumen_test.py`).

## What it is

- `DevTests/CargoContainersExpanded.DevTests.csproj`: a developer-only assembly built against the installed RimWorld 1.7 assemblies and `Assemblies/CargoContainersExpanded.dll`. Output goes to ignored `work/devtests/`. It is not in `CargoContainersExpanded.sln`, CI, `Assemblies/` or the deploy folders.
- `RimWorldDevTests/Harness/`: the shared runner core (batch/wait/case model, progress file that survives scene loads, report and summary, error capture, runner-owned seeded quickstart, autosave/storyteller/weather/wild-animal/mood-break/game-over suppression in runner colonies, launch arguments, developer menu). Its separate project builds `RimWorldDevTests.dll` incrementally. CCE imports the shared props file and supplies `ModHarness.cs`, `devtests.json` and its batches.
- `DevTests/Cargo/`: the gameplay batches, with expected values in [expected-values.md](expected-values.md).
- `tools/cce_test.py`: wrapper for the shared `rimtest.py`. Starts or reuses an idle launcher-owned process, enforces wall-clock limits, verifies loaded production/test/harness hashes and runtime files, and checks that user saves and autosave settings did not change. Refuses unrelated games. `close-session` removes both developer DLLs.

CCE uses `-cceTest`/`-cceSession`, `CCETest-` saves, `CargoContainersTests` evidence, `cceTestRunId` and Harmony id `kylemhb.cargocontainerexpanded.devtests`. The shared DLL currently requires exactly one loaded adapter derived from `HarnessSettings`; use it with one mod's test assembly per process.

Retained from Lumen: session reuse, progress panel and camera, background execution without changing player preferences, runner-only simulation suppression, research re-completion, pawn food/recreation support, wall-obstruction diagnostics and world-pawn ownership on despawn. Left in Lumen: recording and video edits, showcases, triage/flaky/corrections tooling and Lumen-specific probes. Lumen's own runner has not been migrated to the shared project.

## Batches

| Batch | Cases | Notes |
| --- | --- | --- |
| `diagnostic` | 13 | Runner self-checks (ported unchanged). Not gameplay evidence. |
| `diagnostic-cancel`, `diagnostic-stall` | 3 each | Cancellation and killed-process recovery; run on their own. |
| `cce-startup` | 10 | Harmony patches bound, startup errors, generated recipes, work giver, refrigerated stuff eligibility, translations. |
| `cce-extraction` | 10 | Initial payload, batches 1/25/100, exact final partial, final refund, invalid bill, two real bills and one on an unpowered refrigerated container. |
| `cce-refunds` | 7 | 10% market value before/after extraction, deconstruction refunds (full, partial, fixed payload), killed container, real deconstruct job. |
| `cce-refrigeration` | 5 | 2x unpowered rot duration, powered pause, unpowered rot, frozen, rot transfer to extracted items. |
| `cce-persistence` | 4 | Real save and reload: payload, rot, bills, market value. |

`run-all` = `diagnostic` plus the five `cce-*` batches.

## Running

```
dotnet build DevTests/CargoContainersExpanded.DevTests.csproj -c Release
python tools/cce_test.py run cce-startup --seed 1
python tools/cce_test.py run run-all --seed 1 --timeout 1800
python tools/cce_test.py close-session
python tools/cce_test.py latest
python tools/cce_test.py release-check
```

Evidence: `<RimWorld save data>/CargoContainersTests/<runId>/` with `summary.txt`, `report.json`, `progress.json`, `events.jsonl`, `deployment.json` and any runner saves. Read `summary.txt` first.

## Not done yet

- The expected-values table is unapproved.
- Not yet run against the user's full mod list (about 1,535 mods).
- `extract.workflow-final` fails on any error logged during its job window. On the large mod list, unrelated mods' errors would fail it; filter to errors naming the job, container, crafter or mod if that list is used.

## Comments

### 2026-11-08: first in-game runs

User approved deploying the working tree and running with Core, Harmony and this mod only. Deployed with `deploy.ps1` (DLL unchanged). Backed up `ModsConfig.xml` (SHA-256 92651a32...), set the three-mod list, ran each batch once with seed 1 on RimWorld 1.7.5000 rev1275, then restored the file (hash identical). No user save or autosave setting changed; `release-check` passed afterwards.

| Run | Batch | Result |
| --- | --- | --- |
| 20261108-115300-cce-startup-s1 | cce-startup | 10/10 pass |
| 20261108-115326-diagnostic-s1 | diagnostic | 13/13 as intended |
| 20261108-115344-cce-extraction-s1 | cce-extraction | 9 pass, 1 fail: `extract.unpowered-refrigerated` (mod defect, [ticket](../review-2026-11-08/unpowered-extraction.md)) |
| 20261108-115357-cce-refunds-s1 | cce-refunds | 7/7 pass |
| 20261108-115410-cce-refrigeration-s1 | cce-refrigeration | 5/5 pass |
| 20261108-115423-cce-persistence-s1 | cce-persistence | 4/4 pass |

No setup corrections were needed. Expected values are still unapproved, so these passes are against the draft table. Not run: `run-all` in one process, a second repeat, `diagnostic-cancel`/`diagnostic-stall`, the developer-menu path, and the full mod list.

### 2026-11-08: shared migration completed after Claude limit

Finished the separate shared harness DLL, Python session launcher, panel and camera integration. The first combined run (`20261108-121758-run-all-s1-d12ccc86`) exposed the diagnostic's intentional error being counted as a mod startup error; its prefix now names the shared diagnostic instead. The extraction fix passed in that run and its repeat.

Corrected run `20261108-121903-run-all-s1-7a78b0c0` passes 36/36 gameplay cases and 13/13 declared diagnostic outcomes. Repeat `20261108-121930-cce-extraction-s1-fed3fb61` passes 10/10 in the same process. The unpowered container drops from 1200 to 1199 payload with one bill start and power still false. The in-game panel was visually observed during diagnostics. All runs used Core, Harmony and CCE only, no DLC, seed 1, RimWorld 1.7.5000 rev1275. Cleanup restored ModsConfig byte-for-byte and removed both test DLLs; user save/autosave checks passed. Unit suite: 63/63; builds: zero warnings/errors; package validation passed. Expected values remain a draft. See TESTING.md for the maintained procedures and remaining limits.
