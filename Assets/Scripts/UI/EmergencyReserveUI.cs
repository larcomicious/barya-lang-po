using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EmergencyReserveUI : MonoBehaviour
{
    // [Header("Buttons")]
    // [SerializeField] private Button reserve0Button;
    // [SerializeField] private Button reserve500Button;
    // [SerializeField] private Button reserve1000Button;
    // [SerializeField] private Button reserve2000Button;

    // [Header("Selection")]
    // [SerializeField] private GameObject reserve0Selected;
    // [SerializeField] private GameObject reserve500Selected;
    // [SerializeField] private GameObject reserve1000Selected;
    // [SerializeField] private GameObject reserve2000Selected;

    // private PlanningState planningState;

    // public void Initialize(PlanningState state)
    // {
    //     planningState = state;

    //     reserve0Button.onClick.AddListener(() => SetReserve(0));
    //     reserve500Button.onClick.AddListener(() => SetReserve(500));
    //     reserve1000Button.onClick.AddListener(() => SetReserve(1000));
    //     reserve2000Button.onClick.AddListener(() => SetReserve(2000));

    //     Refresh();
    // }

    // public void Refresh()
    // {
    //     if (planningState == null)
    //         return;

    //     WeeklyPlan plan = planningState.GetPlan();

    //     if (plan == null)
    //         return;

    //     UpdateSelection(plan.EmergencyReserve);
    // }

    // private void SetReserve(int amount)
    // {
    //     planningState.SetEmergencyReserve(amount);
    // }

    // private void UpdateSelection(int amount)
    // {
    //     reserve0Selected.SetActive(amount == 0);
    //     reserve500Selected.SetActive(amount == 500);
    //     reserve1000Selected.SetActive(amount == 1000);
    //     reserve2000Selected.SetActive(amount == 2000);
    // }

    // public void Cleanup()
    // {
    //     reserve0Button.onClick.RemoveAllListeners();
    //     reserve500Button.onClick.RemoveAllListeners();
    //     reserve1000Button.onClick.RemoveAllListeners();
    //     reserve2000Button.onClick.RemoveAllListeners();

    //     planningState = null;
    // }
}