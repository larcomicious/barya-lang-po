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

    // public void ContinueToNextWeek()
    // {
    //     PrepareNextWeek();

    //     Debug.Log(
    //         $"Starting Week {session.CurrentWeek}"
    //     );

    //     Debug.Log(
    //         $"Capital: ₱{session.Capital:N0}"
    //     );

    //     Debug.Log(
    //         $"Reports Stored: {session.WeeklyReports.Count}"
    //     );
    
    //     gameManager.SwitchState(gameManager.PlanningState);
    // }

    public void ContinueToNextWeek()
    {
        if (gameManager.CampaignManager.IsCampaignComplete()) {
            gameManager.CampaignManager.EvaluateFinalOutcome();
            Debug.Log($"Campaign finished: {session.CampaignOutcome}");
            // gameManager.SwitchState(gameManager.EndingState);
            return;
        }

        PrepareNextWeek();
        gameManager.CampaignManager.AdvanceWeek();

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

            jeepney.AssignedDriver.ResetFatigue();
            jeepney.AssignedDriver.AddFatigue(20);
        }
    }



}