using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace CargoContainersExpanded.DevTests;

// Expected values: .scratch/medieval-containers/spec.md. Direct placement and product calls are mechanical checks;
// only the Glacite bill case measures a real pawn workflow. Optional integration checks follow the active mod set.
public class MedievalBatch : Batch
{
    private static readonly (string Container, string Payload, int Count)[] FixedPayloads =
    {
        ("CCE_CaskBeer", "Beer", 1200), ("CCE_CaskWort", "Wort", 800),
        ("CCE_CratePemmican", "Pemmican", 750), ("CCE_CrateHerbalMedicine", "MedicineHerbal", 250),
    };
    private const string Freight = "CCE_FreightCrate";
    private const string Glacite = "CCE_GlaciteCrate";

    public override string Id => "cce-medieval";
    public override int SegmentCount => 2;
    public override int MapSize => 100;
    public override IReadOnlyList<PlannedCase> Plan { get; } = new[]
    {
        "medieval.research", "medieval.freight-payload-refund", "medieval.fixed-Beer", "medieval.fixed-Wort",
        "medieval.fixed-Pemmican", "medieval.fixed-MedicineHerbal", "medieval.killed", "medieval.glacite-loading",
        "medieval.industrial-visibility", "medieval.glacite-passive", "medieval.industrial-load",
    }.Select(id => new PlannedCase(id, Levels.Mechanical))
        .Concat(new[] { new PlannedCase("medieval.glacite-bill", Levels.PlayerWorkflow) }).ToArray();

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        if (index == 0)
        {
            foreach (var wait in CheckMedieval(ctx)) yield return wait;
            if (ctx.ResultOf("medieval.industrial-load") != null) yield break;
            var area = Kit.Area(ctx, 8, 8);
            var industrial = ThingMaker.MakeThing(Kit.Def(CargoKit.StuffContainer), ThingDefOf.Steel);
            industrial.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(industrial, area.CenterCell, ctx.Map, Rot4.North);
            ctx.Setup("Developer spawned an industrial container directly to represent a pre-existing building even when its designator is hidden; runner will save and reload it");
            ctx.Remember("industrial", industrial.ThingID);
            yield return Wait.Reload();
            yield break;
        }

        var loaded = ctx.Map.listerThings.AllThings.FirstOrDefault(t => t.ThingID == ctx.Recall("industrial"));
        if (!Kit.Require(ctx, "medieval.industrial-load", (loaded != null, "industrial building survived save/reload"))) yield break;
        var worker = Kit.Worker(ctx, loaded.InteractionCell, WorkTypeDefOf.Crafting, SkillDefOf.Crafting);
        worker.workSettings.SetPriority(WorkTypeDefOf.Crafting, 0);
        var comp = CargoKit.Comp(loaded);
        int initial = comp.RemainingPayloadCount;
        int produced = CargoKit.Extract(ctx, loaded, CargoKit.Recipe(ThingDefOf.Steel, 25), worker);
        int before = Kit.CountOnMap(ctx.Map, ThingDefOf.Steel);
        int frame = loaded.def.costList.Where(c => c.thingDef == ThingDefOf.Steel).Sum(c => c.count);
        loaded.Destroy(DestroyMode.Deconstruct);
        ctx.Setup("Developer deconstructed the reloaded industrial container after a batch-25 mechanical extraction");
        int refund = Kit.CountOnMap(ctx.Map, ThingDefOf.Steel) - before;
        ctx.Begin("medieval.industrial-load").Expect("loadedPayload", 1200).Expect("extracted", 25).Expect("refund", 1175 + frame)
            .Observe("loadedPayload", initial).Observe("extracted", produced).Observe("refund", refund)
            .Check(initial == 1200 && produced == 25 && loaded.Destroyed && refund == 1175 + frame,
                $"existing industrial building after reload: initial {initial}, extracted {produced}, refunded {refund}");
    }

    private IEnumerable<Wait> CheckMedieval(BatchContext ctx)
    {
        var map = ctx.Map;
        bool lumen = ModsConfig.IsActive("kylemhb.lumenstones");
        bool overhaul = ModsConfig.IsActive("DankPyon.Medieval.Overhaul");
        ctx.Setup($"Integration conditions: Lumen Stones active {lumen}; Medieval Overhaul active {overhaul}");
        var required = new[] { Freight }.Concat(FixedPayloads.Select(p => p.Container)).ToArray();
        var all = required.Concat(lumen ? new[] { Glacite } : new string[0]).Select(Kit.DefOrNull).ToArray();
        var project = DefDatabase<ResearchProjectDef>.GetNamedSilentFail("CCE_FreightCarpentry");
        var gates = all.Select(d => d == null ? "missing def" : d.defName + ":" + string.Join(",", d.researchPrerequisites?.Select(r => r.defName) ?? new string[0]));
        bool gateOk = all.All(d => d != null && d.researchPrerequisites?.Count == 1 && d.researchPrerequisites[0] == project);
        ctx.Begin("medieval.research").Expect("prerequisite", "ComplexFurniture").Expect("baseCost", 500)
            .Expect("containerResearch", "CCE_FreightCarpentry only").Observe("resolvedContainerResearch", string.Join("; ", gates))
            .Observe("baseCost", project?.baseCost).Observe("techLevel", project?.techLevel)
            .Check(project != null && project.techLevel == TechLevel.Medieval && project.baseCost == 500 &&
                project.prerequisites?.Count == 1 && project.prerequisites[0].defName == "ComplexFurniture" && gateOk,
                "resolved medieval research or inherited container gates differ from the spec");

        var loadedGlacite = Kit.DefOrNull(Glacite);
        var halfGlacite = Kit.DefOrNull("CCE_GlaciteCrateHalf");
        ctx.Begin("medieval.glacite-loading").Expect("loadedCellars", lumen ? 1 : 0).Expect("halfDefLoaded", false)
            .Observe("loadedCellars", loadedGlacite != null ? 1 : 0).Observe("halfDefLoaded", halfGlacite != null)
            .Check((loadedGlacite != null) == lumen && halfGlacite == null,
                "one Glacite cellar must load exactly when Lumen Stones is active; the unreleased half-size def must be absent");

        var industrial = DefDatabase<ThingDef>.AllDefsListForReading.Where(d =>
            d.defName == "FT_CargoContainer" || d.defName == "FT_CargoContainerHalf" ||
            d.defName.StartsWith("FT_RefrigeratedContainer") ||
            d.designatorDropdown?.defName == "FT_CargoContainerItem").ToList();
        ctx.Begin("medieval.industrial-visibility").Expect("industrialVisible", !overhaul).Expect("medievalCategory", "Misc")
            .Observe("industrial", string.Join("; ", industrial.Select(d => d.defName + ":" + (d.designationCategory?.defName ?? "hidden"))))
            .Check(industrial.Count > 2 && industrial.All(d => (d.designationCategory != null) == !overhaul) &&
                all.All(d => d?.designationCategory?.defName == "Misc"), "industrial visibility or medieval category differs for the active mod set");

        if (required.Any(name => Kit.DefOrNull(name) == null))
        {
            Kit.SkipRemaining(ctx, this, "required medieval definitions are missing", CoverageReasons.SetupFailed);
            yield break;
        }
        Kit.Research(ctx, "ComplexFurniture", "CCE_FreightCarpentry");
        Kit.RemoveStartingColonists(ctx);
        var area = Kit.Area(ctx, 38, 28);
        IntVec3 At(int x, int z) => area.Min + new IntVec3(x, 0, z);
        var worker = Kit.Worker(ctx, At(35, 24), WorkTypeDefOf.Crafting, SkillDefOf.Crafting);
        worker.workSettings.SetPriority(WorkTypeDefOf.Crafting, 0);
        ctx.Setup("Developer disabled the mechanical worker's Crafting priority; product calls below do not run pawn jobs");

        {
            var crate = Kit.Place(ctx, Freight, At(3, 3), Rot4.East, ThingDefOf.WoodLog);
            var comp = CargoKit.Comp(crate);
            int initial = comp.RemainingPayloadCount;
            int produced = CargoKit.Extract(ctx, crate, CargoKit.Recipe(ThingDefOf.WoodLog, 25), worker);
            bool sourcePalette = crate.Graphic.Color == UnityEngine.Color.white;
            bool menuPalette = crate.def.GetColorForStuff(ThingDefOf.WoodLog) == UnityEngine.Color.white &&
                crate.def.GetColorForStuff(ThingDefOf.Steel) == UnityEngine.Color.white;
            var choices = crate.def.stuffCategories.Select(c => c.defName).OrderBy(n => n).ToArray();
            bool stuffChoices = choices.SequenceEqual(new[] { "Fabric", "Leathery", "Metallic", "Stony", "Woody" });
            int woodBefore = Kit.CountOnMap(map, ThingDefOf.WoodLog), steelBefore = Kit.CountOnMap(map, ThingDefOf.Steel);
            bool noRot = crate.TryGetComp<CompRottable>() == null;
            var occupied = crate.OccupiedRect();
            bool size = crate.def.Size.x == 2 && crate.def.Size.z == 2 && occupied.Width == 2 && occupied.Height == 2;
            bool interaction = crate.InteractionCell == new IntVec3(occupied.CenterCell.x, 0, occupied.minZ - 1);
            crate.Destroy(DestroyMode.Deconstruct);
            ctx.Setup($"Developer deconstructed {crate.ThingID} after the batch-25 product call");
            int wood = Kit.CountOnMap(map, ThingDefOf.WoodLog) - woodBefore, steel = Kit.CountOnMap(map, ThingDefOf.Steel) - steelBefore;
            ctx.Begin("medieval.freight-payload-refund").Expect("size", "2x2").Expect("payload", 1200).Expect("extracted", 25)
                .Expect("woodRefund", 1175).Expect("steelRefund", 15).Expect("halfDefLoaded", false)
                .Expect("graphicColor", "white").Observe("graphicColor", crate.Graphic.Color).Observe("stuffChoices", string.Join(",", choices))
                .Expect("menuColorsWhite", true).Observe("menuColorsWhite", menuPalette)
                .Observe("size", crate.def.Size).Observe("occupiedSize", $"{occupied.Width}x{occupied.Height}")
                .Observe("initial", initial).Observe("produced", produced).Observe("woodRefund", wood).Observe("steelRefund", steel)
                .Check(initial == 1200 && produced == 25 && comp.PayloadDef == ThingDefOf.WoodLog && wood == 1175 && steel == 15 &&
                    crate.Destroyed && noRot && interaction && size && sourcePalette && menuPalette && stuffChoices && Kit.DefOrNull("CCE_FreightCrateHalf") == null,
                    $"cellar: size {crate.def.Size}, initial {initial}, produced {produced}, refund {wood} WoodLog/{steel} Steel, no rot {noRot}, interaction {interaction}");
        }

        for (int i = 0; i < FixedPayloads.Length; i++)
        {
            var (name, payloadName, capacity) = FixedPayloads[i];
            var payload = Kit.Def(payloadName);
            var container = Kit.Place(ctx, name, At(3 + i * 8, 10), Rot4.North, null);
            var comp = CargoKit.Comp(container);
            int initial = comp.RemainingPayloadCount;
            bool noRot = container.TryGetComp<CompRottable>() == null;
            bool sourcePalette = container.Graphic.Color == UnityEngine.Color.white;
            var occupied = container.OccupiedRect();
            bool size = container.def.Size.x == 2 && container.def.Size.z == 2 && occupied.Width == 2 && occupied.Height == 2;
            var recipes = container.def.AllRecipes.Where(r => r.defName.StartsWith(CargoKit.RecipePrefix)).Select(r => r.defName).OrderBy(n => n).ToArray();
            var expectedRecipes = CargoKit.BatchSizes.Select(b => CargoKit.RecipePrefix + payloadName + "_" + b).OrderBy(n => n).ToArray();
            var products = CargoKit.BatchSizes.Select(b => CargoKit.Extract(ctx, container, CargoKit.Recipe(payload, b), worker)).ToArray();
            int payloadBefore = Kit.CountOnMap(map, payload), woodBefore = Kit.CountOnMap(map, ThingDefOf.WoodLog);
            container.Destroy(DestroyMode.Deconstruct);
            ctx.Setup($"Developer deconstructed {container.ThingID} after extraction batches 1, 25, 100");
            int refunded = Kit.CountOnMap(map, payload) - payloadBefore, wood = Kit.CountOnMap(map, ThingDefOf.WoodLog) - woodBefore;
            ctx.Begin("medieval.fixed-" + payloadName).Expect("size", "2x2").Expect("initial", capacity).Expect("extraction", "1/25/100")
                .Expect("graphicColor", "white").Observe("graphicColor", container.Graphic.Color)
                .Expect("payloadRefund", capacity - 126).Expect("woodRefund", 50).Expect("rottable", false)
                .Observe("size", container.def.Size).Observe("occupiedSize", $"{occupied.Width}x{occupied.Height}")
                .Observe("initial", initial).Observe("payloadRefund", refunded).Observe("woodRefund", wood)
                .Observe("products", string.Join("/", products)).Observe("recipes", string.Join(",", recipes))
                .Check(initial == capacity && comp.PayloadDef == payload && products.SequenceEqual(CargoKit.BatchSizes) &&
                    recipes.SequenceEqual(expectedRecipes) && refunded == capacity - 126 && wood == 50 && noRot && size && sourcePalette && container.Destroyed,
                    $"{name}: size {container.def.Size}, initial {initial}, extracted {string.Join("/", products)}, refunded {refunded} {payloadName} and {wood} WoodLog; no rot {noRot}");
        }

        var killed = Kit.Place(ctx, "CCE_CaskBeer", At(3, 17), Rot4.North, null);
        int beerBefore = Kit.CountOnMap(map, Kit.Def("Beer")), killedWoodBefore = Kit.CountOnMap(map, ThingDefOf.WoodLog);
        killed.Kill();
        ctx.Setup("Developer killed a full ale cellar with Thing.Kill");
        ctx.Begin("medieval.killed").Expect("payloadAndBodyRefund", 0).Observe("destroyed", killed.Destroyed)
            .Check(killed.Destroyed && Kit.CountOnMap(map, Kit.Def("Beer")) == beerBefore &&
                Kit.CountOnMap(map, ThingDefOf.WoodLog) == killedWoodBefore, "killed ale cellar refunded payload or frame materials");

        if (!lumen)
        {
            ctx.Begin("medieval.glacite-passive").NotApplicable("Lumen Stones is not active; the passive cellar is intentionally absent");
            ctx.Begin("medieval.glacite-bill").NotApplicable("Lumen Stones is not active; the passive cellar is intentionally absent");
            yield break;
        }
        if (loadedGlacite == null)
        {
            ctx.Begin("medieval.glacite-passive").SetupFailed("Lumen Stones is active but the Glacite cellar def is missing");
            ctx.Begin("medieval.glacite-bill").Blocked("passive cellar definition missing", "medieval.glacite-loading");
            yield break;
        }

        var rice = Kit.Def("RawRice");
        var cold = new List<Thing>();
        var rooms = new List<Room>();
        for (int i = 0; i < 2; i++)
        {
            var outer = new CellRect(area.minX + i * 10, area.minZ + 20, 8, 6);
            Kit.Room(ctx, outer, new IntVec3(outer.minX + 3, 0, outer.minZ));
            var crate = Kit.Place(ctx, i == 0 ? Glacite : CargoKit.Fridge, new IntVec3(outer.minX + 3, 0, outer.minZ + 2), Rot4.North, rice);
            cold.Add(crate);
            rooms.Add(crate.InteractionCell.GetRoom(map));
        }
        Kit.HoldPower(ctx, cold[1], false);
        void HoldWarm() { foreach (var room in rooms) if (room != null) room.Temperature = 30f; }
        HoldWarm();
        ctx.Setup("Developer holds two enclosed rooms at 30 C; the industrial fridge is an unpowered rot control for the Glacite cellar");
        yield return Wait.Ticks(10, HoldWarm);
        var rot = cold.Select(c => c.TryGetComp<CompRottable>()).ToArray();
        if (!Kit.Require(ctx, "medieval.glacite-passive", (rot.All(r => r != null), "both containers have rot comps"),
            (rooms.All(r => r != null && !r.UsesOutdoorTemperature), "enclosed rooms"),
            (cold.All(c => Kit.Near(c.AmbientTemperature, 30f, 1f)), "containers read the held warm temperature")))
        {
            ctx.Begin("medieval.glacite-bill").Blocked("passive fixture setup failed", "medieval.glacite-passive");
            yield break;
        }
        var start = rot.Select(r => r.RotProgress).ToArray();
        string Problem() => cold.Any(c => !c.Spawned) ? "a measured container despawned" :
            rooms.Any(r => r.UsesOutdoorTemperature) ? "a room opened" :
            cold.Any(c => !Kit.Near(c.AmbientTemperature, 30f, 1f)) ? "a measured temperature left 30 C" :
            cold[1].TryGetComp<CompPowerTrader>()?.PowerOn != false ? "the unpowered control gained power" : null;
        yield return Wait.Ticks(2500, HoldWarm).While(Problem);
        var gains = rot.Select((r, i) => r.RotProgress - start[i]).ToArray();
        var cellar = cold[0];
        var footprint = cellar.OccupiedRect();
        bool passive = cellar.TryGetComp<CompPowerTrader>() == null &&
            cellar.TryGetComp<CompRefrigeratedContainer>()?.props is CompProperties_RefrigeratedContainer { mode: RefrigerationMode.GlacitePassive } &&
            cellar.TryGetComp<CompRefrigeratedContainer>().CompInspectStringExtra().Contains("CCE_GlaciteRefrigerationActive".Translate().ToString());
        bool cellarSize = cellar.def.Size.x == 2 && cellar.def.Size.z == 2 && footprint.Width == 2 && footprint.Height == 2;
        bool passivePalette = cellar.Graphic is Graphic_RefrigeratedContainer && cellar.Graphic.Color == UnityEngine.Color.white &&
            cellar.def.GetColorForStuff(rice) == UnityEngine.Color.white;
        int cellarPayload = CargoKit.Comp(cellar).RemainingPayloadCount;
        ctx.Begin("medieval.glacite-passive").Expect("passiveRotGain", 0).Expect("controlRotGainAbove", 0).Expect("size", "2x2").Expect("payload", 1200)
            .Observe("size", cellar.def.Size).Observe("payload", cellarPayload)
            .Expect("sourcePalette", true).Observe("sourcePalette", passivePalette)
            .Expect("powerComp", false).Observe("rotGains", string.Join("/", gains)).Observe("passiveModeAndInspect", passive)
            .Check(passive && cellarSize && passivePalette && cellarPayload == 1200 && gains[0] == 0 && gains[1] > 0,
                "passive cellar size/payload, no-power cooling, cloned mode or translated inspect message failed; rot gains " + string.Join("/", gains));

        var crafter = Kit.Worker(ctx, At(8, 18), WorkTypeDefOf.Crafting, SkillDefOf.Crafting);
        var bill = CargoKit.AddBill(ctx, cold[0], CargoKit.Recipe(rice, 25));
        var payloadComp = CargoKit.Comp(cold[0]);
        int payloadBeforeBill = payloadComp.RemainingPayloadCount;
        var workflow = ctx.Begin("medieval.glacite-bill").Subject(crafter).Expect("payloadDrop", 25).Expect("powerComp", false);
        yield return Wait.Until(() => payloadComp.RemainingPayloadCount < payloadBeforeBill && !CargoKit.DoingBillOn(crafter, cold[0]), 6000, Kit.KeepRested(crafter));
        int starts = JobStarts.Count(JobDefOf.DoBill, crafter, cold[0]);
        workflow.Observe("jobsStarted", starts).Observe("payloadAfter", payloadComp.RemainingPayloadCount).Observe("timedOut", ctx.TimedOut);
        if (ctx.TimedOut && starts == 0)
            workflow.WorkflowInconclusive("crafter did not start the Glacite bill in 6000 ticks", (bill != null, "bill accepted"),
                (crafter.Spawned && !crafter.Downed, "crafter is up"),
                (crafter.CanReach(cold[0].InteractionCell, Verse.AI.PathEndMode.OnCell, Danger.Deadly), "interaction cell reachable"));
        else workflow.Check(payloadBeforeBill - payloadComp.RemainingPayloadCount == 25 && cold[0].TryGetComp<CompPowerTrader>() == null,
            "the no-power Glacite extraction bill did not complete exactly once");
    }
}
