Status: ready-for-human

# Extraction bills fail on unpowered refrigerated containers

## Expected

A colonist can complete an extraction bill on a refrigerated container with no power. Source: `ARCHITECTURE-IMPLEMENTATION-PLAN.md` fixed constraint, "extraction from unpowered refrigerated containers".

## Suspected behaviour

The colonist takes the job because the work-giver scope makes `PowerOn` read true. The job then ends on its first tick: `JobDriver_DoBill` has a driver-level `FailOn` that calls `CurrentlyUsableForBills()`, and that call happens outside the scope, where `PowerOn` reads false. The work giver can then hand the same job out again.

## Evidence

- Static only, RimWorld 1.7.5000 rev1275 IL: `JobDriver_DoBill/<MakeNewToils>d__15.MoveNext` calls `ToilFailConditions.FailOn` with `<MakeNewToils>b__15_1`. That calls `IBillGiver.CurrentlyUsableForBills`, and `Building_WorkTable.CurrentlyUsableForBills` checks `powerComp.PowerOn` when `CanWorkWithoutPower` is false.
- In-game check: `python tools/cce_test.py run cce-extraction`, case `extract.unpowered-refrigerated`. Confirmed 2026-11-08; see Comments.

## Fix direction (applied 2026-11-08)

Widen the bypass from job search to the whole extraction job. One option is to have `CompPowerTrader_PowerOn_ExtractCargoPatch` also return true while a pawn's current job is a DoBill whose bill is an extraction recipe on this container. Another is a postfix on `Building_WorkTable.CurrentlyUsableForBills` for extractable containers with payload. Keep the bypass from enabling refrigeration itself: `CompRefrigeratedContainer.IsPowered` reads the same getter. The second option avoids that coupling.

Implemented the `CurrentlyUsableForBills` postfix, with payload, breakdown and fuel checks. The existing work-giver power scope remains unchanged. Ready for maintainer acceptance.

## Comments

### 2026-11-08: confirmed in game

Run `20261108-115344-cce-extraction-s1` (RimWorld 1.7.5000 rev1275; Core, Harmony and this mod only; seed 1). Case `extract.unpowered-refrigerated` failed: over 4,000 ticks the crafter started 154 DoBill jobs on the unpowered RawRice container, and the payload stayed at 1200. The game logged "Orio started 10 jobs in one tick. newJob=DoBill ... A = Thing_FT_RefrigeratedContainer6408" repeatedly. This is the job loop described above. The powered/stuff-container bills in the same run (`extract.workflow`, `extract.workflow-final`) passed. Not fixed.

### 2026-11-08: fixed and verified

The existing unit suite passes 63/63, including the new usability policy checks. Run `20261108-121903-run-all-s1-7a78b0c0` passes all 36 gameplay cases and 13 diagnostics. Run `20261108-121930-cce-extraction-s1-fed3fb61` repeats extraction in the same process and passes 10/10. The unpowered case withdraws exactly one item, starts one bill job, and observes `PowerOn == false`. No user saves or autosave preferences changed; the original mod list was restored and both developer DLLs removed.
