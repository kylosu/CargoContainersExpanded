Status: needs-triage

# Full review: Cargo Containers Expanded

Reviewed 2026-11-08 at commit da783fa against installed RimWorld 1.7.5000 rev1275. Covers `Source/`, `1.6/Defs`, `1.6/Patches`, `Languages/`, metadata, build, tests and docs.

Method: read all production source and XML; checked vanilla behaviour in `Assembly-CSharp.dll` with Lumen Stones' `tools/ildump`; read Player.log from the current session; ran `dotnet test` (61/61 pass) and `Scripts/Validate.ps1` (pass). In-game runs on 2026-11-08 are recorded in [the runner spec](../developer-test-runner/spec.md). In-game cases that would confirm the findings are named in each entry; see [the runner spec](../developer-test-runner/spec.md).

## Defects

Follow-up 2026-11-08: defect 1 is fixed and verified in-game; see its ticket and TESTING.md. The review text below records the original finding. The shared runner migration is complete for CCE; the full mod list and visual design questions remain outside the completed checks.

### 1. Extraction from an unpowered refrigerated container fails mid-job (high, confirmed in game)

The architecture plan lists "extraction from unpowered refrigerated containers" as a fixed constraint. The power bypass, `CompPowerTrader_PowerOn_ExtractCargoPatch`, only applies inside `WorkGiver_DoBill.JobOnThing` (`ExtractionCompatibilityScopes.EnterWorkGiver`). That lets the work giver hand out the job. But `JobDriver_DoBill.MakeNewToils` attaches a driver-level `FailOn` (`<MakeNewToils>b__15_1`) that calls `IBillGiver.CurrentlyUsableForBills()` every tick. `Building_WorkTable.CurrentlyUsableForBills` returns false when `powerComp.PowerOn` is false and `CanWorkWithoutPower` is false. Outside the work-giver scope the bypass is off, so the job should end on its first tick. The work giver then offers it again, which may loop.

- Evidence: IL of `JobDriver_DoBill/<MakeNewToils>d__15.MoveNext` (FailOn at IL_006d), `JobDriver_DoBill::<MakeNewToils>b__15_1` and `Building_WorkTable::CurrentlyUsableForBills`, RimWorld 1.7.5000 rev1275.
- Confirmed: run `20261108-115344-cce-extraction-s1`, 154 DoBill starts in 4,000 ticks, payload unchanged, repeated "started 10 jobs in one tick" errors.
- Ticket: [unpowered-extraction.md](unpowered-extraction.md).

### 2. The real interaction cell is not the one vanilla protects or draws (medium)

`Building_ExtractableCargoContainer.InteractionCell` puts the cell at the container's short end, for example east of a north-facing 4x2 container. Vanilla placement code uses the def's `interactionCellOffset (0,0,-1)` through `ThingUtility.InteractionCellsWhenAt`: the long side's middle cell. That covers `GenConstruct.InteractionCellStandable`, `GenConstruct.NotBlockingAnyInteractionCells` and `PlaceWorker_PreventInteractionSpotOverlap`, and the ghost is drawn from the same data. As a result:

- the build ghost marks the wrong cell;
- placement insists on keeping the wrong cell clear;
- a player can wall over or build onto the real cell without a warning, which makes the container unusable for bills.

Evidence: IL of `GenConstruct.NotBlockingAnyInteractionCells`, which reads each existing thing's cells through `ThingUtility.InteractionCellsWhenAt(thing.def, Position, Rotation, Map)` and not the overridden `Thing.InteractionCells` (1.7.5000 rev1275).

Fix direction: make the def offset match the override for each footprint, or drop the override. This needs the user's decision about which side is intended. Not verified in game; it needs a visual check.

### 3. The installed dev copy predated the 1.7 commit (environment, fixed by redeploy 2026-11-08)

`Mods/Cargo Containers Expanded/About/About.xml` lacks `<li>1.7</li>` and the folder has no `LoadFolders.xml`. The current Player.log lists `KyleMHB.CargoContainerExpanded (incompatible version)` three times. The DLL and Defs match the working tree. Redeploying with `deploy.ps1` fixes it. The runner's launcher refuses to run until then.

## Design questions (not defects)

- **Market value replaces the building's value.** `StatExtension_GetStatValue_ExtractCargoPatch` sets MarketValue to 10% of the payload only. The frame (`MarketValue` 2000/2500 in the defs, plus its 60 Steel) is ignored, so an empty fixed container is worth 0. The README describes payload value, not frame value.
- **An unpowered payload that rots out deletes the container.** `CompProperties_RefrigeratedContainer.rotDestroys = true`, and vanilla `CompRottable.TickInterval` calls `Destroy` once rotting starts. The whole building and its frame Steel vanish. The in-storage rot message does not fire for a building.
- **Every eligible rottable item becomes "stuff".** `RefrigeratedContainerBootstrap.EnsureStuffCategory` creates `stuffProps` on every rottable item that passes the policy, including meals and raw food. Vanilla and other mods treat `ThingDef.IsStuff` as "a building material" (info-card stuff stats, stuff pickers, mods that generate defs per stuff). In a large mod list this is the most likely compatibility hazard. Narrowing the category to raw food, or using a separate eligibility list, would reduce it.

## Lower-severity notes

- **Hot-path patches.** `CompPowerTrader.PowerOn` and `StatExtension.GetStatValue` are called constantly. The PowerOn postfix runs `TryGetExtractableComp` (a hash lookup) before it checks `__result`. Checking `if (__result) return;` first avoids the lookup for every powered building.
- **Build references 1.6 only.** The production build uses `Krafs.Rimworld.Ref` 1.6.4871, and nothing compiles or binds against 1.7. Today's Player.log has no "Cargo Containers Expanded:" error, which suggests `PatchAll` bound under 1.7. `cce-startup` / `startup.patches` checks this directly.
- **Finalization destroys the bill giver inside the job's last toil.** `RecipeWorker_ExtractCargo.Notify_IterationCompleted` runs before vanilla finishes storing products. `extract.workflow-final` checks for logged errors during that job.
- **The refund-preparation failure path aborts deconstruction silently for the job.** The building stays, and the designation may be retried every tick, logging the error each time. Rare, since it needs a missing Def.
- **TESTING.md is behind the 1.7 change.** Prerequisites still name 1.6.4871 only, and the maintainer smoke suite is "Pending".
- **Chinese localization lacks the new keyed strings.** README already says so.

## What looks solid

- The deterministic modules (catalog, payload account, refrigeration policy, compatibility scopes) are small, pure and well covered: 61 tests.
- Deconstruction prepares refunds before destroying, and has a re-entrancy guard and cleanup on failure.
- Save keys are stable, and `RemoveInvalidExtractionBills` cleans stale bills after load.
- Rare-ticker refrigeration is gated correctly in 1.7. `Thing.DoTick` calls only `TickRare` for `TickerType.Rare`, never `TickInterval`, so the `CompTickRare` override is the only rot path (IL, 1.7.5000).
