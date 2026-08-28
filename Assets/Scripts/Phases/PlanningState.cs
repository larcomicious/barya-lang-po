using UnityEngine;
using UnityEngine.UIElements;

public class PlanningState: IGameState
{
    private VisualTreeAsset uxmlAsset;
    private GameManager1 gameManager;

    public PlanningState(VisualTreeAsset asset) => uxmlAsset = asset;

    public void EnterState(GameManager1 manager)
    {
        throw new System.NotImplementedException();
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
