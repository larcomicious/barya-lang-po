using UnityEngine;
public class EndingState : IGameState
{
    private GameManager gameManager;
    private GameSessionData session;
    private EndingUI endingUI;

    public void EnterState(GameManager manager)
    {
        gameManager = manager;
        session = gameManager.GetGameSession();

        endingUI = gameManager.GetEndingUI();

        endingUI.Show();
        endingUI.Initialize(this, session);

        Debug.Log($"ENDING: {session.CampaignOutcome}");
    }

    public void ExitState()
    {
        if (endingUI != null)
        {
            endingUI.Hide();
            endingUI.Cleanup();
        }

        endingUI = null;
        session = null;
        gameManager = null;
    }

    public void UpdateState()
    {
    }

    public void EndCampaign()
    {
        Debug.Log("Campaign ended.");

        // Leave this as a placeholder for now.
        // Later we can return to the Main Menu
        // or provide a Restart Campaign option.
    }
}