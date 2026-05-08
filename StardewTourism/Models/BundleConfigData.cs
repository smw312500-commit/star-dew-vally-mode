using System.Collections.Generic;

namespace StardewTourism.Models;

public sealed class BundleConfigData
{
    public Dictionary<string, BundleDefinitionData> Bundles { get; set; } = new();
}

public sealed class BundleDefinitionData
{
    public List<BundleRequirementData> Requirements { get; set; } = new();
}

public sealed class BundleRequirementData
{
    public string ProgressKey { get; set; } = "";
    public string ItemId { get; set; } = "";
    public int Target { get; set; }
}
