public interface IGameState
{
    void EnterState(GameManager1 manager);
    void UpdateState();
    void ExitState();
}
