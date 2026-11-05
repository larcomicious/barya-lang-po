using System;

[Serializable]
public class JeepneyPlan
{
    public string JeepneyId;
    public DriverAgreement Agreement;
    public MaintenanceTier MaintenanceTier;

    // Permanently lost vehicles do not incur maintenance costs.
    public bool IsMaintenanceApplicable;

    public JeepneyPlan(
        string jeepneyId,
        DriverAgreement agreement,
        MaintenanceTier maintenanceTier,
        bool isMaintenanceApplicable
    )
    {
        JeepneyId = jeepneyId;
        Agreement = agreement;
        MaintenanceTier = maintenanceTier;
        IsMaintenanceApplicable = isMaintenanceApplicable;
    }

    public int GetMaintenanceCost()
    {
        if (!IsMaintenanceApplicable)
            return 0;

        switch (MaintenanceTier)
        {
            case MaintenanceTier.Minimal:
                return 500;

            case MaintenanceTier.Basic:
                return 750;

            case MaintenanceTier.Standard:
                return 1000;

            case MaintenanceTier.Preventative:
                return 1500;

            default:
                return 0;
        }
    }
}