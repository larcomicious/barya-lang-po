using UnityEngine;
using System.Collections.Generic;

public class PlanningManager : MonoBehaviour
{
    // [SerializeField] private Slider jeepney1Slider;
    // [SerializeField] private Slider jeepney2Slider;
    // [SerializeField] private Slider jeepney3Slider;

    [SerializeField] private List<BudgetRow> budgetRows;
    [SerializeField] private GameManager gameManager;
    // [SerializeField] private UIManager uiManager;
    
    void Start()
    {
        InitializePlanningUI();
    }

    private void InitializePlanningUI()
    {
        for (int i = 0; i < budgetRows.Count; i++)
        {
            budgetRows[i].Initialize(gameManager.Fleet[i]);
        }
    }

    public void OnConfirmPlan()
    {
        foreach (BudgetRow row in budgetRows)
        {
            row.Jeep.OperatingBudget = row.SelectedBudget; // only save selected budget after confirming
        }

        // debug
        foreach (var jeep in gameManager.Fleet)
        {
            Debug.Log($"Jeepney {jeep.Name} has an operating budget of {jeep.OperatingBudget}");
        }

        gameManager.OnPlanningConfirmed();
        // gameManager.ChangePhase(GamePhase.Simulation);
        // uiManager.ShowSimulation();
    }

}
