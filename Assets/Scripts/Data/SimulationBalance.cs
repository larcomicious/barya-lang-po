public static class SimulationBalance // prototype class for testing values
{
    public static int GetBaseDailyIncome() // before boundary
    {
        return 700;
    }

    public static int GetBaseDailyBoundary()
    {
        return 500;
    }
    public static float GetIncomeMultiplier(DriverAgreement agreement)
    {
        switch (agreement)
        {
            case DriverAgreement.PushCollections:
                return 1.20f;

            case DriverAgreement.Balanced:
                return 1.00f;

            case DriverAgreement.ProtectJeep:
                return 0.85f;

            default:
                return 1.00f;
        }
    }

    public static int GetDailyFatigue(DriverAgreement agreement)
    {
        switch (agreement)
        {
            case DriverAgreement.PushCollections:
                return 12;

            case DriverAgreement.Balanced:
                return 7;

            case DriverAgreement.ProtectJeep:
                return 4;

            default:
                return 7;
        }
    }

    public static float GetDriverWearMultiplier(DriverAgreement agreement)
    {
        switch (agreement)
        {
            case DriverAgreement.PushCollections:
                return 1.25f;

            case DriverAgreement.Balanced:
                return 1.00f;

            case DriverAgreement.ProtectJeep:
                return 0.75f;

            default:
                return 1.00f;
        }
    }

    public static float GetFatigueRiskMultiplier(int fatigue)
    {
        if (fatigue >= 80)
            return 2.0f;

        if (fatigue >= 60)
            return 1.5f;

        if (fatigue >= 40)
            return 1.15f;

        return 1.0f;
    }

    public static float GetJeepneyDegradeChance(DriverAgreement agreement)
    {
        switch (agreement)
        {
            case DriverAgreement.PushCollections:
                return 1.0f;

            case DriverAgreement.Balanced:
                return 0.80f;

            case DriverAgreement.ProtectJeep:
                return 0.50f;

            default:
                return 0.80f;
        }
    }
}