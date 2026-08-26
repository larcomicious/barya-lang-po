using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BudgetRow : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text jeepNameText;
    // [SerializeField] private Slider slider;
    [SerializeField] private Button[] maintenanceButtons;
    [SerializeField] private TMP_Text selectedBudgetText;

    public MaintenanceTier SelectedTier { get; private set; }

    public TMP_Dropdown driverAgreementDropdown;
    public TMP_Dropdown operationBudgetDropdown;

    public Jeepney Jeep { get; private set; }

    // public int SelectedBudget => (int)slider.value;

    public void Initialize(Jeepney assignedJeep)
    {
        Jeep = assignedJeep;

        jeepNameText.text = Jeep.Name;

        // slider.value = Jeep.OperatingBudget;

        SelectedTier = Jeep.MaintenanceTier;

        RefreshDisplay();
        SetupButtons();

        // UpdateDisplay(slider.value);

        // slider.onValueChanged.AddListener(UpdateDisplay); // listen to change in slider
        // driverAgreementDropdown.onValueChanged.AddListener(AssignDriverAgreement); // listen to change in dropdown
    }

    private void RefreshDisplay()
    {
        // selectedBudgetText.text = $"{GetTierName(SelectedTier)} — ₱{GetTierCost(SelectedTier):N0}";
    }

    private void SetupButtons()
    {
        for (int i = 0; i < maintenanceButtons.Length; i++)
        {
            int index = i;

            maintenanceButtons[i].onClick.RemoveAllListeners();
            maintenanceButtons[i].onClick.AddListener(() => SelectMaintenanceTier(index)
            );
        }
    }

    private void SelectMaintenanceTier(int index)
    {
        SelectedTier = (MaintenanceTier)index;

        RefreshDisplay();
    }



    // public void Save()
    // {
    //     jeep.OperatingBudget = (int)slider.value;
    // }
}