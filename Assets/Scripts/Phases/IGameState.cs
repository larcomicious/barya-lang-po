public interface IGameState
{
    void EnterState(GameManager manager);
    void UpdateState();
    void ExitState();
}
