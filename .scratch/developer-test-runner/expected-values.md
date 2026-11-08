Status: needs-info

# In-game developer test runner: expected values

Created: 2026-11-08. Applies to the batches in `DevTests/Cargo/`. **Not yet approved by the user.** Until it is, a passing run is evidence against these proposed values only.

The runner is a trimmed port of the Lumen Stones developer test runner (`E:/Coding/Rimworld/Lumen Stones/DevTests/`). Its rules carry over: expected values come from design documents or a user decision, never from `1.6/Defs/` or `Source/`; developer setup is disclosed; a case is `player-workflow` only when it drives the real bill or job.

## Sources

- **R**: `README.md` Features and How to use (2026-11-08, commit da783fa).
- **S**: `steam-description.md` feature list and Balance note.
- **A**: `ARCHITECTURE-IMPLEMENTATION-PLAN.md` Fixed constraints and integration checks.
- **T**: `TESTING.md` Lifecycle test list.
- **M**: `.scratch/medieval-containers/spec.md` "Existing Behaviour Reused" (describes current behaviour).
- **V**: vanilla RimWorld data read at run time (Steel and RawRice market value, stack limit, rot duration). These are inputs to a documented rule, not the mod's own values.
- **D?**: only the mod's Defs state this value. Flagged for the user to confirm as a design value.

## Startup (`cce-startup`, mechanical)

| Case | Expected | Source |
| --- | --- | --- |
| `startup.patches` | Harmony owner `KyleMHB.CargoContainersExpanded` patches `GenRecipe.MakeRecipeProducts`, `StatExtension.GetStatValue`, `CompPowerTrader.PowerOn` getter, `WorkGiver_DoBill.JobOnThing`, `BillStack.DoListing`, `BillStack.AddBill` | A (Harmony owner ID preserved), T (Harmony patching) |
| `startup.no-errors` | No log error containing "Cargo Containers Expanded" since startup | T (no red startup errors) |
| `startup.recipes.batches` | Each extraction payload has recipes `FT_ExtractCargo_<payload>_1`, `_25`, `_100` | R, S, A (generated recipe Def names preserved) |
| `startup.recipes.work` | Work amounts 180, 540, 900 for batches 1, 25, 100 | A ("batch size, work amount ... preserved"); **D?** for the numbers themselves |
| `startup.fixed-container-recipes` | A fixed-payload container (survival meal) lists only its payload's three recipes | A (each container exposes only recipes for its payload) |
| `startup.stuff-container-recipes` | A stuff container's filtered bill list for Steel contains only Steel extraction recipes | A |
| `startup.workgiver` | The extraction work giver's bill givers are exactly the extractable containers | T (Def discovery) |
| `startup.refrigerated.rawrice` | RawRice is eligible stuff for the refrigerated containers and is their default stuff | A (RawRice default), T |
| `startup.refrigerated.exclusions` | Steel, a corpse def, an egg def and a minified def are not eligible | T (Steel/corpse/minified/egg exclusions) |
| `startup.translations` | `CCE_CargoPayload` and `CCE_ExtractRecipeLabel` resolve in English | T (translation loading) |

## Extraction (`cce-extraction`)

| Case | Level | Expected | Source |
| --- | --- | --- | --- |
| `extract.initial-payload` | mechanical | A full Steel container spawns holding its full stuff cost; a half container holds half of that | M (payload = build materials), M story 1/2 (1,200 and 600) **D?** |
| `extract.batch-1` / `-25` / `-100` | mechanical | The recipe produces exactly 1 / 25 / 100 Steel and the payload falls by the same amount | R, S |
| `extract.final-partial` | mechanical | With 30 left, a batch-100 extraction produces exactly 30 and the container is then removed | R ("exact remainder"), S |
| `extract.final-refund` | mechanical | After the final extraction the frame materials are refunded once and no extra payload appears | S (no duplicate refunds), M |
| `extract.invalid-bill` | mechanical | Adding another payload's extraction bill to a Steel container is rejected | A (invalid bills rejected) |
| `extract.workflow` | player-workflow | A crafter completes a real batch-25 bill on a Steel container; 25 Steel appear and the payload falls by 25 | R (How to use) |
| `extract.workflow-final` | player-workflow | With 10 left, a crafter completes a batch-25 bill: 10 Steel plus the frame Steel appear, the container is removed, and no error is logged during the job | R ("exact remainder"), S (safe deconstruction), T (no red errors) |
| `extract.unpowered-refrigerated` | player-workflow | A crafter completes a batch-1 bill on an **unpowered** refrigerated container | A (fixed constraint: extraction from unpowered refrigerated containers) |

## Refunds and value (`cce-refunds`)

| Case | Level | Expected | Source |
| --- | --- | --- | --- |
| `refund.full` | mechanical | Deconstructing a full Steel container returns the frame Steel plus the full payload, split into stacks no larger than Steel's stack limit | R, S, V |
| `refund.partial` | mechanical | After extracting 100, deconstruction returns frame Steel plus the remaining payload | R, S |
| `refund.fixed-payload` | mechanical | A survival meal container refunds its frame Steel and its remaining meals; the meals listed in its build cost are not refunded a second time | M, S (no duplicate refunds) |
| `refund.killed` | mechanical | A destroyed (killed) container leaves no payload or frame refund | M story 16 |
| `refund.workflow` | player-workflow | A colonist deconstructs a container through the deconstruct designation and the refund appears | R |
| `value.full` | mechanical | Market value = 10% × payload base market value × remaining count | R, S |
| `value.after-extraction` | mechanical | Market value falls in proportion after extraction | R, S |

## Refrigeration (`cce-refrigeration`)

| Case | Level | Expected | Source |
| --- | --- | --- | --- |
| `fridge.unpowered-duration` | mechanical | An unpowered RawRice refrigerated container's rot duration is twice loose RawRice's | R, S, A, V |
| `fridge.powered-pauses` | mechanical | Rot progress does not advance while powered at 30 °C | R, S |
| `fridge.unpowered-rots` | mechanical | Rot progress advances while unpowered at 30 °C | R |
| `fridge.frozen` | mechanical | Rot progress does not advance while unpowered below 0 °C | R ("unless the surrounding temperature preserves it", Def description) **D?** |
| `fridge.rot-transfer` | mechanical | Extracted rice carries the container's rot percentage | A (integration check: extracted rottable products inherit rot) |

Power is supplied by developer setup: the container's `CompPowerTrader.PowerOn` is set each tick with no power net. This exercises the mod's response to power, not vanilla power networks.

## Persistence (`cce-persistence`, mechanical, real save and reload)

| Case | Expected | Source |
| --- | --- | --- |
| `reload.payload` | Remaining payload is identical after reload | R (save compatibility), T |
| `reload.rot` | Refrigerated rot progress is identical after reload (no ticks between) | R, T |
| `reload.bills` | A valid extraction bill survives reload | R, T |
| `reload.value` | Market value after reload equals the value before | T |

## Out of scope and coverage gaps

- Bill-menu UI filtering in `BillStack.DoListing`: needs the UI; covered only through `GetRecipesForBillGiver`.
- Placement fallback when every nearby cell is blocked, refund materialization failure, and missing reflected-cache fallback: need fault injection.
- Pending finalization across a save (`destroyWhenIterationCompletes`) lasts only inside one job toil.
- Localization in Chinese, sprites, the refrigerated stuff icon overlay and the inspect pane: human visual check.
- Chemfuel tank explosion and tank filth.

## Comments

### 2026-11-08: table drafted

Drafted with the batch code. Awaiting approval. Rows marked **D?** need the user to confirm the value is a design decision rather than an implementation detail.
