using UnityEngine;

public class SettlementState : IGameState
{
    private GameManager gameManager;
    private GameSessionData session;

    private SettlementUI settlementUI;

    private WeeklyReport report;

    public void EnterState(GameManager manager)
    {
        gameManager = manager;
        session = gameManager.GetGameSession();

        report = GetLatestReport();

        settlementUI = gameManager.GetSettlementUI();

        if (settlementUI == null)
        {
            Debug.LogError("SettlementUI reference is missing.");

            return;
        }

        Debug.Log($"Week {session.CurrentWeek}: " + $"{gameManager.CampaignManager.GetMilestoneTitle()}");

        settlementUI.Show();
        settlementUI.Initialize(this, session, report);

        Debug.Log($"Entered Settlement for Week {report.WeekNumber}");        
    }
    
    public void UpdateState()
    {
    }

    public void ExitState()
    {
        if (settlementUI != null)
        {
            settlementUI.Hide();
            settlementUI.Cleanup();
        }

        settlementUI = null;
        report = null;
        session = null;
        gameManager = null;
    }

    private WeeklyReport GetLatestReport()
    {
        if (session.WeeklyReports == null ||
            session.WeeklyReports.Count == 0)
        {
            Debug.LogError("No weekly report exists for Settlement.");

            return null;
        }

        return session.WeeklyReports[session.WeeklyReports.Count - 1];
    }

    public bool CanContinueCampaign() // made public for ui
    {
        CampaignManager campaign = gameManager.CampaignManager;

        return campaign.CanContinueCampaign();
    }

    public void ContinueToNextWeek()
    {
        CampaignManager campaign = gameManager.CampaignManager;

        if (session.CampaignStatus == CampaignStatus.Failed)
        {
            gameManager.SwitchState(gameManager.EndingState);

            return;
        }

        // If the campaign reached Week 6,
        // evaluate the final outcome.
        if (campaign.IsCampaignComplete())
        {
            campaign.EvaluateFinalOutcome();

            gameManager.SwitchState(gameManager.EndingState);

            return;
        }

        // If the current operation is already physically
        // incapable of continuing, terminate it.
        if (!campaign.CanContinueCampaign())
        {
            session.CampaignOutcome = campaign.EvaluateFailureOutcome();

            session.CampaignStatus = CampaignStatus.Failed;

            session.FailureWeek = session.CurrentWeek;

            gameManager.SwitchState(gameManager.EndingState);

            return;
        }

        PrepareNextWeek();
        campaign.AdvanceWeek();
        campaign.ApplyWeeklyPressure();

        if (session.HasRegulatoryFailure)
        {
            campaign.CheckFailureConditions();

            gameManager.SwitchState(gameManager.EndingState);

            return;
        }
        gameManager.SwitchState(gameManager.PlanningState);
    }


    private void PrepareNextWeek()
    {
        RecoverDrivers();

        Debug.Log($"Preparing Week {session.CurrentWeek}");
    }

    private void RecoverDrivers()
    {
        foreach (Jeepney jeepney in session.Fleet)
        {
            if (jeepney.AssignedDriver == null)
                continue;

            int currentFatigue = jeepney.AssignedDriver.Fatigue;
            int recoveryAmount = Mathf.RoundToInt(currentFatigue * 0.3f);
            jeepney.AssignedDriver.ReduceFatigue(recoveryAmount);
        }
    }



}