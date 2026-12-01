using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SimulationJeepneyProfileUI : MonoBehaviour
{
    [Header("Vehicle Information")]
    [SerializeField] private TMP_Text jeepneyNameText;
    [SerializeField] private TMP_Text operationalStatusText;
    [SerializeField] private TMP_Text conditionText;
    [SerializeField] private Slider conditionSlider;
    [SerializeField] private TMP_Text dailyBoundaryText;
    [SerializeField] private TMP_Text maintenanceTierText;

    [Header("Driver Information")]
    [SerializeField] private TMP_Text driverNameText;
    [SerializeField] private TMP_Text fatigueText;
    [SerializeField] private TMP_Text trustText;
    [SerializeField] private Slider fatigueSlider;
    [SerializeField] private TMP_Text agreementText;

    [Header("Controls")]
    [SerializeField] private Button closeButton;

    private Jeepney currentJeepney;

    public void Initialize()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(Hide);
            closeButton.onClick.AddListener(Hide);
        }

        Hide();
    }

    public void Show(Jeepney jeepney)
    {
        if (jeepney == null)
            return;

        currentJeepney = jeepney;

        gameObject.SetActive(true);
        // transform.SetAsLastSibling();

        Refresh();
    }

    public void Hide()
    {
        currentJeepney = null;
        gameObject.SetActive(false);
    }

    public void Refresh()
    {
        if (currentJeepney == null)
            return;

        RefreshVehicleInformation();
        RefreshDriverInformation();
    }

    private void RefreshVehicleInformation()
    {
        jeepneyNameText.text = currentJeepney.Name;

        // Operating status
        if (!currentJeepney.CanReturnToService)
        {
            operationalStatusText.text = "OUT OF SERVICE";
        }
        else if (!currentJeepney.CanOperateToday)
        {
            operationalStatusText.text = "NOT OPERATING";
        }
        else
        {
            operationalStatusText.text = "OPERATING";
        }

        // Condition
        conditionText.text =
            $"{currentJeepney.Condition} " +
            $"({currentJeepney.ConditionValue:0}/100)";

        if (conditionSlider != null)
        {
            conditionSlider.value = Mathf.Clamp01(
                currentJeepney.ConditionValue / 100f
            );
        }

        // Daily financial and maintenance information
        dailyBoundaryText.text =
            $"₱{currentJeepney.DailyBoundary:N0} per day";

        maintenanceTierText.text =
            currentJeepney.MaintenanceTier.ToString();
    }

    private void RefreshDriverInformation()
    {
        Driver driver = currentJeepney.AssignedDriver;

        if (driver == null)
        {
            driverNameText.text = "NO ASSIGNED DRIVER";
            fatigueText.text = "—";
            trustText.text = "—";
            agreementText.text = "—";

            if (fatigueSlider != null)
                fatigueSlider.value = 0f;

            return;
        }

        driverNameText.text = driver.Name;

        fatigueText.text = $"{driver.Fatigue}";
        trustText.text = $"{driver.Trust}";


        if (fatigueSlider != null)
            fatigueSlider.value = Mathf.Clamp01(driver.Fatigue / 100f);

        agreementText.text = driver.Agreement.ToString();
    }

    public void Cleanup()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(Hide);
    }
}