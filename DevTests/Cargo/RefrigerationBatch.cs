using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace CargoContainersExpanded.DevTests;

// Expected values: .scratch/developer-test-runner/expected-values.md, Refrigeration section (unapproved draft, 2026-11-08).
// Each container stands in its own enclosed, roofed room whose temperature the batch holds each tick (disclosed).
public class RefrigerationBatch : Batch
{
    private const int Window = 2500;
    private const float Warm = 30f, Frozen = -10f;

    public override string Id => "cce-refrigeration";
    public override int SegmentCount => 1;
    public override int MapSize => 100;

    public override IReadOnlyList<PlannedCase> Plan { get; } = new[]
    {
        "fridge.unpowered-duration", "fridge.powered-pauses", "fridge.unpowered-rots", "fridge.frozen", "fridge.rot-transfer",
    }.Select(id => new PlannedCase(id, Levels.Mechanical)).ToArray();

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var rice = Kit.Def("RawRice");
        Kit.Research(ctx, "Machining");
        Kit.RemoveStartingColonists(ctx);
        var area = Kit.Area(ctx, 30, 9);
        // Three 8x6 rooms; each 6x4 interior holds one 4x2 container in its middle, leaving a ring of air around it.
        var rooms = new List<Room>();
        var fridges = new List<Thing>();
        for (int i = 0; i < 3; i++)
        {
            var outer = new CellRect(area.minX + i * 10, area.minZ, 8, 6);
            rooms.Add(Kit.Room(ctx, outer));
            fridges.Add(Kit.Place(ctx, CargoKit.Fridge, new IntVec3(outer.minX + 3, 0, outer.minZ + 2), Rot4.North, rice));
        }
        var (powered, unpowered, frozen) = (fridges[0], fridges[1], fridges[2]);
        Kit.HoldPower(ctx, powered, true);
        Kit.HoldPower(ctx, unpowered, false);
        Kit.HoldPower(ctx, frozen, false);
        rooms = fridges.Select(f => f.InteractionCell.GetRoom(ctx.Map)).ToList();
        void HoldTemps()
        {
            if (rooms[0] != null) rooms[0].Temperature = Warm;
            if (rooms[1] != null) rooms[1].Temperature = Warm;
            if (rooms[2] != null) rooms[2].Temperature = Frozen;
        }
        ctx.Setup($"Developer holds room temperatures each tick: powered {Warm} C, unpowered {Warm} C, frozen {Frozen} C");
        HoldTemps();
        yield return Wait.Ticks(10, HoldTemps);

        var rot = fridges.Select(f => f.TryGetComp<CompRottable>()).ToList();
        bool roomsOk = rooms.All(r => r != null && !r.UsesOutdoorTemperature);
        // The container is an impassable building, so check that the temperature it reads is the held room temperature.
        var targets = new[] { Warm, Warm, Frozen };
        var read = fridges.Select(f => f.AmbientTemperature).ToList();
        bool tempsOk = read.Select((t, i) => System.Math.Abs(t - targets[i]) < 1f).All(x => x);
        if (!roomsOk || !tempsOk || rot.Any(r => r == null))
        {
            Kit.SkipRemaining(ctx, this, $"setup: enclosed rooms {roomsOk}; containers read {string.Join("/", read.Select(t => CaseScope.Format(t)))} C, held {string.Join("/", targets)} C; rottable comps {rot.Count(r => r != null)}/3", CoverageReasons.SetupFailed);
            yield break;
        }

        var looseRot = rice.GetCompProperties<CompProperties_Rottable>();
        int looseTicks = looseRot?.TicksToRotStart ?? 0;
        int fridgeTicks = rot[1].PropsRot.TicksToRotStart;
        ctx.Begin("fridge.unpowered-duration").Expect("ticksToRotStart", looseTicks * 2).Expect("rule", "2x the loose item's rot duration")
            .Observe("ticksToRotStart", fridgeTicks).Observe("looseRiceTicksToRotStart", looseTicks)
            .Check(looseTicks > 0 && fridgeTicks == looseTicks * 2, $"container rots in {fridgeTicks} ticks, loose rice in {looseTicks}");

        var start = rot.Select(r => r.RotProgress).ToList();
        string Problem()
        {
            if (fridges.Any(f => !f.Spawned)) return "a refrigerated container despawned";
            if (powered.TryGetComp<CompPowerTrader>().PowerOn != true) return "powered container lost power";
            if (rooms.Any(r => r.UsesOutdoorTemperature)) return "a room opened to the outdoors";
            return null;
        }
        yield return Wait.Ticks(Window, HoldTemps).While(Problem);
        var delta = rot.Select((r, i) => r.RotProgress - start[i]).ToList();

        ctx.Begin("fridge.powered-pauses").Expect("rotGained", 0).Observe("rotGained", delta[0]).Observe("temperature", powered.AmbientTemperature)
            .Check(delta[0] == 0f, $"powered container gained {delta[0]} rot progress over {Window} ticks at {Warm} C");
        ctx.Begin("fridge.unpowered-rots").Expect("rotGainedAbove", 0).Observe("rotGained", delta[1]).Observe("temperature", unpowered.AmbientTemperature)
            .Check(delta[1] > 0f, $"unpowered container gained {delta[1]} rot progress over {Window} ticks at {Warm} C");
        ctx.Begin("fridge.frozen").Expect("rotGained", 0).Observe("rotGained", delta[2]).Observe("temperature", frozen.AmbientTemperature)
            .Check(delta[2] == 0f, $"frozen container gained {delta[2]} rot progress at {Frozen} C");

        // Rot transfer: half-rotted payload, then one mechanical batch-25 extraction.
        rot[1].RotProgress = rot[1].PropsRot.TicksToRotStart * 0.5f;
        ctx.Setup("Developer set the unpowered container's rot progress to 50%");
        var mech = Kit.Worker(ctx, area.Min + new IntVec3(29, 0, 8), WorkTypeDefOf.Crafting);
        mech.workSettings.SetPriority(WorkTypeDefOf.Crafting, 0);
        var products = new List<Thing>();
        CargoKit.Extract(ctx, unpowered, CargoKit.Recipe(rice, 25), mech, products);
        var pcts = products.Select(p => p.TryGetComp<CompRottable>()?.RotProgressPct ?? -1f).ToList();
        ctx.Begin("fridge.rot-transfer").Expect("productRotPct", 0.5f).Observe("productRotPct", string.Join(",", pcts.Select(p => CaseScope.Format(p))))
            .Observe("containerRotPct", rot[1].RotProgressPct)
            .Check(pcts.Count > 0 && pcts.All(p => Kit.Near(p, 0.5f, 0.005f)), "extracted rice rot " + string.Join(",", pcts));
        foreach (var p in products) if (!p.Destroyed) p.Destroy();
    }
}
