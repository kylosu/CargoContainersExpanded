using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace CargoContainersExpanded.DevTests;

// Expected values: .scratch/developer-test-runner/expected-values.md, Persistence section (unapproved draft, 2026-11-08).
// Segment 0 sets up and saves; segment 1 runs after a real runner-owned save and load.
public class PersistenceBatch : Batch
{
    public override string Id => "cce-persistence";
    public override int SegmentCount => 2;

    public override IReadOnlyList<PlannedCase> Plan { get; } = new[]
    {
        "reload.payload", "reload.rot", "reload.bills", "reload.value",
    }.Select(id => new PlannedCase(id, Levels.Mechanical)).ToArray();

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx) => index == 0 ? Before(ctx) : After(ctx);

    private IEnumerable<Wait> Before(BatchContext ctx)
    {
        var steel = ThingDefOf.Steel;
        var rice = Kit.Def("RawRice");
        Kit.Research(ctx, "Machining");
        // Starting colonists stay: despawned pawns would leave dangling references in the save. The bill is suspended instead.
        var area = Kit.Area(ctx, 20, 6);
        var mech = Kit.Worker(ctx, area.Min + new IntVec3(19, 0, 5), WorkTypeDefOf.Crafting);
        mech.workSettings.SetPriority(WorkTypeDefOf.Crafting, 0);
        var container = Kit.Place(ctx, CargoKit.StuffContainer, area.Min + new IntVec3(2, 0, 2), Rot4.North, steel);
        var fridge = Kit.Place(ctx, CargoKit.Fridge, area.Min + new IntVec3(10, 0, 2), Rot4.North, rice);
        Kit.HoldPower(ctx, fridge, true);
        yield return Wait.Ticks(1);

        CargoKit.Extract(ctx, container, CargoKit.Recipe(steel, 100), mech);
        CargoKit.Extract(ctx, container, CargoKit.Recipe(steel, 25), mech);
        var rot = fridge.TryGetComp<CompRottable>();
        rot.RotProgress = rot.PropsRot.TicksToRotStart * 0.3f;
        ctx.Setup("Developer set the refrigerated container's rot progress to 30% (it stays powered, so it doesn't change)");
        var bill = CargoKit.AddBill(ctx, container, CargoKit.Recipe(steel, 25));
        bill.suspended = true;
        ctx.Setup("Developer suspended the bill so no one works it");

        ctx.Remember("container", container.ThingID);
        ctx.Remember("fridge", fridge.ThingID);
        ctx.Remember("payload", CaseScope.Format(CargoKit.Comp(container).RemainingPayloadCount));
        ctx.Remember("rot", CaseScope.Format(rot.RotProgress));
        ctx.Remember("bills", string.Join(",", ((IBillGiver)container).BillStack.Bills.Select(b => b.recipe.defName)));
        ctx.Remember("value", CaseScope.Format(container.MarketValue));
        ctx.Begin("reload.payload", "before-reload").Observe("payloadBefore", CargoKit.Comp(container).RemainingPayloadCount);
        ctx.Begin("reload.rot", "before-reload").Observe("rotBefore", rot.RotProgress);
        ctx.Begin("reload.bills", "before-reload").Observe("billsBefore", ctx.Recall("bills"));
        ctx.Begin("reload.value", "before-reload").Observe("valueBefore", container.MarketValue);
        yield return Wait.Reload();
    }

    private IEnumerable<Wait> After(BatchContext ctx)
    {
        var map = ctx.Map;
        Thing Find(string key) => map.listerThings.AllThings.FirstOrDefault(t => t.ThingID == ctx.Recall(key));
        var container = Find("container");
        var fridge = Find("fridge");
        if (container == null || fridge == null)
        {
            foreach (var id in Plan.Select(p => p.Id)) ctx.Begin(id, "after-reload").SetupFailed("container not found after reload");
            yield break;
        }
        int payload = CargoKit.Comp(container).RemainingPayloadCount;
        ctx.Begin("reload.payload", "after-reload").Expect("payload", ctx.Recall("payload")).Observe("payloadAfter", payload)
            .Check(CaseScope.Format(payload) == ctx.Recall("payload"), $"payload {ctx.Recall("payload")} -> {payload}");
        float rot = fridge.TryGetComp<CompRottable>().RotProgress;
        ctx.Begin("reload.rot", "after-reload").Expect("rot", ctx.Recall("rot")).Observe("rotAfter", rot)
            .Check(Kit.Near(rot, ctx.RecallFloat("rot"), 0.5f), $"rot {ctx.Recall("rot")} -> {rot}");
        string bills = string.Join(",", ((IBillGiver)container).BillStack.Bills.Select(b => b.recipe.defName));
        ctx.Begin("reload.bills", "after-reload").Expect("bills", ctx.Recall("bills")).Observe("billsAfter", bills)
            .Check(bills == ctx.Recall("bills"), $"bills '{ctx.Recall("bills")}' -> '{bills}'");
        float value = container.MarketValue;
        ctx.Begin("reload.value", "after-reload").Expect("value", ctx.Recall("value")).Observe("valueAfter", value)
            .Check(Kit.Near(value, ctx.RecallFloat("value"), 0.01f), $"market value {ctx.Recall("value")} -> {value}");
    }
}
