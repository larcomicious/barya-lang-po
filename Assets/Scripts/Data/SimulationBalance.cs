public static class SimulationBalance // prototype class for testing values
{
    public static int GetBaseDailyIncome() // before boundary
    {
        return 700;
    }

    public static int GetBaseDailyBoundary()
    {
        // Default boundary retained for newly created jeepneys before
        // the first operating day's calendar value is applied.
        return 500;
    }

    public static int GetDailyBoundary(bool isWeekendOrHoliday)
    {
        return isWeekendOrHoliday ? 500 : 650;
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

    public static float GetConditionIncomeMultiplier(float condition)
    {
        if (condition > 80f)
            return 1.00f;

        if (condition > 60f)
            return 0.95f;

        if (condition > 40f)
            return 0.90f;

        if (condition > 20f)
            return 0.80f;

        return 0.65f;
    }

    public static float GetFatigueIncomeMultiplier(int fatigue)
    {
        if (fatigue >= 80)
            return 0.80f;

        if (fatigue >= 60)
            return 0.90f;

        if (fatigue >= 40)
            return 0.97f;

        return 1.00f;
    }
}