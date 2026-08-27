public enum MaintenanceTier
{
    Minimal,
    Basic,
    Standard,
    Preventative
}

[System.Serializable]
public class MaintenanceOption
{
    public MaintenanceTier Tier { get; }
    public int Cost { get; }
    public string Description { get; }

    public MaintenanceOption(MaintenanceTier tier, int cost, string description)
    {
        Tier = tier;
        Cost = cost;
        Description = description;
    }
}
