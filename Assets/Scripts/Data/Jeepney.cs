public enum JeepCondition
{
    Excellent, 
    Good, 
    Fair, 
    Poor, 
    Critical
}

public enum JeepOperationBudget
{
    Low,
    Medium,
    High
}

[System.Serializable]
public class Jeepney // data container for jeepney
{
    public string Id;
    public string Name;
    public int OperatingBudget;
    public JeepOperationBudget BudgetLevel;

    public float ConditionValue { get; private set; }
    public float ConditionWearMultiplier;
    public JeepCondition Condition
    {
        get
        {
            if (ConditionValue > 80f) return JeepCondition.Excellent;
            if (ConditionValue > 60f) return JeepCondition.Good;
            if (ConditionValue > 40f) return JeepCondition.Fair;
            if (ConditionValue > 20f) return JeepCondition.Poor;
            return JeepCondition.Critical;
        }
    }

    public Driver AssignedDriver;

    public float EarningsChance;
    public int EarningsVarianceMin;
    public int EarningsVarianceMax;

    public int CurrentEarnings { get; private set; }


    public Jeepney(string id, string name)
    {
        Id = id;
        Name = name;

        OperatingBudget = 500;
        BudgetLevel = JeepOperationBudget.Medium;

        // Condition = JeepCondition.Good;

        EarningsChance = 1.0f;

        CurrentEarnings = 0;

        ConditionWearMultiplier = 2.5f;

        EarningsVarianceMin = -5;
        EarningsVarianceMax = 5;

        ConditionValue = 100f;
    }

    public void GenerateIncome()
    {
        float randomFactor = UnityEngine.Random.Range(0, 10);

        if (randomFactor/10.0f <= EarningsChance)
        {
            CurrentEarnings += 60 + UnityEngine.Random.Range(EarningsVarianceMin, EarningsVarianceMax); // base fare of 60 with some random variation
        }
    }

    public int PayOutEarnings()
    {
        int Earnings = CurrentEarnings;
        CurrentEarnings = 0; 
        
        return Earnings;
    }

    public void DegradeJeep()
    {
        if (ConditionValue > 0f)
        {
            // randomFactor can determine severity, scaled by your DegradeChance modifier
            float randomRoll = UnityEngine.Random.Range(1f, 5f);
            float damage = randomRoll * ConditionWearMultiplier;

            // Subtract from the value, clamped between 0 and 100
            ConditionValue = UnityEngine.Mathf.Clamp(ConditionValue - damage, 0f, 100f);
        }

        // Condition = (JeepCondition)(ConditionValue/5);
    }

    // for events
    public void SetConditionValue(int value)
    {
        ConditionValue = UnityEngine.Mathf.Clamp(value, 0f, 100f);
    }

    public void ChangeConditionBy(float amount)
    {
        ConditionValue = UnityEngine.Mathf.Clamp(ConditionValue + amount, 0f, 100f);
    }
}
