using UnityEngine;

public class MainMenuState : IGameState
{
    private GameManager1 gameManager;
    private MainMenuUI mainMenuUI;


    public void EnterState(GameManager1 manager)
    {
        Debug.Log("Entered Main Menu State");

        gameManager = manager;
        mainMenuUI = gameManager.GetMainMenuUI();

        if (mainMenuUI == null)
        {
            Debug.LogError("MainMenuState: MainMenuUI missing.");
            return;
        }

        mainMenuUI.Show();

        mainMenuUI.StartButton.onClick.AddListener(OnStartClicked);
        mainMenuUI.OptionsButton.onClick.AddListener(OnOptionsClicked);
        mainMenuUI.QuitButton.onClick.AddListener(OnQuitClicked);
    }

    public void UpdateState()
    {
    }

    public void ExitState()
    {
        Debug.Log("Exited Main Menu State");

        if (mainMenuUI != null)
        {
            mainMenuUI.StartButton.onClick.RemoveListener(OnStartClicked);
            mainMenuUI.OptionsButton.onClick.RemoveListener(OnOptionsClicked);
            mainMenuUI.QuitButton.onClick.RemoveListener(OnQuitClicked);

            mainMenuUI.Hide();
        }

        mainMenuUI = null;
        gameManager = null;
    }

    private void OnStartClicked()
    {
        gameManager.SwitchState(gameManager.PlanningState);
    }
    private void OnOptionsClicked()
    {
        Debug.Log("Options clicked!");
    }

    private void OnQuitClicked()
    {
        Debug.Log("Quit clicked!");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

}
