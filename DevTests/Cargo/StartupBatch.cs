using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace CargoContainersExpanded.DevTests;

// Expected values: .scratch/developer-test-runner/expected-values.md, Startup section (unapproved draft, 2026-11-08).
public class StartupBatch : Batch
{
    private const string Owner = "KyleMHB.CargoContainersExpanded";
    private static readonly Dictionary<int, float> WorkByBatch = new() { [1] = 180f, [25] = 540f, [100] = 900f };

    public override string Id => "cce-startup";
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan { get; } = new[]
    {
        "startup.patches", "startup.no-errors", "startup.recipes.batches", "startup.recipes.work", "startup.fixed-container-recipes",
        "startup.stuff-container-recipes", "startup.workgiver", "startup.refrigerated.rawrice", "startup.refrigerated.exclusions",
        "startup.translations",
    }.Select(id => new PlannedCase(id, Levels.Mechanical)).ToArray();

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(1);

        var targets = new (string label, System.Reflection.MethodBase method)[]
        {
            ("GenRecipe.MakeRecipeProducts", AccessTools.Method(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts))),
            ("StatExtension.GetStatValue", AccessTools.Method(typeof(StatExtension), nameof(StatExtension.GetStatValue))),
            ("CompPowerTrader.PowerOn getter", AccessTools.PropertyGetter(typeof(CompPowerTrader), nameof(CompPowerTrader.PowerOn))),
            ("WorkGiver_DoBill.JobOnThing", AccessTools.Method(typeof(WorkGiver_DoBill), nameof(WorkGiver_DoBill.JobOnThing))),
            ("BillStack.DoListing", AccessTools.Method(typeof(BillStack), nameof(BillStack.DoListing))),
            ("BillStack.AddBill", AccessTools.Method(typeof(BillStack), nameof(BillStack.AddBill))),
            ("Building_WorkTable.CurrentlyUsableForBills", AccessTools.Method(typeof(Building_WorkTable), nameof(Building_WorkTable.CurrentlyUsableForBills))),
        };
        var missing = targets.Where(t => t.method == null || Harmony.GetPatchInfo(t.method)?.Owners.Contains(Owner) != true).Select(t => t.label).ToList();
        ctx.Begin("startup.patches").Expect("owner", Owner).Expect("patched", targets.Length)
            .Observe("patched", targets.Length - missing.Count).Observe("missing", string.Join(", ", missing))
            .Check(missing.Count == 0, "not patched by " + Owner + ": " + string.Join(", ", missing));

        var errors = Log.Messages.Where(m => m.type == LogMessageType.Error && m.text != null && m.text.Contains("Cargo Containers Expanded"))
            .Select(m => m.text.Split('\n')[0]).Concat(StartupLog.ModErrors()).Distinct().ToList();
        ctx.Begin("startup.no-errors").Expect("errors", 0).Observe("errors", errors.Count)
            .Evidence("Scanned Verse.Log.Messages (capped queue) and errors logged after DevTests loaded")
            .Observe("first", errors.FirstOrDefault() ?? "none")
            .Check(errors.Count == 0, $"{errors.Count} error(s) name the mod: {string.Join(" | ", errors.Take(3))}");

        // One representative payload per stuff category and three fixed payloads, all vanilla Core.
        var payloads = new[] { "Steel", "WoodLog", "BlocksGranite", "Cloth", "Leather_Plain", "MealSurvivalPack", "Chemfuel", "RawRice" }
            .Select(Kit.DefOrNull).Where(d => d != null).ToList();
        var absent = new List<string>();
        var wrongWork = new List<string>();
        foreach (var payload in payloads)
            foreach (int batch in CargoKit.BatchSizes)
            {
                var recipe = CargoKit.Recipe(payload, batch);
                if (recipe == null) { absent.Add(CargoKit.RecipePrefix + payload.defName + "_" + batch); continue; }
                if (!Kit.Near(recipe.workAmount, WorkByBatch[batch], 0.01f) || recipe.products.Single().count != batch || recipe.products.Single().thingDef != payload)
                    wrongWork.Add($"{recipe.defName}: work {recipe.workAmount}, product {recipe.products.FirstOrDefault()?.count} {recipe.products.FirstOrDefault()?.thingDef?.defName}");
            }
        ctx.Begin("startup.recipes.batches").Expect("payloads", string.Join(",", payloads.Select(p => p.defName))).Expect("missing", 0)
            .Observe("missing", absent.Count).Observe("missingNames", string.Join(", ", absent))
            .Check(absent.Count == 0, "missing recipes: " + string.Join(", ", absent));
        ctx.Begin("startup.recipes.work").Expect("work1", 180).Expect("work25", 540).Expect("work100", 900)
            .Observe("mismatches", string.Join("; ", wrongWork))
            .Check(wrongWork.Count == 0, "recipes with unexpected work or products: " + string.Join("; ", wrongWork));

        var meal = Kit.Def(CargoKit.MealContainer);
        var mealExtraction = meal.AllRecipes.Where(r => r.defName.StartsWith(CargoKit.RecipePrefix)).Select(r => r.defName).ToList();
        var mealExpected = CargoKit.BatchSizes.Select(b => CargoKit.RecipePrefix + "MealSurvivalPack_" + b).ToList();
        ctx.Begin("startup.fixed-container-recipes").Expect("recipes", string.Join(",", mealExpected)).Observe("recipes", string.Join(",", mealExtraction))
            .Check(mealExtraction.OrderBy(x => x).SequenceEqual(mealExpected.OrderBy(x => x)), "survival meal container offers " + string.Join(", ", mealExtraction));

        // A spawned Steel container's filtered bill list (the list the bill menu shows).
        var area = Kit.Area(ctx, 8, 5);
        var steelContainer = Kit.Place(ctx, CargoKit.StuffContainer, area.Min + new IntVec3(2, 0, 2), Rot4.North, ThingDefOf.Steel);
        var filtered = CargoExtractionUtility.GetRecipesForBillGiver(steelContainer)?.Where(r => r.defName.StartsWith(CargoKit.RecipePrefix)).Select(r => r.defName).ToList() ?? new List<string>();
        var steelExpected = CargoKit.BatchSizes.Select(b => CargoKit.RecipePrefix + "Steel_" + b).ToList();
        ctx.Begin("startup.stuff-container-recipes").Expect("recipes", string.Join(",", steelExpected)).Observe("recipes", string.Join(",", filtered))
            .Check(filtered.OrderBy(x => x).SequenceEqual(steelExpected.OrderBy(x => x)), "Steel container's bill list offers " + string.Join(", ", filtered));

        var giver = DefDatabase<WorkGiverDef>.GetNamedSilentFail("FT_DoBillsExtractCargoContainers");
        var containers = DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.GetCompProperties<CompProperties_ExtractableContainer>() != null).ToHashSet();
        var givers = giver?.fixedBillGiverDefs?.ToHashSet() ?? new HashSet<ThingDef>();
        ctx.Begin("startup.workgiver").Expect("billGivers", containers.Count).Observe("billGivers", givers.Count)
            .Observe("onlyInGiver", string.Join(",", givers.Except(containers).Select(d => d.defName)))
            .Observe("onlyContainers", string.Join(",", containers.Except(givers).Select(d => d.defName)))
            .Check(giver != null && givers.SetEquals(containers), "work giver bill givers differ from the extractable container defs");

        var fridge = Kit.Def(CargoKit.Fridge);
        var rice = Kit.Def("RawRice");
        bool riceAllowed = GenStuff.AllowedStuffsFor(fridge).Contains(rice);
        ctx.Begin("startup.refrigerated.rawrice").Expect("riceAllowed", true).Expect("defaultStuff", "RawRice")
            .Observe("riceAllowed", riceAllowed).Observe("defaultStuff", fridge.defaultStuff?.defName)
            .Check(riceAllowed && fridge.defaultStuff == rice, $"RawRice allowed {riceAllowed}, default stuff {fridge.defaultStuff?.defName}");

        var excluded = new[] { ThingDefOf.Steel, ThingDefOf.Human.race?.corpseDef, Kit.DefOrNull("EggChickenUnfertilized"), ThingDefOf.MinifiedThing }.Where(d => d != null).ToList();
        var allowed = GenStuff.AllowedStuffsFor(fridge).ToHashSet();
        var wronglyAllowed = excluded.Where(allowed.Contains).Select(d => d.defName).ToList();
        ctx.Begin("startup.refrigerated.exclusions").Expect("excluded", string.Join(",", excluded.Select(d => d.defName))).Observe("allowedOfThose", string.Join(",", wronglyAllowed))
            .Check(wronglyAllowed.Count == 0, "allowed as refrigerated stuff: " + string.Join(", ", wronglyAllowed));

        var keys = new[] { "CCE_CargoPayload", "CCE_ExtractRecipeLabel", "CCE_PoweredRefrigerationActive" };
        var untranslated = keys.Where(k => !k.CanTranslate()).ToList();
        ctx.Begin("startup.translations").Expect("keys", string.Join(",", keys)).Observe("untranslated", string.Join(",", untranslated))
            .Observe("language", LanguageDatabase.activeLanguage?.folderName)
            .Check(untranslated.Count == 0, "keys without a translation: " + string.Join(", ", untranslated));
    }
}
