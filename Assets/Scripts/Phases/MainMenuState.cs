using UnityEngine;
using UnityEngine.UIElements;

public class MainMenuState : IGameState
{
    private GameManager1 gameManager;

    private Button startButton;
    private Button optionsButton;
    private Button quitButton;


    public void EnterState(GameManager1 manager)
    {
        Debug.Log("Entered Main Menu State");

        if (gameManager == null) 
            gameManager = manager;


        if (startButton == null)
        {
            Debug.LogError("MainMenuState: Could not find 'start-button'.");
            return;
        }

        if (quitButton == null)
        {
            Debug.LogError("MainMenuState: Could not find 'quit-button'.");
            return;
        }

        startButton.clicked += OnStartClicked;
        quitButton.clicked += OnQuitClicked;
    }

    public void UpdateState()
    {
    }

    public void ExitState()
    {
        Debug.Log("Exited Main Menu State");

        // if (startButton != null)
        //     startButton.clicked -= OnStartClicked;

        // if (quitButton != null)
        //     quitButton.clicked -= OnQuitClicked;

        // startButton = null;
        // quitButton = null;
        // gameManager = null;
    }

    private void OnStartClicked()
    {
        gameManager.SwitchState(gameManager.PlanningState);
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
