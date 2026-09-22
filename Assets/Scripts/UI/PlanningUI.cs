using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using UnityEngine.Events;

public class PlanningUI : MonoBehaviour
{
    [Header("Navigation")]
    [SerializeField] private Button fleetButton;
    [SerializeField] private Button financesButton;
    [SerializeField] private Button intelligenceButton;
    // [SerializeField] private Button modernizationButton;

    [Header("Actions")]
    [SerializeField] private Button reviewPlanButton;
    [SerializeField] private Button editPlanButton;
    [SerializeField] private Button startWeekButton;

    [Header("Pages")]
    [SerializeField] private GameObject fleetPage;
    [SerializeField] private GameObject financesPage;
    [SerializeField] private GameObject intelligencePage;
    // [SerializeField] private GameObject modernizationPage;
    [SerializeField] private GameObject reviewPage;

    [Header("Header and Footer")]
    [SerializeField] private TMP_Text weekText;
    [SerializeField] private TMP_Text capitalText;
    [SerializeField] private GameObject header;
    [SerializeField] private GameObject footer;

    [Header("Components")]
    [SerializeField] private FleetUI fleetUI;
    [SerializeField] private FinanceUI financeUI;
    [SerializeField] private ReviewUI reviewUI;
    [SerializeField] private IntelligenceUI intelligenceUI;

    [Header("Financial Summary")]
    [SerializeField] private TMP_Text maintenanceCostText;
    [SerializeField] private TMP_Text reserveText;
    [SerializeField] private TMP_Text remainingCapitalText;
    [SerializeField] private TMP_Text validationText;
    [SerializeField] private TMP_Text campaignStatusText;

    [SerializeField] private CampaignDecisionUI campaignDecisionUI;
    private PlanningState planningState;
    private GameSessionData session;
    private WeeklyPlan plan;

    public void Initialize(PlanningState state, GameSessionData gameSession, WeeklyPlan weeklyPlan)
    {
        planningState = state;
        session = gameSession;
        plan = weeklyPlan;

        BindButtons();

        fleetUI.Initialize(planningState, session);
        financeUI.Initialize(planningState, session);
        reviewUI.Initialize(planningState, session);
        intelligenceUI.Initialize(session);

        ShowFleetPage();
        Refresh();
    }

    public void Cleanup()
    {
        UnbindButtons();

        fleetUI.Cleanup();
        financeUI.Cleanup();
        reviewUI.Cleanup();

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

        weekText.text = $"WEEK {plan.WeekNumber}";

        capitalText.text = $"₱{plan.StartingCapital:N0}";

        maintenanceCostText.text = $"₱{plan.GetTotalMaintenanceCost():N0}";

        reserveText.text = $"₱{plan.EmergencyReserve:N0}";

        remainingCapitalText.text = $"₱{plan.GetRemainingCapital():N0}";

        if (session.CampaignStatus ==CampaignStatus.Degraded)
        {
            campaignStatusText.text = "DEGRADED OPERATION";
        }
        else
        {
            campaignStatusText.text = "OPERATIONAL";
        }

        fleetUI.Refresh();
        financeUI.Refresh();
        reviewUI.Refresh();
        intelligenceUI.Refresh();

        UpdateValidationDisplay();
    }

    private void BindButtons()
    {
        fleetButton.onClick.AddListener(ShowFleetPage);
        financesButton.onClick.AddListener(ShowFinancesPage);
        intelligenceButton.onClick.AddListener(ShowIntelligencePage);
        // modernizationButton.onClick.AddListener(ShowModernizationPage);

        reviewPlanButton.onClick.AddListener(ShowReviewPage);
        editPlanButton.onClick.AddListener(ShowFleetPage);
        startWeekButton.onClick.AddListener(OnStartWeekClicked);
    }

    private void UnbindButtons()
    {
        fleetButton.onClick.RemoveListener(ShowFleetPage);
        financesButton.onClick.RemoveListener(ShowFinancesPage);
        // modernizationButton.onClick.RemoveListener(ShowModernizationPage);
        intelligenceButton.onClick.RemoveListener(ShowIntelligencePage);

        reviewPlanButton.onClick.RemoveListener(ShowReviewPage);
        editPlanButton.onClick.RemoveListener(ShowFleetPage);
        startWeekButton.onClick.RemoveListener(OnStartWeekClicked);
    }

    private void ShowFleetPage()
    {
        header.SetActive(true);
        footer.SetActive(true);
        weekText.gameObject.SetActive(true);
        fleetPage.SetActive(true);
        financesPage.SetActive(false);
        intelligencePage.SetActive(false);
        // modernizationPage.SetActive(false);
        reviewPage.SetActive(false);
    }

    private void ShowFinancesPage()
    {
        fleetPage.SetActive(false);
        financesPage.SetActive(true);
        intelligencePage.SetActive(false);
        // modernizationPage.SetActive(false);
        reviewPage.SetActive(false);
    }

    private void ShowIntelligencePage()
    {
        fleetPage.SetActive(false);
        financesPage.SetActive(false);
        intelligencePage.SetActive(true);
        // modernizationPage.SetActive(false);
        reviewPage.SetActive(false);
    }

    private void ShowModernizationPage()
    {
        fleetPage.SetActive(false);
        financesPage.SetActive(false);
        intelligencePage.SetActive(false);
        // modernizationPage.SetActive(true);
        reviewPage.SetActive(false);
    }

    private void ShowReviewPage()
    {
        header.SetActive(false);
        footer.SetActive(false);
        weekText.gameObject.SetActive(false);
        fleetPage.SetActive(false);
        financesPage.SetActive(false);
        intelligencePage.SetActive(false);
        // modernizationPage.SetActive(false);
        reviewPage.SetActive(true);

        reviewUI.Refresh();
    }

    private void OnStartWeekClicked()
    {
        if (!plan.CanCommit())
        {
            UpdateValidationDisplay();
            return;
        }

        planningState.CommitPlan();
    }

    private void UpdateValidationDisplay()
    {
        List<string> errors = plan.GetValidationErrors();

        if (errors.Count == 0)
        {
            validationText.text = "PLAN READY";
            validationText.color = Color.green;
            startWeekButton.interactable = true;
            return;
        }

        validationText.text = "PLAN INVALID: " + string.Join(" ", errors);
        validationText.color = Color.red;
        startWeekButton.interactable = false;
    }

    public void ShowDecision(
        string title,
        string description,
        string primaryLabel,
        UnityAction primaryAction,
        string secondaryLabel,
        UnityAction secondaryAction)
    {
        campaignDecisionUI.ShowTwoChoice(
            title,
            description,
            primaryLabel,
            primaryAction,
            secondaryLabel,
            secondaryAction
        );
    }

    public void ShowInformation(
        string title,
        string description,
        string buttonLabel,
        UnityAction action)
    {
        campaignDecisionUI.ShowInformation(
            title,
            description,
            buttonLabel,
            action
        );
    }

    public void HideCampaignDecision()
    {
        campaignDecisionUI.Hide();
    }
}