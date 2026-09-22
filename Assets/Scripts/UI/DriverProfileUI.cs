using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DriverProfileUI : MonoBehaviour
{
    [Header("Driver Information")]
    [SerializeField] private TMP_Text driverNameText;
    [SerializeField] private TMP_Text trustText;
    [SerializeField] private TMP_Text fatigueText;

    [Header("Vehicle Information")]
    [SerializeField] private TMP_Text jeepneyNameText;
    [SerializeField] private TMP_Text conditionText;

    [Header("Agreement Buttons")]
    [SerializeField] private Button protectButton;
    [SerializeField] private Button balancedButton;
    [SerializeField] private Button pushButton;

    [Header("Agreement Selection")]
    [SerializeField] private GameObject protectSelected;
    [SerializeField] private GameObject balancedSelected;
    [SerializeField] private GameObject pushSelected;
    [SerializeField] private JeepneyAvailabilityUI availabilityUI;
    private PlanningState planningState;
    private Jeepney selectedJeepney;

    public void Initialize(PlanningState state)
    {
        planningState = state;

        BindButtons();
        Hide();
    }

    public void ShowJeepney(Jeepney jeepney)
    {
        if (jeepney == null)
            return;

        selectedJeepney = jeepney;

        gameObject.SetActive(true);

        availabilityUI?.Bind(jeepney);

        Refresh();
    }

    public void Hide()
    {
        gameObject.SetActive(false);
        selectedJeepney = null;
    }

    public void Refresh()
    {
        if (selectedJeepney == null || planningState == null)
            return;

        Driver driver = selectedJeepney.AssignedDriver;

        if (driver == null)
        {
            jeepneyNameText.text = selectedJeepney.Name;
            driverNameText.text = "NO DRIVER";
            trustText.text = "TRUST —";
            fatigueText.text = "FATIGUE —";
            conditionText.text = $"CONDITION {selectedJeepney.Condition}";
            protectButton.interactable = false;
            balancedButton.interactable = false;
            pushButton.interactable = false;
            return;
        }

        WeeklyPlan plan = planningState.GetPlan();

        if (plan == null)
            return;

        JeepneyPlan jeepneyPlan =
            plan.GetPlanForJeepney(selectedJeepney.Id);

        if (jeepneyPlan == null)
        {
            Debug.LogError(
                $"DriverProfileUI: No weekly plan found for {selectedJeepney.Name}."
            );

            return;
        }

        driverNameText.text = driver.Name;
        jeepneyNameText.text = selectedJeepney.Name;

        trustText.text = $"TRUST:  {driver.Trust}";

        // Fatigue is not implemented yet, so temporarily display 0.
        // replace this when Driver gets its Fatigue property.
        fatigueText.text = "FATIGUE:  0";

        conditionText.text = $"CONDITION:  {selectedJeepney.Condition}";

        UpdateAgreementSelection(jeepneyPlan.Agreement);
    }

    private void BindButtons()
    {
        protectButton.onClick.AddListener(() => SetAgreement(DriverAgreement.ProtectJeep));
        balancedButton.onClick.AddListener(() => SetAgreement(DriverAgreement.Balanced));
        pushButton.onClick.AddListener(() => SetAgreement(DriverAgreement.PushCollections));
    }

    private void SetAgreement(DriverAgreement agreement)
    {
        if (selectedJeepney == null || planningState == null || !selectedJeepney.IsAvailable)
        {
            availabilityUI?.Bind(selectedJeepney);
            return;
        }

        planningState.SetAgreement(selectedJeepney.Id,agreement);
    }

    private void UpdateAgreementSelection(DriverAgreement agreement)
    {
        protectSelected.SetActive(agreement == DriverAgreement.ProtectJeep);

        balancedSelected.SetActive(agreement == DriverAgreement.Balanced);

        pushSelected.SetActive(agreement == DriverAgreement.PushCollections);
    }

    private void OnDestroy()
    {
        if (protectButton != null)
        {
            protectButton.onClick.RemoveAllListeners();
            balancedButton.onClick.RemoveAllListeners();
            pushButton.onClick.RemoveAllListeners();
        }
    }
}