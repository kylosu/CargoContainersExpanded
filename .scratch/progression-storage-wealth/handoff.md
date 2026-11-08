# Progression storage: colony wealth discount

Date: 2026-11-08
Stage: Feasibility discussed; implementation not started.

## User intent

Reduce the colony wealth contributed by items while they are stored in qualifying Progression: Storage buildings. Preserve their ordinary market value and trade prices. Restore their full wealth contribution after removal, on the next wealth recalculation. Keep the building's own wealth contribution unchanged.

The user clarified: "Im aiming to reduce colony wealth" and then requested this handoff. They have not requested implementation yet.

## Settled direction and open choices

Use ASF to identify stored items and their storage buildings, with a small C# integration in the colony item-wealth calculation. This is a proposed direction, not a completed patch design.

Before implementation, settle:

- Which Progression buildings qualify: one specific building, selected tiers, or all of them.
- The discount percentage. Counting contents at 10% was an example only.
- Packaging: a separate compatibility mod or an optional integration in Cargo Containers Expanded. This repository was the conversation workspace; that does not establish the intended shipping location.
- Whether different buildings need different factors. An XML extension was suggested but is not a confirmed requirement.

## Evidence inspected

Progression: Storage is installed at `E:/Steam/steamapps/workshop/content/294100/3292746186`, package ID `ferny.progressionstorage`. Its About.xml declares Adaptive Storage Framework and Vanilla Expanded Framework dependencies and support for 1.5, 1.6 and 1.7. Identify actual target ThingDefs and load folders before patching; they were not enumerated in this investigation.

ASF is installed at `E:/Steam/steamapps/workshop/content/294100/3033901359`, package ID `adaptive.storage.framework`. Useful local files:

- `Source/AdaptiveStorage/StatPart.cs`: uses `thing.StoringAdaptiveStorage()` to identify a stored item's building. Verify that lookup's implementation and suitability for wealth enumeration before reuse.
- `Source/AdaptiveStorage/Extension.cs`: offers `itemStatFactors`, `itemStatOffsets`, and quality-dependent variants.
- `Docs/modules/ROOT/pages/Extension.adoc`: documents these features and their requirement for `AdaptiveStorage.StatPart` on the target StatDef.

ASF's stat factors change the item's stat wherever queried. Applying them to MarketValue therefore does not meet the clarified wealth-only goal.

On 2026-11-08, inspected the installed game's `RimWorld.WealthWatcher.CalculateWealthItems()` method body in `E:/Steam/steamapps/common/RimWorld/Assembly-CSharp.dll`. It gathers things recursively with `ThingOwnerUtility.GetAllThingsRecursively`, applies spawned/fog conditions, and sums `Thing.MarketValue * stackCount`. Preserve that enumeration and eligibility behavior when applying a storage discount. The exact Harmony patch shape remains undecided; prefer a narrow change and inspect other wealth patches before choosing it.

The existing Cargo Containers implementation is a different model: fixed payloads with a MarketValue override, not ordinary hauled items. See `Source/extraction-container.cs` (`StatExtension_GetStatValue_ExtractCargoPatch`) and `Source/payload-account.cs` (`TryGetStoredMarketValue`, using a 0.1 factor). Reusing that override would not preserve ordinary market value.

Upstream references:

- [Progression: Storage](https://steamcommunity.com/sharedfiles/filedetails/?id=3292746186)
- [ASF extension documentation](https://github.com/bbradson/Adaptive-Storage-Framework/blob/main/Docs/modules/ROOT/pages/Extension.adoc)
- [ASF source](https://github.com/bbradson/Adaptive-Storage-Framework)

## Next implementation steps

Follow-up inspection on 2026-11-08 found related reductions already enabled in the local active mod setup:

- `Mlie.PrepareForCombat` (Workshop 3039568123) has saved `percentWealthItems` = 0.400000006 and `percentWealthBuildings` = 0.49841249 in `C:/Users/Kyle/AppData/LocalLow/Ludeon Studios/RimWorld by Ludeon Studios/Config/Mod_3039568123_PrepareForCombatMod.xml`. Its installed 1.7 DLL references `PercentWealthItems` from `PrepareForCombat.Map_PlayerWealthForStoryteller.Prefix`. This is a global storyteller wealth adjustment, not a storage-specific discount or a change to the reported item-wealth total. Check interaction with this modifier before adding a storage discount.
- `Hawkwood.FloorsAreAlmostWorthless` (Workshop 2960126462) is active and its `Patches/Worthless.xml` sets targeted floor MarketValue to zero.
- No wealth accounting code or ASF item-stat-factor configuration was found in Progression: Storage's installed C#/XML; its DLL also yielded no references to `WealthWatcher`, `CalculateWealthItems`, `itemStatFactors`, or `MarketValue` in a metadata-string search. This is static evidence, not a runtime audit of every mod in the pack.

1. Read the destination project's AGENTS.md, `E:/Coding/Rimworld/GAME.md`, and its TESTING.md. Confirm target game/framework versions and the choices above.
2. Inspect ASF's stored-item lookup and the relevant Progression ThingDefs. Establish the smallest way to select buildings and supply the agreed factor.
3. Inspect the exact game wealth method and existing patches, then implement the discount only in item-wealth accounting. Apply it once per eligible stack; preserve vanilla inclusion rules, ordinary item stats, and building wealth.
4. Build and follow the destination project's required validation. Before authoring tests, modifying the harness, or triaging results, read `E:/Coding/Rimworld/RimWorldDevTests/AGENTS.md`.

## Behavior to verify

- A known stack contributes full wealth outside qualifying storage and the agreed fraction inside it.
- Removal restores the full contribution on a subsequent wealth recalculation.
- Splitting a stack between qualifying storage and the floor discounts only the stored portion.
- Ordinary storage and the building's own wealth retain their existing behavior.
- Item market value and trade prices remain unchanged while stored.
- Save/reload retains the behavior through the normal storage association, without permanently modifying items.

No implementation files were changed and no in-game checks were performed. The exact patch, compatibility with the active modpack's wealth modifiers, and runtime recalculation behavior remain unverified.
