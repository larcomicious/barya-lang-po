using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BudgetRow : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text jeepNameText;
    [SerializeField] private Slider slider;
    [SerializeField] private TMP_Text valueDisplay;
    public TMP_Dropdown driverAgreementDropdown;
    public TMP_Dropdown operationBudgetDropdown;

    public Jeepney Jeep { get; private set; }

    public int SelectedBudget => (int)slider.value;

    public void Initialize(Jeepney assignedJeep)
    {
        Jeep = assignedJeep;

        jeepNameText.text = Jeep.Name;

        slider.value = Jeep.OperatingBudget;


        UpdateDisplay(slider.value);

        slider.onValueChanged.AddListener(UpdateDisplay); // listen to change in slider
        // driverAgreementDropdown.onValueChanged.AddListener(AssignDriverAgreement); // listen to change in dropdown
    }

    private void UpdateDisplay(float value)
    {
        valueDisplay.text = $"Budget: ₱{value:0}";
    }



    // public void Save()
    // {
    //     jeep.OperatingBudget = (int)slider.value;
    // }
}