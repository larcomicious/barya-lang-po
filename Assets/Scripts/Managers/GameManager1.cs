using UnityEngine;

public class GameManager1 : MonoBehaviour
{
    [Header("Simulation Variables")] 
    [SerializeField] private float dayDuration;
    [SerializeField] private float numberOfDaysInWeek;

    public IGameState MainMenuState { get; private set; }
    public IGameState PlanningState { get; private set; }
    public IGameState SimulationState { get; private set; }
    public IGameState SettlementState { get; private set; }
    public IGameState PauseState { get; private set; } // Implement similarly if needed

    private IGameState currentState;

    private GameSessionData gameSession;


    void Start()
    {
        gameSession = ScriptableObject.CreateInstance<GameSessionData>();
        gameSession.SetSimulationVariables(dayDuration, numberOfDaysInWeek);
        gameSession.InitializeGameElements();

        SwitchState(MainMenuState);
    }

    void Update()
    {
        currentState?.UpdateState();
    }

    public void SwitchState(IGameState newState)
    {
        currentState?.ExitState();
        currentState = newState;

        currentState.EnterState(this);
    }

    public GameSessionData GetGameSession()
    {
        return gameSession;
    }

}
