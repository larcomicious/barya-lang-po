using UnityEngine;
using UnityEngine.UI;

public class PlanningUI : MonoBehaviour
{
    [Header("Navigation")]
    [SerializeField] private Button fleetButton;
    [SerializeField] private Button financesButton;
    [SerializeField] private Button intelligenceButton;

    [Header("Actions")]
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button startWeekButton;
    [SerializeField] private Button backButton;

    [Header("Pages")]
    [SerializeField] private GameObject fleetPage;
    [SerializeField] private GameObject financesPage;
    [SerializeField] private GameObject intelligencePage;

    [Header("Header")]
    [SerializeField] private TMPro.TMP_Text weekText;
    [SerializeField] private TMPro.TMP_Text capitalText;

    [Header("Fleet")]
    [SerializeField] private FleetUI fleetUI;
    [SerializeField] private FinanceUI financeUI;

    [Header("Financial Summary")]
    [SerializeField] private TMPro.TMP_Text maintenanceCostText;
    [SerializeField] private TMPro.TMP_Text reserveText;
    [SerializeField] private TMPro.TMP_Text remainingCapitalText;

    private PlanningState planningState;
    private GameSessionData session;
    private WeeklyPlan plan;

    public void Initialize(
        PlanningState state,
        GameSessionData gameSession,
        WeeklyPlan weeklyPlan)
    {
        planningState = state;
        session = gameSession;
        plan = weeklyPlan;

        BindButtons();

        fleetUI.Initialize(planningState, session);
        financeUI.Initialize(planningState, session);

        ShowFleetPage();
        Refresh();
    }

    public void Cleanup()
    {
        UnbindButtons();

        fleetUI.Cleanup();
        financeUI.Cleanup();

        planningState = null;
        session = null;
        plan = null;
    }

    public void Show()
    {
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public void Refresh()
    {
        if (plan == null)
            return;

        weekText.text =
            $"WEEK {plan.WeekNumber}";

        capitalText.text =
            $"₱{plan.StartingCapital:N0}";

        maintenanceCostText.text =
            $"₱{plan.GetTotalMaintenanceCost():N0}";

        reserveText.text =
            $"₱{plan.EmergencyReserve:N0}";

        remainingCapitalText.text =
            $"₱{plan.GetRemainingCapital():N0}";

        fleetUI.Refresh();
        financeUI.Refresh();
    }

    private void BindButtons()
    {
        fleetButton.onClick.AddListener(ShowFleetPage);
        financesButton.onClick.AddListener(ShowFinancesPage);
        intelligenceButton.onClick.AddListener(ShowIntelligencePage);

        confirmButton.onClick.AddListener(OnConfirmClicked);
        startWeekButton.onClick.AddListener(OnStartWeekClicked);
        backButton.onClick.AddListener(OnBackClicked);
    }

    private void UnbindButtons()
    {
        fleetButton.onClick.RemoveListener(ShowFleetPage);
        financesButton.onClick.RemoveListener(ShowFinancesPage);
        intelligenceButton.onClick.RemoveListener(ShowIntelligencePage);

        confirmButton.onClick.RemoveListener(OnConfirmClicked);
        startWeekButton.onClick.RemoveListener(OnStartWeekClicked);
        backButton.onClick.RemoveListener(OnBackClicked);
    }

    private void ShowFleetPage()
    {
        fleetPage.SetActive(true);
        financesPage.SetActive(false);
        intelligencePage.SetActive(false);
    }

    private void ShowFinancesPage()
    {
        fleetPage.SetActive(false);
        financesPage.SetActive(true);
        intelligencePage.SetActive(false);
    }

    private void ShowIntelligencePage()
    {
        fleetPage.SetActive(false);
        financesPage.SetActive(false);
        intelligencePage.SetActive(true);
    }

    private void OnConfirmClicked()
    {
        Debug.Log("Planning confirmed.");
    }

    private void OnStartWeekClicked()
    {
        if (plan.CanCommit())
        {
            planningState.CommitPlan();
        }
        else
        {
            Debug.LogWarning("Insufficient capital to start week.");
        }
    }

    private void OnBackClicked()
    {
        Debug.Log("Back clicked.");
    }
}