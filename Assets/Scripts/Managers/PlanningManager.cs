using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class PlanningManager : MonoBehaviour
{
    // [SerializeField] private Slider jeepney1Slider;
    // [SerializeField] private Slider jeepney2Slider;
    // [SerializeField] private Slider jeepney3Slider;

    [SerializeField] private GameManager gameManager;
    [SerializeField] private List<BudgetRow> budgetRows;

    [SerializeField] private TMP_Text capitalText;
    [SerializeField] private TMP_Text weekText;
    
    private MaintenanceOption maintenanceOption;
    // private int currentWeekMaintenanceCost;
    // [SerializeField] private UIManager uiManager;
    
    public void Initialize()
    {
        for (int i = 0; i < budgetRows.Count; i++)
        {
            budgetRows[i].Initialize(gameManager.Fleet[i]);
        }
    }

    public void StartPlanning()
    {
        UpdateHeader();
    }

    // public void OnConfirmPlan(int startingCapital, int totalCost)
    // {
    //     foreach (BudgetRow row in budgetRows)
    //     {
    //         row.Jeep.OperatingBudget = row.SelectedBudget; // only save selected budget after confirming
    //         row.Jeep.AssignedDriver.Agreement = AssignDriverAgreement(row.driverAgreementDropdown.value); // save selected driver agreement

    //         // change variables
    //         if (row.Jeep.AssignedDriver.Agreement == DriverAgreement.PushCollections)
    //         {
    //             row.Jeep.DegradeChance = 0.3f;
    //             row.Jeep.EarningsVarianceMin = 5;
    //             row.Jeep.EarningsVarianceMax = 20;
    //         }
    //         else if (row.Jeep.AssignedDriver.Agreement == DriverAgreement.ProtectJeep)
    //         {
    //             row.Jeep.DegradeChance = 0.05f;
    //             row.Jeep.EarningsVarianceMin = -15;
    //             row.Jeep.EarningsVarianceMax = 0;
    //         }

    //         totalCost += row.Jeep.OperatingBudget;
    //     }

    //     // int startingCapital = gameManager.Capital; 
    //     gameManager.ChangeCapital(-totalCost);
    //     Debug.Log($"total cost: {totalCost} deducted, capital: {gameManager.Capital}");

    //     // debug
    //     foreach (var jeep in gameManager.Fleet)
    //     {
    //         Debug.Log($"Jeepney {jeep.Name} has an operating budget of {jeep.OperatingBudget}");
    //         Debug.Log($"Jeepney {jeep.Name} has a driver agreement of {jeep.AssignedDriver.Agreement}");
    //     }
    //     // currentWeekMaintenanceCost = totalCost;
    //     Debug.Log($"Current week maintenance cost: {totalCost}");
    //     gameManager.OnPlanningConfirmed(startingCapital, totalCost);
    // }
    public void UpdateHeader()
    {
        // weekText.text = $"Week {gameManager.CurrentWeek}";
        // capitalText.text = $"Captial: ₱{gameManager.Capital}";
    }

    public void OnConfirmPlan()
    {
        // int totalCost = 0;

        // foreach (BudgetRow row in budgetRows)
        // {
        //     row.Jeep.SetMaintenanceTier(row.SelectedTier); // save selected maintenance tier
        //     row.Jeep.AssignedDriver.Agreement = AssignDriverAgreement(row.driverAgreementDropdown.value); // save selected driver agreement
        //     // row.Jeep.OperatingBudget = row.SelectedBudget;

        //     // row.Jeep.AssignedDriver.Agreement = AssignDriverAgreement(row.driverAgreementDropdown.value);
        //     // row.Jeep.BudgetLevel = AssignOperationBudget(row.operationBudgetDropdown.value);
            
            
        //     // if (row.Jeep.AssignedDriver.Agreement == DriverAgreement.PushCollections)
        //     // {
        //     //     row.Jeep.ConditionWearMultiplier = 5.0f;
        //     //     row.Jeep.EarningsVarianceMin = 5;
        //     //     row.Jeep.EarningsVarianceMax = 20;
        //     // }
        //     // else if (row.Jeep.AssignedDriver.Agreement == DriverAgreement.ProtectJeep)
        //     // {
        //     //     row.Jeep.ConditionWearMultiplier = 0.5f;
        //     //     row.Jeep.EarningsVarianceMin = -15;
        //     //     row.Jeep.EarningsVarianceMax = 0;
        //     // }

        //     // totalCost += row.Jeep.OperatingBudget;
        // }

        // int startingCapital = gameManager.Capital;

        // gameManager.ChangeCapital(-totalCost);

        // Debug.Log($"Maintenance cost: ₱{totalCost}");
        // Debug.Log($"Capital after planning: ₱{gameManager.Capital}");

        // gameManager.OnPlanningConfirmed(startingCapital, totalCost);
    }

    private DriverAgreement AssignDriverAgreement(int index)
    {
        // Debug.Log($"Assigning driver agreement for {Jeep.AssignedDriver.Name} to index {index}");
        switch (index)
        {
            case 0:
                return DriverAgreement.Balanced;
            case 1:
                return DriverAgreement.PushCollections;
            case 2:
                return DriverAgreement.ProtectJeep;
            default:
                return DriverAgreement.Balanced;

        }
    }

    // private JeepOperationBudget AssignOperationBudget(int index)
    // {
    //     switch (index)
    //     {
    //         case 0:
    //             return JeepOperationBudget.Low;
    //         case 1:
    //             return JeepOperationBudget.Medium;
    //         case 2:
    //             return JeepOperationBudget.High;
    //         default:
    //             return JeepOperationBudget.Medium;

    //     }
    // }
}
