using System;

[Serializable]
public class JeepneyPlan
{
    public string JeepneyId;
    public DriverAgreement Agreement;
    public MaintenanceTier MaintenanceTier;

    public JeepneyPlan(
        string jeepneyId,
        DriverAgreement agreement,
        MaintenanceTier maintenanceTier)
    {
        JeepneyId = jeepneyId;
        Agreement = agreement;
        MaintenanceTier = maintenanceTier;
    }

    public int GetMaintenanceCost()
    {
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