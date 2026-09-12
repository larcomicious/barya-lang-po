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

        settlementUI =
            gameManager.GetSettlementUI();

        if (settlementUI == null)
        {
            Debug.LogError(
                "SettlementUI reference is missing."
            );

            return;
        }

        settlementUI.Initialize(
            this,
            session,
            report
        );

        Debug.Log(
            $"Entered Settlement for Week {report.WeekNumber}"
        );
    }
    
    public void UpdateState()
    {
    }

    public void ExitState()
    {
        if (settlementUI != null)
        {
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
            Debug.LogError(
                "No weekly report exists for Settlement."
            );

            return null;
        }

        return session.WeeklyReports[
            session.WeeklyReports.Count - 1
        ];
    }

    public void ContinueToNextWeek()
    {
        PrepareNextWeek();

        gameManager.SwitchState(
            gameManager.PlanningState
        );
    }

    private void PrepareNextWeek()
    {
        session.CurrentWeek++;

        Debug.Log(
            $"Preparing Week {session.CurrentWeek}"
        );
    }

}