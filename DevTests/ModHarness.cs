using System;
using System.Collections.Generic;
using RimWorldDevTests;

namespace CargoContainersExpanded.DevTests;

// Everything the shared harness needs to know about this mod. Keep in step with devtests.json (launcher config).
public sealed class ModHarness : HarnessSettings
{
    public override string DisplayName => "Cargo Containers Expanded";
    public override string ArgPrefix => "cce";
    public override string PackageId => "kylemhb.cargocontainerexpanded";
    public override Type ProductionType => typeof(CargoContainersBootstrap);
    // Kept from the first runs (2026-11-08) so earlier evidence stays in one folder.
    public override string EvidenceFolder => "CargoContainersTests";
    public override string ErrorMarker => "Cargo Containers Expanded";
    // Mirrors deploy.ps1.
    public override string[] RuntimeFolders => new[] { "About", "Assemblies", "1.6", "Languages", "Textures" };

    public override IEnumerable<Batch> CreateBatches() => new Batch[]
    {
        new StartupBatch(), new ExtractionBatch(), new RefundsBatch(), new RefrigerationBatch(), new PersistenceBatch(), new MedievalBatch(),
    };

    public override IEnumerable<string> RunAll => new[] { "cce-startup", "cce-extraction", "cce-refunds", "cce-refrigeration", "cce-persistence", "cce-medieval" };
}
