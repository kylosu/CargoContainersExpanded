Status: ready-for-agent

# Specification: Medieval Bulk Cellars & Glacite Refrigeration

> Decisions confirmed 2026-11-08. Facts were checked on 2026-11-07 against Cargo Containers Expanded `da783fa`, RimWorld 1.7.4995 Core defs, and the Lumen Stones and Medieval Overhaul `About.xml` files. The one unverified item, Rimedieval, has its own fallback under Medieval Overhaul integration.

> Current artwork direction, 2026-11-08: use cellars throughout, with no above-ground cask or crate designs. Every medieval building has a 2x2 footprint and paired ground-level doors. The ordinary and Glacite cellars each have one size holding 1,200 units. The four fixed-payload variants retain their specified contents and counts using the same cellar artwork. Colours are fixed for now; material selection still controls the stored payload. Masks are not required for the cellars.

## Problem Statement

Players running medieval, tribal or low-tech RimWorld games need bulk storage that works as well as the industrial cargo containers. Today's containers break immersion: they are steel shipping containers, they need Machining research, and the refrigerated ones need electricity. Players with medieval overhaul mods or fantasy resource mods such as Lumen Stones need underground storage and magical cold storage.

## Solution

Add a medieval set of bulk storage buildings to Cargo Containers Expanded, unlocked by a new medieval research project, "Freight Carpentry", which requires Complex Furniture. The set contains:

- One 2x2 bulk cellar that takes a material choice and stores 1,200 units.
- Four 2x2 fixed-payload cellars for ale, wort, pemmican and herbal medicine.
- One 2x2 cellar holding 1,200 units of perishable payload, cooled by Glacite with no power and available only when Lumen Stones is active.

When Medieval Overhaul is active, the industrial shipping containers are hidden from the build menu.

## Existing Behaviour Reused (do not reimplement)

The medieval defs inherit these from `FT_CargoContainer_Base` and `Building_ExtractableCargoContainer`:

- **Payload = build materials.** A stuffable container's material cost (`costStuffCount`) *is* its stored payload. Fixed-payload containers use `fixedPayloadDef` and `fixedPayloadCount` on `CompProperties_ExtractableContainer`, with the same item and amount in `costList`.
- **Deconstruction refund.** `Building_ExtractableCargoContainer.Destroy(DestroyMode.Deconstruct)` refunds the remaining payload through `PayloadAccount` and aborts if the refund can't be prepared. `resourcesFractionWhenDeconstructed` stays `0` so vanilla doesn't refund the materials a second time.
- **Destruction.** `leaveResourcesWhenKilled` is `false`: a destroyed container loses its contents. That is current behaviour and is kept on purpose (story 16).
- **Interaction cell.** `GetCargoInteractionCell()` with `interactionCellOffset (0,0,-1)` handles rotation.
- **Extraction bills.** The container is a `Building_WorkTable` with `ITab_Bills`, and extraction recipes come from `ExtractionRecipeCatalog`.
- **Rot while stored.** Non-refrigerated containers have no `CompRottable`, so their payload never rots while stored. `GetCurrentRotProgressPct()` returns 0. This means the wort, pemmican and herbal medicine containers keep their contents indefinitely, which is the benefit in stories 7–9.

## User Stories

1. As a medieval colony overseer, I want a 2x2 bulk cellar that stores 1,200 units of raw materials in one compact footprint.
2. As a medieval colony overseer, I want paired ground-level hatch doors to suggest storage below ground.
3. As a player building a bulk cellar, I want its wood, iron and Glacite colours to retain the approved palette regardless of the stored material.
4. As a crafter pawn, I want to use a cellar at its interaction cell to haul and extract bulk materials on demand.
5. As a medieval player, I want to research Freight Carpentry after Complex Furniture, so that I can unlock bulk storage without industrial Machining.
6. As a tavern keeper, I want a 2x2 ale cellar holding 1,200 beer. (Beer doesn't rot, so this is about density, not preservation.)
7. As a brewer, I want a 2x2 wort cellar holding 800 wort without it rotting. (Loose wort rots in 5 days.)
8. As a frontier player, I want a 2x2 pemmican cellar to cache travel rations for caravans.
9. As a medieval apothecary, I want a 2x2 herbal medicine cellar that doesn't need industrial research.
10. As a player with Lumen Stones, I want a Glacite cellar that keeps perishable food from rotting without electricity.
11. As a player with Lumen Stones, I want one compact 2x2 Glacite cellar holding 1,200 units.
12. As a player with Lumen Stones, I want the Glacite cellar's inspect pane to say that Glacite cooling is active.
13. As a player without Lumen Stones, I don't want Glacite cellars in my architect menu.
14. As a player running Medieval Overhaul, I want the industrial shipping containers hidden from the build menu.
15. As a colony manager deconstructing a cellar, I want the remaining payload refunded completely.
16. As a defender whose cellar is destroyed, I want the outcome to follow the existing rule (contents are lost), with no duplication exploit.
17. As a bill worker, I want extraction bills on cellars to work exactly like the existing cargo containers.
18. As a future modder adding an ice mod, I want the rot logic to depend on "is this container cooled?" rather than on power, so that a new cooling source only needs a new cooling check.

## Implementation Decisions

### Research
- `CCE_FreightCarpentry`: `techLevel` Medieval, prerequisite `ComplexFurniture` (vanilla: Medieval, baseCost 300), `baseCost` 500, research view position next to Complex Furniture.
- Every medieval container must replace the base def's Machining prerequisite: `<researchPrerequisites Inherit="False"><li>CCE_FreightCarpentry</li></researchPrerequisites>`. Without `Inherit="False"`, RimWorld merges the child list with the parent's, and Machining would still be required.

### Shared base def
- Add an abstract `CCE_FreightCrate_Base` (parent `FT_CargoContainer_Base`) that sets the research override above, `repairEffect` `ConstructWood`, and `designatorDropdown` `CCE_FreightCrates`.
- Set the shared footprint to 2x2; its graphic uses the approved cellar doors and preserved `(4.3,4.3)` padded framing. The dropdown's visible label is `cellars`.
- `designationCategory` `Misc`, declared explicitly (see Medieval Overhaul integration). Add a `DesignatorDropdownGroupDef` named `CCE_FreightCrates`. All medieval containers go in that one dropdown. Existing industrial item containers use the `FT_CargoContainerItem` dropdown, which is unchanged.
- `Flammability` stays `0` (inherited). Wooden crates that could burn would destroy up to 1,200 stored items, because `leaveResourcesWhenKilled` is `false`.

### Stuffable bulk cellar
- `CCE_FreightCrate`: label `bulk cellar`, 2x2, `costStuffCount` 1200, `costList` Steel 15 (the frame, hinges and handles). Keep the internal defName.
- Remove the unreleased `CCE_FreightCrateHalf` def; there is one ordinary cellar size.
- Keep `Things/Building/Medieval/FreightCrateHalf/Container` as the texture stem so the user's open mask editor and future painted mask retain their target. Preserve the approved sprite's transparent padding and `(4.3,4.3)` draw size, which produce visible 2x2-cell doors.
- `stuffCategories`: `Woody`, `Stony`, `Metallic`, `Fabric`, `Leathery`, the same as `FT_CargoContainer`, so medieval crates can store everything the industrial ones can. The stuff is the payload, so no separate `WoodLog` base cost (the previous draft had 60 / 30 WoodLog).
- Other `statBases` follow the industrial equivalents (MaxHitPoints 2500, WorkToBuild 500).

### Fixed-payload cellars
All are 2x2 and reuse the ordinary cellar graphic, with a `costList` of the payload plus 50 WoodLog for the doors, and no stuff categories. Keep the existing internal names; labels and descriptions refer to cellars:

| defName | Payload def | Count | Notes |
| --- | --- | --- | --- |
| `CCE_CaskBeer` | `Beer` | 1200 | Ale cellar |
| `CCE_CaskWort` | `Wort` | 800 | Wort cellar |
| `CCE_CratePemmican` | `Pemmican` | 750 | Pemmican cellar |
| `CCE_CrateHerbalMedicine` | `MedicineHerbal` | 250 | Herbal medicine cellar; same count as existing `FT_ContainerHerb` |

- `fixedPayloadCount` must equal that item's amount in `costList`, as in `FT_ContainerHerb`.
- `FT_ContainerHerb` (Machining, Steel) stays as it is. The medieval cellar is a separate def, not a re-gated copy.

### Glacite refrigeration
- **Decouple cooling from power:** rename `EvaluateRuntime`'s `bool powered` parameter to `bool cooled`. Keep `RefrigerationRuntimeDecision.ShouldTick` as it is: it means "run the vanilla rot tick" and is `!cooled`.
- Define `enum RefrigerationMode { Powered, GlacitePassive }` and a pure `RefrigerationPolicy.IsCooled(RefrigerationMode mode, bool? powerOn)` in `refrigeration-policy.cs`, next to the other engine-free policy code:
  - `Powered`: cooled only when `powerOn == true`, as today.
  - `GlacitePassive`: always cooled. `CompPowerTrader` is never looked up.

  A future ice mode adds one branch here. The rot maths doesn't change.
- Add a `mode` field (default `Powered`) to `CompProperties_RefrigeratedContainer`. `CompRefrigeratedContainer` calls `IsCooled(Props.mode, powerComp?.PowerOn)` wherever it currently calls `IsPowered()`.
- Glacite cooling matches powered cooling: rot is fully suspended, whatever the room temperature, as long as the container is cooled.
- Inspect string: `GlacitePassive` shows `CCE_GlaciteRefrigerationActive` ("Glacite cooling is active.") where `Powered` shows `CCE_PoweredRefrigerationActive`. Add the key to `Languages/English/Keyed/CargoContainersExpanded.xml`.
- Defs:
  - `CCE_GlaciteCrate`: label `Glacite cellar`, 2x2, `costStuffCount` 1200. Remove the unreleased `CCE_GlaciteCrateHalf` def.
  - Use stuff category `FT_CargoContainerRefrigeratedStuff`, storing the same perishables as `FT_RefrigeratedContainer`.
  - `costList`: `KM_Glacite` 40 (the Lumen Stones Glacite cooler costs 20) plus Steel 15.
  - Copy `FT_RefrigeratedContainer`'s overrides of the base def: `tickerType` Rare (needed for `CompTickRare`), `defaultStuff` RawRice, `statBases` with `DeteriorationRate` 0, and the `CompProperties_RefrigeratedContainer` and `CompProperties_ExtractableContainer` comps. Set `<mode>GlacitePassive</mode>` and leave out `CompProperties_Power`.
  - `graphicClass` `CargoContainersExpanded.Graphic_RefrigeratedContainer`, with matching Glacite cellar textures. It draws the stored stuff's icon on top, the same as the powered container.
- Balance: the cellar never runs out and needs no upkeep. Its price is the up-front Glacite cost.
- **Conditional loading:** put the Glacite defs in `1.6/Mods/LumenStones/Defs/` and load that folder from `LoadFolders.xml` under both `<v1.6>` and `<v1.7>` with `<li IfModActive="kylemhb.lumenstones">1.6/Mods/LumenStones</li>`.
  - Don't use `PatchOperationFindMod`: defs that reference `KM_Glacite` must not load at all without Lumen Stones.
  - `deploy.ps1` already copies `1.6/`, so the deploy script doesn't need to change.

### Medieval Overhaul integration
- Put patches in `1.6/Mods/MedievalOverhaul/Patches/`, loaded with `IfModActive="DankPyon.Medieval.Overhaul"`.
- Patches run before def inheritance is resolved, so patch the nodes where `designationCategory` is actually written:
  - `PatchOperationRemove` on `FT_CargoContainer_Base/designationCategory`. This hides `FT_CargoContainer`, `FT_CargoContainerHalf` and every `FT_CargoContainerItem` def, which all inherit it.
  - `PatchOperationRemove` on `FT_RefrigeratedContainer/designationCategory` and `FT_RefrigeratedContainerHalf/designationCategory`, which declare it themselves.
- So that this patch doesn't hide them too, `CCE_FreightCrate_Base` and the Glacite defs declare `<designationCategory>Misc</designationCategory>` themselves rather than inheriting it.
- Already-built industrial containers in existing saves keep working and can still be deconstructed. Only new construction is hidden.
- Rimedieval: before writing its patch, find its real packageId (Steam Workshop or its `About.xml`) and check whether its own tech-level filter already hides Industrial buildings. If it does, or the packageId can't be confirmed, ship no Rimedieval patch and record that in `CHANGELOG.MD`.
- The hiding is always on when the mod is active. No mod setting in this phase.

### Art
- The ordinary and four fixed-payload cellars use the approved square paired-door master in `artwork/medieval-cellar/`. Preserve its framing and colours. The Glacite cellar uses the same design with fixed blue corner crystal insets. Rejected cask and crate candidates stay outside runtime textures.
- Use `Graphic_Multi` with `Cutout` and `ignoreThingDrawColor=true`, retaining `Container_south.png` and `Container_east.png`. North reuses south and west mirrors east. The cellar graphics need no masks.
- Build-menu colour selection must also retain the source palette. Material selection, stuff categories, `costStuffCount`, payload accounting and Glacite's payload icon remain unchanged. Existing industrial containers keep their material tint and `CutoutComplex` masks.

## Testing Decisions

- **Refrigeration seam: `RefrigerationPolicy.EvaluateRuntime`** (extend `Tests/RefrigerationPolicyTests.cs`):
  - `cooled = true` gives `ShouldTick = false` at any `temperatureRotRate` (frozen, refrigerated, hot).
  - `cooled = false` gives `ShouldTick = true`, with the same temperature state, rot rate and ticks-until-rot as today.
  - Existing tests only change the argument name. Their expected values stay the same.
- **`RefrigerationPolicy.IsCooled`:**
  - `GlacitePassive` is cooled for `powerOn` null, false and true.
  - `Powered` is cooled only when `powerOn == true`.
- **Inspect string:** `Translate()` needs the game's language database, so it isn't unit tested. Test that the policy selects the key (`CCE_GlaciteRefrigerationActive` vs `CCE_PoweredRefrigerationActive`) for each mode. Add a test that checks the English Keyed XML contains both keys.
- **Payloads:** extend the existing `PayloadAccountTests` and `ExtractionRecipeCatalogTests` to cover fixed payloads for `Beer`, `Wort`, `Pemmican` and `MedicineHerbal` at the counts above. No pipeline change is expected: `ExtractionRecipeCatalog` matches a fixed-payload container to its recipes by `FixedPayloadDefName == payload.DefName`, with no list of allowed items.
- **In game** (follow `TESTING.md`):
  - Each medieval container needs only Freight Carpentry, not Machining.
  - Deconstruction refunds the full payload.
  - Glacite crates appear only with Lumen Stones active, and no load errors appear without it.
  - Industrial containers are hidden with Medieval Overhaul but existing ones still load.

## Confirmed Decisions

Confirmed 2026-11-08:

1. Freight Carpentry `baseCost` 500.
2. Bulk cellar iron cost: Steel 15 for its single 2x2 size. Glacite hardware also costs Steel 15.
3. Door cost: 50 WoodLog on fixed-payload cellars.
4. Pemmican capacity: 750.
5. Glacite cellar cost: 40 `KM_Glacite`, with no upkeep or consumption; one 2x2 size holding 1,200 units.
6. Medieval crates are non-flammable, matching the industrial ones.
7. Rimedieval: patch only if its packageId is confirmed and its own filter doesn't already hide Industrial buildings (see Medieval Overhaul integration).

## Out of Scope

- Passive cooling other than Glacite (ice blocks and the like). The `IsCooled()` branch leaves room for it.
- Wagons, pack animals or vehicle framework integration.
- Custom meshes or animation.
- New fluid or liquid storage.
- A mod setting to toggle hiding the industrial containers.
