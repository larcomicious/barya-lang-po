using UnityEngine.UIElements;

public interface IGameState
{
    VisualTreeAsset GetUI();
    void EnterState(GameManager1 manager);
    void UpdateState();
    void ExitState();
}
