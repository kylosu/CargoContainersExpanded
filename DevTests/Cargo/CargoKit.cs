using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace CargoContainersExpanded.DevTests;

// Cargo-specific helpers. Reads go through the mod's public surface (CompExtractableContainer, CargoExtractionUtility) or vanilla.
public static class CargoKit
{
    public const string RecipePrefix = "FT_ExtractCargo_";
    public const string StuffContainer = "FT_CargoContainer", HalfContainer = "FT_CargoContainerHalf", MealContainer = "FT_CargoContainerMeal";
    public const string Fridge = "FT_RefrigeratedContainer";
    public static readonly int[] BatchSizes = { 1, 25, 100 };

    public static CompExtractableContainer Comp(Thing container) =>
        container.TryGetComp<CompExtractableContainer>() ?? throw new SetupException(container.def.defName + " has no CompExtractableContainer");

    public static RecipeDef Recipe(ThingDef payload, int batch) =>
        DefDatabase<RecipeDef>.GetNamedSilentFail(RecipePrefix + payload.defName + "_" + batch);

    // One extraction through the mod's real product path: vanilla GenRecipe.MakeRecipeProducts, which the mod postfixes to clamp
    // products to the payload. The products are counted and discarded unspawned. No job runs, so the recipe worker's
    // Notify_IterationCompleted (finalization) is not called; callers that need it call CompleteExtractionIteration and disclose it.
    public static int Extract(BatchContext ctx, Thing container, RecipeDef recipe, Pawn worker, List<Thing> keep = null)
    {
        var products = GenRecipe.MakeRecipeProducts(recipe, worker, new List<Thing>(), null, (IBillGiver)container).ToList();
        int total = products.Sum(p => p.stackCount);
        foreach (var p in products)
        {
            if (keep != null) keep.Add(p);
            else if (!p.Destroyed) p.Destroy();
        }
        ctx.Setup($"Developer ran GenRecipe.MakeRecipeProducts for {recipe.defName} on {container.ThingID} without a job: {total} {string.Join("/", products.Select(p => p.def.defName).Distinct())} produced (unspawned{(keep == null ? ", then discarded" : "")})");
        return total;
    }

    public static Bill_Production AddBill(BatchContext ctx, Thing container, RecipeDef recipe)
    {
        var bill = new Bill_Production(recipe);
        ((IBillGiver)container).BillStack.AddBill(bill);
        bool added = ((IBillGiver)container).BillStack.Bills.Contains(bill);
        ctx.Setup($"Developer added bill {recipe.defName} (repeat {bill.repeatMode?.defName} x{bill.repeatCount}) to {container.ThingID}: {(added ? "accepted" : "rejected")}");
        return added ? bill : null;
    }

    // Is this colonist currently doing a bill on the container?
    public static bool DoingBillOn(Pawn pawn, Thing container) =>
        pawn?.CurJob is { } job && job.def == JobDefOf.DoBill && job.targetA.Thing == container;
}
