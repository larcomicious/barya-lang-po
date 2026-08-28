using UnityEngine;
using UnityEngine.UIElements;

public class PlanningState: IGameState
{
    private VisualTreeAsset uxmlAsset;
    private GameManager1 gameManager;
    private VisualElement root;

    public PlanningState(VisualTreeAsset asset) => uxmlAsset = asset;

    public void EnterState(GameManager1 manager)
    {
        Debug.Log("Entered Planning State");

        if (gameManager == null) 
            gameManager = manager;

        root = gameManager.GetUIRoot();
        root.dataSource = gameManager.GetGameSession();

        Debug.Log("data source binded");
    }

    public void ExitState()
    {
        throw new System.NotImplementedException();
    }

    public VisualTreeAsset GetUI()
    {
        return uxmlAsset;
    }

    public void UpdateState()
    {
        throw new System.NotImplementedException();
    }
}
