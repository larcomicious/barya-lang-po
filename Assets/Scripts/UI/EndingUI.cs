using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EndingUI : MonoBehaviour
{
    [Header("Header")]
    [SerializeField] private TMP_Text outcomeTitleText;
    [SerializeField] private TMP_Text weekReachedText;
    [SerializeField] private TMP_Text endingDescriptionText;

    [Header("Campaign Stats")]
    [SerializeField] private TMP_Text finalCapitalText;
    [SerializeField] private TMP_Text finalFleetText;
    [SerializeField] private TMP_Text modernizationReadinessText;
    [SerializeField] private TMP_Text failureWeekText;

    [Header("Actions")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button endButton;

    private EndingState endingState;
    private GameSessionData session;

    public void Initialize(EndingState state, GameSessionData gameSession)
    {
        endingState = state;
        session = gameSession;

        DisplayEnding();
        SetupActions();
    }
    private void SetupActions()
    {
        continueButton.onClick.RemoveAllListeners();
        endButton.onClick.RemoveAllListeners();

        bool canContinue = endingState.CanContinueAfterFailure();

        continueButton.gameObject.SetActive(canContinue);

        if (canContinue)
        {
            continueButton.onClick.AddListener(OnContinueClicked);
        }

        endButton.onClick.AddListener(OnEndClicked);
    }

    private void DisplayEnding()
    {
        CampaignOutcome outcome = session.CampaignOutcome;

        outcomeTitleText.text = GetOutcomeTitle(outcome);

        weekReachedText.text = $"{session.CurrentWeek}";

        endingDescriptionText.text = GetOutcomeDescription(outcome);

        finalCapitalText.text = $"₱{session.Capital:N0}";

        finalFleetText.text = $"{GetOperationalFleetCount()} / " + $"{session.Fleet.Count}";

        modernizationReadinessText.text = $"{session.ModernizationReadiness}%";

        if (session.FailureWeek > 0)
        {
            failureWeekText.text =
                $"CAMPAIGN FAILURE: WEEK {session.FailureWeek}";
        }
        else
        {
            failureWeekText.text = "";
        }
    }

    private void OnContinueClicked()
    {
        endingState.ContinueAfterFailure();
    }

    private void OnEndClicked()
    {
        endingState.EndCampaign();
    }

    private string GetOutcomeTitle(CampaignOutcome outcome)
    {
        switch (outcome)
        {
            case CampaignOutcome.Confiscated:
                return "CONFISCATED";

            case CampaignOutcome.BuriedInDebt:
                return "BURIED IN DEBT";

            case CampaignOutcome.LeftBehind:
                return "LEFT BEHIND";

            case CampaignOutcome.RunToTheGround:
                return "RUN TO THE GROUND";

            case CampaignOutcome.Bankruptcy:
                return "BANKRUPTCY";

            case CampaignOutcome.StillStanding:
                return "STILL STANDING";

            default:
                return "CAMPAIGN ENDED";
        }
    }

    private string GetOutcomeDescription(CampaignOutcome outcome)
    {
        switch (outcome)
        {
            case CampaignOutcome.Confiscated:
                return
                    "Your franchise is no longer able to " +
                    "operate under the conditions imposed by " +
                    "the modernization transition. The road " +
                    "you built your livelihood on no longer " +
                    "has a place for you.";

            case CampaignOutcome.BuriedInDebt:
                return
                    "You joined the cooperative and followed " +
                    "the path toward modernization, but the " +
                    "collective financial burden became " +
                    "unsustainable.";

            case CampaignOutcome.LeftBehind:
                return
                    "Your fleet is insufficient now. Without " +
                    "your units, the operation can no longer " +
                    "generate enough income to remain viable.";

            case CampaignOutcome.RunToTheGround:
                return
                    "One by one, the engines gave out. The signs " +
                    "were there for weeks, but there was never " +
                    "enough left after the costs of keeping the " +
                    "operation alive to fix them properly.";

            case CampaignOutcome.Bankruptcy:
                return
                    "You could no longer keep the operation " +
                    "running. There was not enough capital to " +
                    "form another viable plan for the remaining fleet.";

            case CampaignOutcome.StillStanding:
                return
                    "You made it. Week after week, payment after " +
                    "payment, problem after problem. You are still " +
                    "standing, even though the larger pressures " +
                    "surrounding your livelihood remain.";

            default:
                return
                    "The campaign has ended.";
        }
    }

    private int GetOperationalFleetCount()
    {
        int count = 0;

        foreach (Jeepney jeepney in session.Fleet)
        {
            if (jeepney == null)
                continue;

            if (jeepney.ConditionValue > 0 &&
                jeepney.AssignedDriver != null)
            {
                count++;
            }
        }

        return count;
    }

    public void Cleanup()
    {
        endButton.onClick.RemoveAllListeners();

        endingState = null;
        session = null;
    }

    public void Show()
    {
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}