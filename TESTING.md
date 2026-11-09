# Cargo Containers Expanded Testing

Updated through: medieval containers and passive Glacite cooling on 2026-11-08

## Agent read route

Read the current procedures with `Select-String -Path TESTING.md -Pattern '^## '`. Run the automated suite first, then the maintainer-only RimWorld 1.6 smoke suite. The catalog maps payload facts to recipe choices; the payload account covers counts, finalization, value, and refund planning; refrigeration policy covers eligibility and rot decisions; compatibility scopes cover temporary Harmony host state. None of these deterministic modules requires a live RimWorld map.

## Test prerequisites

- Repository root: `E:\Coding\Rimworld\Cargo Containers Expanded`.
- .NET SDK selected by `global.json` and PowerShell 7 (`pwsh`).
- No RimWorld or Steam Workshop installation is required for the automated suite.
- The maintainer smoke suite requires RimWorld 1.6.4871 with only Core, Harmony, and Cargo Containers Expanded enabled.
- Do not deploy or change live Workshop metadata as part of validation.

## Fast smoke test

From the repository root, run:

```powershell
dotnet restore --locked-mode
dotnet test ./CargoContainersExpanded.sln -c Release --no-restore
pwsh -File ./Scripts/Validate.ps1
dotnet build ./Source/cargo-containers-expanded.csproj -c Release --no-restore
pwsh -File ./Scripts/Validate.ps1
```

Expected: locked restore succeeds; all tests pass; the Release build has zero warnings and errors; XML, metadata, definitions, textures, localization, and package checks pass; and `Assemblies` contains only `CargoContainersExpanded.dll`.

## Automated architecture suite

The test project is `Tests/CargoContainersExpanded.Tests.csproj`, targets `net472`, and references the production project. It uses NUnit 4.6.1, NUnit3TestAdapter 6.3.0, and Microsoft.NET.Test.Sdk 18.9.0 from locked package inputs.

The tests use four accepted seams:

- `ExtractionRecipeCatalog` for immutable recipe facts, matching, legacy recognition, ordering, diagnostics, and filtered choices.
- `PayloadAccount` for serialized-state normalization, withdrawal, finalization, market value, refund planning, stack splitting, and product clamping.
- `RefrigerationPolicy` for deterministic eligibility, unpowered duration, tick decisions, and temperature classification.
- `IRecipeListHost` with its RimWorld and in-memory adapters for temporary recipe-list and reflected-cache compatibility state.

The suite does not mock these internal modules or assert private collaboration. It uses literal expected values and public behavior on the accepted seams.

## Catalog, payload, refrigeration, and compatibility tests

Run the full solution command shown in the fast smoke test. The expected and observed test distribution is:

- Catalog: 15 tests covering exact recipe names, batches, work values, fixed and stuff payload matching, legacy and unknown recipes, wrong payloads, ordering, duplicate facts, diagnostics, immutable results, host application behavior, and all four medieval fixed payloads.
- Payload: 18 tests covering fresh/load normalization, negative and excessive requests, all withdrawal sizes, finalization retention and consumption, valid and invalid valuation, fixed-payload exclusion, refund order, stack splitting, transactional cleanup, product clamping, rot transfer, and medieval fixed capacities and refunds.
- Refrigeration: 35 tests covering every eligibility exclusion, normal eligibility, case-insensitive generated names, 2x duration and fallback, cooled and uncooled ticks, temperature thresholds, immutable category facts, both cooling modes, and inspect-key selection and English keys.
- Compatibility: 14 tests covering unrelated and nested scopes, double disposal, thread isolation, bypass eligibility, unpowered extraction usability with payload/breakdown/fuel checks, same-host recursion, different-host nesting, exact restoration after success and exceptions, missing-cache fallback, and Harmony exception identity.

## Lifecycle test

The following host-side behaviors remain part of the current acceptance gate and cannot be established by the net472 unit suite alone:

- Startup, Def discovery, recipe generation, duplicate prevention, Harmony patching, and translation loading.
- Construction of full and half stuffable containers, fixed-payload containers and tanks, and both refrigerated sizes.
- Extraction and bill filtering for batches 1, 25, and 100, exact final partial batches, invalid-bill rejection, unpowered extraction, placement fallback, and transactional cleanup on refund materialization failure.
- Refrigeration ticking, category assignment, inspect text, graphics, Steel/item/corpse/minified/generated-name/egg/hatcher/rottable exclusions, RawRice default, and 2x unpowered duration.
- Market value before and after extraction.
- Save/load of payload count, rot progress, bills, pending finalization, power behavior, and unchanged serialized keys.
- English, Simplified Chinese, and Traditional Chinese localization behavior.
- Original-mod incompatibility and missing-cache compatibility fallback.

## In-game developer runner

For case authoring and setup pitfalls, start with `python tools/cce_test.py guide`. Use `guide recipes` for the searchable index, then a relevant topic such as `beds` or `placement`. The [shared agent guide](../RimWorldDevTests/AGENTS.md) defines the read route and how to retain new testing discoveries.

Both CCE and Lumen now reference the same shared runner. Mod-specific batches and settings stay in their respective `DevTests/` directories. Optional window recording is shared too: `python tools/cce_test.py run cce-extraction --record --show-ui --ffmpeg <path>` uses a fresh process; `guide recording` describes requirements and evidence. The shared-runner migration compiled both adapters and passed the existing tooling checks, but did not launch gameplay or live capture again.

Guide verification on 2026-11-08: all eight topics printed their corresponding source document; the CCE wrapper and config-free access passed; invalid topics and non-guide commands without configuration returned argument errors. All guide links and section anchors resolved. This documentation/launcher change did not change C# behavior or launch RimWorld.

`DevTests/` supplies CCE batches and settings for the shared runner at `E:/Coding/Rimworld/RimWorldDevTests`. The shared project builds `RimWorldDevTests.dll` separately; MSBuild reuses it while only the CCE cases change. The runner automates most of the Lifecycle list above in disposable, seeded quickstarts. Its scope and limits are in `.scratch/developer-test-runner/spec.md`, and its expected values in `.scratch/developer-test-runner/expected-values.md` (not yet approved). It needs a local RimWorld 1.7 install and is not part of the solution, CI or the package. Keep the shared folder beside the mod checkout, or set `RimWorldDevTestsProps` to its props file for the build; the Python wrapper expects the sibling shared folder.

```powershell
dotnet build DevTests/CargoContainersExpanded.DevTests.csproj -c Release
python tools/cce_test.py run run-all --seed 1 --timeout 1800
python tools/cce_test.py run cce-extraction --seed 1
python tools/cce_test.py close-session
python tools/cce_test.py release-check
```

The launcher starts one RimWorld process and reuses it for later commands, returning to the main menu after each run. A panel shows the current batch and cases in-game, and the camera follows the fixtures. It refuses an unrelated open game, a changed loaded build, or an installed mod that differs from the working tree. Close the session before rebuilding loaded DLLs. `close-session` removes both developer DLLs; run it before release validation or publishing. Use `--quit-on-finish` for one fresh process that exits automatically, or `--keep-open` for one fresh process left paused until manually closed. For the developer-menu route, use `install-dev`, then Dev mode > Debug actions > Developer tests; close the game and use `remove-dev` afterwards. A passing run covers only the cases it reports; sprites, inspect text, the bill menu and Chinese localization still need the maintainer check.

## Medieval containers

The expected values and fixture guards for `cce-medieval` are in `.scratch/medieval-containers/expected-values.md`, derived from the confirmed medieval spec. Build with `dotnet build DevTests/CargoContainersExpanded.DevTests.csproj -c Release`. Once the working version has been deliberately installed for a maintainer game session, run `python tools/cce_test.py run cce-medieval --seed 1`, then `python tools/cce_test.py close-session` and `python tools/cce_test.py release-check`. Do not deploy as part of validation.

Run the batch with the `default` set (Core, Harmony and CCE) first, then with `--mods lumen`, `--mods medieval-overhaul` and `--mods medieval-overhaul-lumen` (sets in `DevTests/devtests.json`). Record each set's mod versions. The batch checks resolved research gates, payload counts, recipe batches, remaining-payload refunds, destruction without refunds, conditional Glacite discovery, industrial visibility, and existing industrial save compatibility. The Lumen Stones configuration also measures the passive cellar against a warm unpowered industrial control and runs a real pawn extraction bill. Without Lumen Stones, cooling and Glacite bill cases must report not applicable, rather than pass.

Check the artwork in game at normal zoom: every cellar's 2x2 footprint, the bulk and Glacite cellars' 1,200-unit capacities, south/north reuse, east/west mirroring, fixed source colours whatever material is selected (world sprite and build-menu icon), unchanged Glacite crystal colors, payload icons, menu thumbnails and translated inspect text. Both unreleased half-size defs must be absent. All four fixed-payload variants must use cellar artwork and retain their original payload capacities and 50 WoodLog door cost. Deconstruct a remaining-payload cellar and confirm its resource total. No Rimedieval-specific patch is shipped; its own filter must be assessed separately if it is used.

Current status: unit tests and both C# builds passed; all four cellar colour sprites are exported. Cellars use fixed colours (`Cutout`, `ignoreThingDrawColor`, plus a build-menu colour patch), so no masks are required and package validation passes. In-game acceptance is pending. No game session or deployment was performed for this feature.

## Performance and soak test

No separate performance or soak run is part of this refactor. The acceptance requirement is deterministic Release output and the package-content validation in `Scripts/Validate.ps1`.

## Result recording

## 2026-11-08 - Medieval containers automated checks

- Version/environment: .NET SDK 9.0.316; production and unit tests target net472; the developer harness targets the installed RimWorld 1.7 reference assemblies.
- Actions: locked restore, Release production build, Release developer harness build, and full unit suite.
- Expected: both builds have zero warnings/errors; existing behavior stays covered; new cases verify cooling modes, cooling tick suspension, inspect keys, fixed payload recipe matching and remaining-payload accounting.
- Observed: both builds passed with zero warnings/errors; 82/82 unit tests passed, including 19 new medieval cases. Locked restore passed. The SDK needed execution outside the sandbox because Windows service access was denied inside it.
- Evidence: `Tests/RefrigerationPolicyTests.cs`, `Tests/ExtractionRecipeCatalogTests.cs`, `Tests/PayloadAccountTests.cs` and the build/test command output. Harness scenarios and expected values are in `DevTests/Cargo/MedievalBatch.cs` and `.scratch/medieval-containers/expected-values.md`.
- Status: Partially passed.
- Follow-up: finish sprite/mask export and package validation; run the documented optional-mod game configurations and artwork acceptance. No feature game run or deployment was performed.

On resuming, the developer build passed again against the relocated standalone `RimWorldDevTests` project after the ordinary containers were consolidated to one 2x2 cellar. Its case now checks the 2x2 definition and occupied rectangle, 1,200 capacity, batch-25 extraction, a single refund of 1,175 WoodLog plus 15 Steel, and absence of the removed half-size def. The pure unit suite was not rerun because its logic and tests were unchanged. The cellar's user-painted mask and remaining artwork are still pending; saved evidence has no medieval game run.

After the user selected cellars for every medieval variant, the developer build passed with zero warnings/errors. The fixed-payload cases now check 2x2 definition and occupied footprints without changing their capacity/refund assertions. The passive comparison uses one 1,200-capacity Glacite cellar and one unpowered industrial fridge in guarded 30 C rooms for 2,500 ticks; both unreleased half-size defs are checked absent. All 12 medieval runtime cases remain unrun.

After the user chose fixed cellar colours for now, the Release build, 82/82 unit tests, developer build and `Scripts/Validate.ps1` all passed on 2026-11-08 in both this repository and `Medieval Cellars`. Masks are no longer required. Fixed-colour rendering is unverified in game.

## 2026-11-08 - Medieval cellars in-game runs

- Version/environment: RimWorld 1.7.5000 rev1275, seed 1, working tree deployed with `deploy.ps1`. The user's 1,530-mod `ModsConfig.xml` was backed up, temporarily replaced for each run, then restored (SHA-256 matched the original).
- Actions: `python tools/cce_test.py run cce-medieval --seed 1` in three mod sets, then `close-session` and `release-check`.
- Observed:
  - Harmony, Core, CCE: run `20261108-181658-cce-medieval-s1-50c7bd99`: 10 pass, 2 not-applicable skips (the Glacite passive and Glacite bill cases need Lumen Stones).
  - Adding Lumen Stones: run `20261108-181723-cce-medieval-s1-45b94c30`: 12/12 pass.
  - Adding VFE Core, Processor Framework and Medieval Overhaul (with Lumen Stones): run `20261108-181803-cce-medieval-s1-1c28a747`: 12/12 pass. All 14 industrial `FT_*` containers resolved hidden; the Glacite cellar reported `sourcePalette=true` and 0/2500 rot gain.
  - Release check passed: no developer runner left installed.
- Status: Passed for the measured cases. Sprites, build-menu icons, inspect text and full-modpack compatibility still need the maintainer visual check.

## 2026-11-08 - Shared runner and unpowered extraction

- Version/environment: RimWorld 1.7.5000 rev1275; Core, Harmony 3.0.1.0 and CCE only; no DLC; seed 1.
- Actions: built production and both developer assemblies; ran the existing unit suite and package validation; ran `run-all`, then `cce-extraction` in the same launcher session; inspected the in-game progress panel; closed the session and ran `release-check`.
- Expected: gameplay cases pass, diagnostics report their declared outcomes, the process is reused, extraction completes without power, and cleanup restores the player's configuration.
- Observed: 63/63 unit tests passed; production and developer builds had zero warnings/errors; package validation passed. All 36 gameplay cases passed and 13/13 diagnostic outcomes matched. The repeat extraction batch passed 10/10 with the same process ID and start time. Unpowered extraction reduced payload 1200 to 1199 with one bill job while power remained false. ModsConfig.xml was restored byte-for-byte; no user save or autosave preference changed; developer DLL cleanup passed.
- Evidence: `CargoContainersTests/20261108-121903-run-all-s1-7a78b0c0` and `20261108-121930-cce-extraction-s1-fed3fb61` under RimWorld save data. Earlier combined run `20261108-121758-run-all-s1-d12ccc86` exposed diagnostic error contamination of the startup check; the shared diagnostic now logs under its own prefix.
- Final build checks: after storing the loaded harness hash once at startup, runs `20261108-122136-cce-startup-s1-efa439b8` and `20261108-122148-cce-startup-s1-1f11ef02` each passed 10/10 in one process. Rebuilding CCE cases left the shared harness DLL's modification timestamp unchanged. Package validation and `git diff --check` passed.
- Status: Passed for these cases against the draft expected-values table.
- Follow-up: expected values still need approval. Full mod list, developer-menu invocation, cancellation/stall recovery and the remaining visual/localization checks were not exercised. The historical RimWorld 1.6 smoke gate remains separate. The unit suite required running outside the sandbox after its testhost connection timed out inside it.

## 2026-09-05 - Automated architecture suite and package validation

- Version/environment: .NET SDK selected by `global.json`; production and test projects target `net472`; Release configuration.
- Configuration differences: no RimWorld or Steam Workshop installation paths; test output is outside `Assemblies`.
- Actions: ran `dotnet restore --locked-mode`; `dotnet test ./CargoContainersExpanded.sln -c Release --no-restore`; `pwsh -File ./Scripts/Validate.ps1`; `dotnet build ./Source/cargo-containers-expanded.csproj -c Release --no-restore`; and `pwsh -File ./Scripts/Validate.ps1`.
- Expected: locked inputs restore; 61 architecture tests pass; the production build has 0 warnings and 0 errors; validation passes; and only `CargoContainersExpanded.dll` is packaged.
- Observed: locked restore passed; 61 tests passed, comprising catalog 11, payload 14, refrigeration 24, and compatibility 12; the Release production build passed with 0 warnings and 0 errors; both validation runs passed; and `Assemblies` contains only `CargoContainersExpanded.dll`.
- Evidence: `Tests/CargoContainersExpanded.Tests.csproj`, `Tests/packages.lock.json`, `Scripts/Validate.ps1`, and the command output from the 2026-09-05 run.
- Status: Passed
- Follow-up: none for the automated gate. Two identical Release builds produced SHA-256 `7B91FE2C916D26E9E1A4A712460301D83860E739A77CFC9F10CF2FB7E608B006` on both runs.

## 2026-09-05 - Maintainer RimWorld 1.6 smoke suite

- Version/environment: RimWorld 1.6.4871; Core, Harmony, and Cargo Containers Expanded only.
- Configuration differences: this is a maintainer-run game check, separate from the automated net472 suite.
- Actions: run every current smoke check listed under Lifecycle test, including startup, construction, extraction and bill filtering, refunds and placement fallback, transactional cleanup, refrigeration and graphics, market value, save/load, localization, original-mod incompatibility, and missing-cache compatibility.
- Expected: no red startup or Harmony errors; unchanged player-visible behavior and save compatibility; exact recipes, refunds, rot, value, translations, and compatibility behavior.
- Observed: not run in the current post-refactor acceptance cycle.
- Evidence: none yet for the current architecture refactor.
- Status: Pending
- Follow-up: the maintainer must complete and record the game run before the architecture refactor can be considered fully accepted.

## 2026-08-28 - Historical pre-refactor RimWorld smoke suite

- Version/environment: RimWorld 1.6.4871; Core, Harmony, and the then-current Cargo Containers Expanded build.
- Configuration differences: this run predates the 2026-09-05 architecture refactor and is retained as historical evidence only.
- Actions: the maintainer manually ran the earlier focused suite covering startup, construction, ticking, extraction, power, market value, save compatibility, refunds, localization, and incompatibility metadata.
- Expected: each earlier scenario passes without red errors, missing Defs, invalid recipes, refund loss, rot/value regressions, localization errors, or incompatibility failures.
- Observed: all earlier scenarios were reported passed on 2026-08-28.
- Evidence: the prior repository acceptance record.
- Status: Passed
- Follow-up: rerun the current Lifecycle test checklist after this refactor; this historical result does not satisfy the current smoke gate.

## External metadata

The live Steam `Translation` tag is outside repository scope and remains an external maintainer action.
