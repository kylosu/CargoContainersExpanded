using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace CargoContainersExpanded.DevTests;

// Expected values: .scratch/developer-test-runner/expected-values.md, Refunds and value section (unapproved draft, 2026-11-08).
// Frame materials are the container def's costList, the build cost besides the payload; payload counts come from the container.
public class RefundsBatch : Batch
{
    private const float PayloadValueShare = 0.1f, ValueTolerance = 0.01f;

    public override string Id => "cce-refunds";
    public override int SegmentCount => 1;
    public override int MapSize => 100;

    public override IReadOnlyList<PlannedCase> Plan { get; } = new[]
    {
        new PlannedCase("value.full", Levels.Mechanical),
        new PlannedCase("value.after-extraction", Levels.Mechanical),
        new PlannedCase("refund.full", Levels.Mechanical),
        new PlannedCase("refund.partial", Levels.Mechanical),
        new PlannedCase("refund.fixed-payload", Levels.Mechanical),
        new PlannedCase("refund.killed", Levels.Mechanical),
        new PlannedCase("refund.workflow", Levels.PlayerWorkflow),
    };

    private static int Frame(ThingDef container, ThingDef item) => container.costList?.Where(c => c.thingDef == item).Sum(c => c.count) ?? 0;

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var map = ctx.Map;
        var steel = ThingDefOf.Steel;
        var meals = Kit.Def("MealSurvivalPack");
        Kit.Research(ctx, "Machining");
        Kit.RemoveStartingColonists(ctx);
        var area = Kit.Area(ctx, 34, 24);
        IntVec3 At(int x, int z) => area.Min + new IntVec3(x, 0, z);
        var mech = Kit.Worker(ctx, At(32, 22), WorkTypeDefOf.Crafting);
        mech.workSettings.SetPriority(WorkTypeDefOf.Crafting, 0);
        ctx.Setup($"Developer turned off {mech.LabelShort}'s Crafting: this pawn is only the worker argument of the mechanical product path");

        var a = Kit.Place(ctx, CargoKit.StuffContainer, At(2, 2), Rot4.North, steel);
        var b = Kit.Place(ctx, CargoKit.StuffContainer, At(10, 2), Rot4.North, steel);
        var c = Kit.Place(ctx, CargoKit.MealContainer, At(18, 2), Rot4.North, null);
        var d = Kit.Place(ctx, CargoKit.StuffContainer, At(26, 2), Rot4.North, steel);
        yield return Wait.Ticks(1);

        // ---- Market value ------------------------------------------------------------------------------------------------
        var ac = CargoKit.Comp(a);
        float expectedFull = PayloadValueShare * steel.BaseMarketValue * ac.RemainingPayloadCount;
        float valueFull = a.MarketValue;
        ctx.Begin("value.full").Expect("marketValue", expectedFull).Expect("rule", "10% of loose base market value x remaining")
            .Observe("marketValue", valueFull).Observe("steelBaseMarketValue", steel.BaseMarketValue).Observe("remaining", ac.RemainingPayloadCount)
            .Check(Kit.Near(valueFull, expectedFull, ValueTolerance), $"market value {valueFull}, expected {expectedFull}");
        CargoKit.Extract(ctx, a, CargoKit.Recipe(steel, 100), mech);
        float expectedAfter = PayloadValueShare * steel.BaseMarketValue * ac.RemainingPayloadCount;
        float valueAfter = a.MarketValue;
        ctx.Begin("value.after-extraction").Expect("marketValue", expectedAfter).Observe("marketValue", valueAfter).Observe("remaining", ac.RemainingPayloadCount)
            .Check(Kit.Near(valueAfter, expectedAfter, ValueTolerance) && valueAfter < valueFull, $"market value {valueAfter}, expected {expectedAfter}");

        // ---- Mechanical deconstruction ---------------------------------------------------------------------------------
        yield return Deconstruct(ctx, b, steel, "refund.full", Frame(b.def, steel) + CargoKit.Comp(b).RemainingPayloadCount);
        int partialPayload = ac.RemainingPayloadCount;
        yield return Deconstruct(ctx, a, steel, "refund.partial", Frame(a.def, steel) + partialPayload);

        var cc = CargoKit.Comp(c);
        int mealPayload = cc.RemainingPayloadCount;
        int steelBefore = Kit.CountOnMap(map, steel), mealsBefore = Kit.CountOnMap(map, meals);
        var fixedCase = ctx.Begin("refund.fixed-payload").Expect("steel", Frame(c.def, steel)).Expect("meals", mealPayload)
            .Expect("note", "the meals in the build cost are the payload and are refunded once");
        c.Destroy(DestroyMode.Deconstruct);
        ctx.Setup($"Developer destroyed {c.ThingID} with DestroyMode.Deconstruct");
        yield return Wait.Ticks(1);
        int steelGot = Kit.CountOnMap(map, steel) - steelBefore, mealsGot = Kit.CountOnMap(map, meals) - mealsBefore;
        fixedCase.Observe("steel", steelGot).Observe("meals", mealsGot).Observe("destroyed", c.Destroyed)
            .Check(c.Destroyed && steelGot == Frame(c.def, steel) && mealsGot == mealPayload, $"refunded {steelGot} Steel and {mealsGot} meals");

        steelBefore = Kit.CountOnMap(map, steel);
        var killed = ctx.Begin("refund.killed").Expect("steel", 0).Expect("destroyed", true);
        d.Kill();
        ctx.Setup($"Developer killed {d.ThingID} (Thing.Kill)");
        yield return Wait.Ticks(1);
        int killedSteel = Kit.CountOnMap(map, steel) - steelBefore;
        killed.Observe("steel", killedSteel).Observe("destroyed", d.Destroyed).Check(d.Destroyed && killedSteel == 0, $"{killedSteel} Steel appeared after the container was killed");

        // ---- Player workflow: deconstruct designation ------------------------------------------------------------------
        var e = Kit.Place(ctx, CargoKit.StuffContainer, At(2, 12), Rot4.North, steel);
        yield return Wait.Ticks(1);
        int ePayload = CargoKit.Comp(e).RemainingPayloadCount;
        var builder = Kit.Worker(ctx, At(10, 18), WorkTypeDefOf.Construction, SkillDefOf.Construction);
        map.designationManager.AddDesignation(new Designation(e, DesignationDefOf.Deconstruct));
        ctx.Setup($"Developer added a Deconstruct designation to {e.ThingID} (faction {e.Faction?.Name ?? "none"})");
        steelBefore = Kit.CountOnMap(map, steel);
        int expected = Frame(e.def, steel) + ePayload;
        var wf = ctx.Begin("refund.workflow").Subject(builder).Expect("steel", expected);
        bool started = false;
        yield return Wait.Until(() => e.Destroyed, 8000, Kit.All(Kit.KeepRested(builder),
            () => started |= builder.CurJobDef == JobDefOf.Deconstruct));
        int got = Kit.CountOnMap(map, steel) - steelBefore;
        wf.Observe("steel", got).Observe("destroyed", e.Destroyed).Observe("jobStarted", started).Observe("timedOut", ctx.TimedOut);
        if (ctx.TimedOut && !started)
            wf.WorkflowInconclusive("builder never started deconstruction in 8000 ticks",
                (e.Faction == Faction.OfPlayer, "the container belongs to the player"),
                (builder.Spawned && !builder.Downed, "builder is up"),
                (builder.CanReach(e, Verse.AI.PathEndMode.Touch, Danger.Deadly), "builder can reach the container"));
        else wf.Check(e.Destroyed && got == expected, $"destroyed {e.Destroyed}; {got} Steel refunded, expected {expected}");
    }

    // Deconstructs a container directly and compares the Steel that appears with the expected refund.
    private static Wait Deconstruct(BatchContext ctx, Thing container, ThingDef item, string id, int expected)
    {
        var map = ctx.Map;
        int before = Kit.CountOnMap(map, item);
        var stacks = Kit.StackIds(map, item);
        var scope = ctx.Begin(id).Expect(item.defName, expected).Expect("maxStack", item.stackLimit);
        container.Destroy(DestroyMode.Deconstruct);
        ctx.Setup($"Developer destroyed {container.ThingID} with DestroyMode.Deconstruct");
        int got = Kit.CountOnMap(map, item) - before;
        var fresh = Kit.NewStacks(map, item, stacks).ToList();
        int biggest = fresh.Count == 0 ? 0 : fresh.Max(t => t.stackCount);
        scope.Observe(item.defName, got).Observe("newStacks", fresh.Count).Observe("largestNewStack", biggest).Observe("destroyed", container.Destroyed)
            .Check(container.Destroyed && got == expected && biggest <= item.stackLimit, $"refunded {got} {item.defName} (expected {expected}), largest new stack {biggest}");
        return Wait.Ticks(1);
    }
}
