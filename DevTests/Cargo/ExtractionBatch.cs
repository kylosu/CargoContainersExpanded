using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace CargoContainersExpanded.DevTests;

// Expected values: .scratch/developer-test-runner/expected-values.md, Extraction section (unapproved draft, 2026-11-08).
public class ExtractionBatch : Batch
{
    private const int Full = 1200, Half = 600;

    public override string Id => "cce-extraction";
    public override int SegmentCount => 1;
    public override int MapSize => 100;

    public override IReadOnlyList<PlannedCase> Plan { get; } = new[]
    {
        new PlannedCase("extract.initial-payload", Levels.Mechanical),
        new PlannedCase("extract.batch-1", Levels.Mechanical),
        new PlannedCase("extract.batch-25", Levels.Mechanical),
        new PlannedCase("extract.batch-100", Levels.Mechanical),
        new PlannedCase("extract.final-partial", Levels.Mechanical),
        new PlannedCase("extract.final-refund", Levels.Mechanical),
        new PlannedCase("extract.invalid-bill", Levels.Mechanical),
        new PlannedCase("extract.workflow", Levels.PlayerWorkflow),
        new PlannedCase("extract.workflow-final", Levels.PlayerWorkflow),
        new PlannedCase("extract.unpowered-refrigerated", Levels.PlayerWorkflow),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var map = ctx.Map;
        var steel = ThingDefOf.Steel;
        Kit.Research(ctx, "Machining");
        Kit.RemoveStartingColonists(ctx);
        var area = Kit.Area(ctx, 30, 22);
        IntVec3 At(int x, int z) => area.Min + new IntVec3(x, 0, z);

        // ---- Mechanical: a full and a half Steel container -------------------------------------------------------------
        var full = Kit.Place(ctx, CargoKit.StuffContainer, At(2, 2), Rot4.North, steel);
        var half = Kit.Place(ctx, CargoKit.HalfContainer, At(10, 2), Rot4.North, steel);
        var mech = Kit.Worker(ctx, At(14, 1), WorkTypeDefOf.Crafting, SkillDefOf.Crafting);
        mech.workSettings.SetPriority(WorkTypeDefOf.Crafting, 0);
        ctx.Setup($"Developer turned off {mech.LabelShort}'s Crafting: this pawn is only the worker argument of the mechanical product path");
        yield return Wait.Ticks(1);

        var fc = CargoKit.Comp(full);
        var hc = CargoKit.Comp(half);
        ctx.Begin("extract.initial-payload").Expect("full", Full).Expect("half", Half).Expect("payloadDef", "Steel")
            .Observe("full", fc.RemainingPayloadCount).Observe("half", hc.RemainingPayloadCount).Observe("payloadDef", fc.PayloadDef?.defName)
            .Check(fc.RemainingPayloadCount == Full && hc.RemainingPayloadCount == Half && fc.PayloadDef == steel,
                $"full {fc.RemainingPayloadCount}, half {hc.RemainingPayloadCount}, payload {fc.PayloadDef?.defName}");

        int remaining = fc.RemainingPayloadCount;
        foreach (int batch in CargoKit.BatchSizes)
        {
            var recipe = CargoKit.Recipe(steel, batch);
            string id = "extract.batch-" + batch;
            if (!Kit.Require(ctx, id, (recipe != null, $"recipe {CargoKit.RecipePrefix}Steel_{batch} exists"), (remaining >= batch, "enough payload left"))) continue;
            int produced = CargoKit.Extract(ctx, full, recipe, mech);
            int after = fc.RemainingPayloadCount;
            ctx.Begin(id).Expect("produced", batch).Expect("payloadDrop", batch)
                .Observe("produced", produced).Observe("payloadBefore", remaining).Observe("payloadAfter", after)
                .Check(produced == batch && remaining - after == batch, $"produced {produced}, payload {remaining} -> {after}");
            remaining = after;
        }

        // Final partial: bring the half container to 30 with a disclosed developer withdrawal, then extract 100.
        int taken = hc.TakePayload(Half - 30);
        ctx.Setup($"Developer withdrew {taken} from the half container's payload (CompExtractableContainer.TakePayload) to leave 30");
        var steelBefore = Kit.CountOnMap(map, steel);
        var stacksBefore = Kit.StackIds(map, steel);
        var finalCase = ctx.Begin("extract.final-partial").Expect("produced", 30).Expect("containerRemoved", true);
        int last = CargoKit.Extract(ctx, half, CargoKit.Recipe(steel, 100), mech);
        int leftAfterExtract = hc.RemainingPayloadCount;
        hc.CompleteExtractionIteration();
        ctx.Setup("Developer called CompExtractableContainer.CompleteExtractionIteration, as the recipe worker does when a bill iteration completes");
        yield return Wait.Ticks(1);
        finalCase.Observe("produced", last).Observe("payloadAfter", leftAfterExtract).Observe("containerRemoved", half.Destroyed)
            .Check(last == 30 && leftAfterExtract == 0 && half.Destroyed, $"produced {last}, payload left {leftAfterExtract}, container destroyed {half.Destroyed}");

        int refunded = Kit.CountOnMap(map, steel) - steelBefore;
        int frame = Kit.Def(CargoKit.HalfContainer).costList.Where(c => c.thingDef == steel).Sum(c => c.count);
        ctx.Begin("extract.final-refund").Expect("steelRefunded", frame).Expect("source", "half container costList (frame materials); no payload left")
            .Observe("steelRefunded", refunded).Observe("newStacks", Kit.NewStacks(map, steel, stacksBefore).Count())
            .Check(refunded == frame, $"{refunded} Steel appeared after the final extraction, expected the {frame} frame Steel once");

        var wrong = CargoKit.Recipe(ThingDefOf.WoodLog, 25) ?? CargoKit.Recipe(Kit.Def("MealSurvivalPack"), 25);
        if (Kit.Require(ctx, "extract.invalid-bill", (wrong != null, "another payload's extraction recipe exists")))
        {
            int billsBefore = ((IBillGiver)full).BillStack.Count;
            var bill = CargoKit.AddBill(ctx, full, wrong);
            ctx.Begin("extract.invalid-bill").Expect("accepted", false).Observe("recipe", wrong.defName)
                .Observe("accepted", bill != null).Observe("billsBefore", billsBefore).Observe("billsAfter", ((IBillGiver)full).BillStack.Count)
                .Check(bill == null && ((IBillGiver)full).BillStack.Count == billsBefore, $"{wrong.defName} was accepted on a Steel container");
        }

        // ---- Player workflow: a real crafter takes a batch-25 bill on a fresh Steel container -------------------------
        var wfContainer = Kit.Place(ctx, CargoKit.StuffContainer, At(2, 12), Rot4.North, steel);
        var wfComp = CargoKit.Comp(wfContainer);
        var crafter = Kit.Worker(ctx, At(8, 18), WorkTypeDefOf.Crafting, SkillDefOf.Crafting);
        var wfBill = CargoKit.AddBill(ctx, wfContainer, CargoKit.Recipe(steel, 25));
        int wfSteelBefore = Kit.CountOnMap(map, steel);
        int wfPayloadBefore = wfComp.RemainingPayloadCount;
        var wf = ctx.Begin("extract.workflow").Subject(crafter).Expect("produced", 25).Expect("payloadDrop", 25)
            .Observe("interactionCell", wfContainer.InteractionCell);
        bool started = false;
        yield return Wait.Until(() => wfComp.RemainingPayloadCount < wfPayloadBefore && !CargoKit.DoingBillOn(crafter, wfContainer), 6000,
            Kit.All(Kit.KeepRested(crafter), () => started |= CargoKit.DoingBillOn(crafter, wfContainer)));
        started |= JobStarts.Count(JobDefOf.DoBill, crafter, wfContainer) > 0;
        int wfProduced = Kit.CountOnMap(map, steel) - wfSteelBefore;
        wf.Observe("jobStarted", started).Observe("produced", wfProduced).Observe("payloadAfter", wfComp.RemainingPayloadCount).Observe("timedOut", ctx.TimedOut);
        if (ctx.TimedOut && !started)
            wf.WorkflowInconclusive("crafter never started the bill in 6000 ticks", (wfBill != null, "the bill was accepted"),
                (crafter.Spawned && !crafter.Downed, "crafter is up"),
                (crafter.CanReach(wfContainer.InteractionCell, Verse.AI.PathEndMode.OnCell, Danger.Deadly), "crafter can reach the interaction cell"));
        else wf.Check(wfProduced == 25 && wfPayloadBefore - wfComp.RemainingPayloadCount == 25,
            $"job started {started}; produced {wfProduced}; payload {wfPayloadBefore} -> {wfComp.RemainingPayloadCount}");
        if (wfBill != null) ((IBillGiver)wfContainer).BillStack.Delete(wfBill);

        // ---- Player workflow: the final bill empties the container, which removes itself inside the job's last toil ------
        int left = 10;
        ctx.Setup($"Developer withdrew {wfComp.TakePayload(wfComp.RemainingPayloadCount - left)} from {wfContainer.ThingID} to leave {left}");
        int wfFrame = wfContainer.def.costList.Where(c => c.thingDef == steel).Sum(c => c.count);
        var lastBill = CargoKit.AddBill(ctx, wfContainer, CargoKit.Recipe(steel, 25));
        int lastSteelBefore = Kit.CountOnMap(map, steel);
        long errorMark = CaseErrors.Mark;
        var fin = ctx.Begin("extract.workflow-final").Subject(crafter).Expect("produced", left).Expect("frameRefund", wfFrame)
            .Expect("containerRemoved", true).Expect("loggedErrors", 0);
        bool finStarted = false;
        yield return Wait.Until(() => wfContainer.Destroyed && crafter.CurJobDef != JobDefOf.DoBill, 6000,
            Kit.All(Kit.KeepRested(crafter), () => finStarted |= CargoKit.DoingBillOn(crafter, wfContainer)));
        finStarted |= JobStarts.Count(JobDefOf.DoBill, crafter, wfContainer) > 0;
        int finSteel = Kit.CountOnMap(map, steel) - lastSteelBefore;
        var finErrors = CaseErrors.Since(errorMark).ToList();
        fin.Observe("jobStarted", finStarted).Observe("steelAppeared", finSteel).Observe("containerRemoved", wfContainer.Destroyed)
            .Observe("loggedErrors", finErrors.Count).Observe("timedOut", ctx.TimedOut);
        foreach (var e in finErrors) fin.Evidence(e);
        if (ctx.TimedOut && !finStarted)
            fin.WorkflowInconclusive("crafter never started the final bill in 6000 ticks", (lastBill != null, "the bill was accepted"),
                (crafter.Spawned && !crafter.Downed, "crafter is up"),
                (crafter.CanReach(wfContainer.InteractionCell, Verse.AI.PathEndMode.OnCell, Danger.Deadly), "crafter can reach the interaction cell"));
        else fin.Check(wfContainer.Destroyed && finSteel == left + wfFrame && finErrors.Count == 0,
            $"container removed {wfContainer.Destroyed}; {finSteel} Steel appeared (expected {left} payload + {wfFrame} frame); {finErrors.Count} error(s) logged");

        // ---- Player workflow: batch-1 bill on an unpowered refrigerated container ---------------------------------------
        var rice = Kit.Def("RawRice");
        var fridge = Kit.Place(ctx, CargoKit.Fridge, At(16, 12), Rot4.North, rice);
        Kit.HoldPower(ctx, fridge, false);
        var frComp = CargoKit.Comp(fridge);
        var frBill = CargoKit.AddBill(ctx, fridge, CargoKit.Recipe(rice, 1));
        int frBefore = frComp.RemainingPayloadCount;
        int startsBefore = JobStarts.Count(JobDefOf.DoBill, crafter, fridge);
        long frMark = CaseErrors.Mark;
        var fr = ctx.Begin("extract.unpowered-refrigerated").Subject(crafter).Expect("payloadDrop", 1).Expect("powered", false)
            .Observe("payloadBefore", frBefore);
        yield return Wait.Until(() => frComp.RemainingPayloadCount < frBefore, 4000, Kit.KeepRested(crafter));
        int jobsStarted = JobStarts.Count(JobDefOf.DoBill, crafter, fridge) - startsBefore;
        var frErrors = CaseErrors.Since(frMark).ToList();
        foreach (var e in frErrors) fr.Evidence(e);
        fr.Observe("payloadAfter", frComp.RemainingPayloadCount).Observe("billJobsStarted", jobsStarted).Observe("timedOut", ctx.TimedOut)
            .Observe("powerOn", fridge.TryGetComp<CompPowerTrader>()?.PowerOn);
        if (ctx.TimedOut && jobsStarted == 0 && !frErrors.Any(e => e.Contains("jobs in one tick")))
            fr.WorkflowInconclusive("crafter never started the bill on the unpowered container in 4000 ticks", (frBill != null, "the bill was accepted"),
                (crafter.Spawned && !crafter.Downed, "crafter is up"),
                (crafter.CanReach(fridge.InteractionCell, Verse.AI.PathEndMode.OnCell, Danger.Deadly), "crafter can reach the interaction cell"));
        else fr.Check(frBefore - frComp.RemainingPayloadCount == 1,
            $"payload {frBefore} -> {frComp.RemainingPayloadCount} after {jobsStarted} DoBill job(s) started; a job that starts but never completes means the container stopped being usable for bills mid-job");
    }
}
