using UnityEngine;
using UnityEngine.UIElements;

public class SimulationState: IGameState
{
    private VisualTreeAsset uxmlAsset;

    public SimulationState(VisualTreeAsset asset) => uxmlAsset = asset;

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
