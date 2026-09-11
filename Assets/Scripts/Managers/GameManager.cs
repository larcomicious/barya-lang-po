using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("UI")] 
    [SerializeField] private MainMenuUI mainMenuUI;
    [SerializeField] private PlanningUI planningUI;
    [SerializeField] private SimulationUI simulationUI;

    [Header("Simulation Variables")] 
    [SerializeField] private float dayDuration;
    [SerializeField] private int numberOfDays;

    public IGameState MainMenuState { get; private set; }
    public IGameState PlanningState { get; private set; }
    public IGameState SimulationState { get; private set; }
    public IGameState SettlementState { get; private set; }
    public IGameState PauseState { get; private set; } // Implement similarly if needed

    private IGameState currentState;
    private GameSessionData gameSession;


    void Start()
    {
        MainMenuState = new MainMenuState();
        PlanningState = new PlanningState();
        SimulationState = new SimulationState();

        gameSession = ScriptableObject.CreateInstance<GameSessionData>();
        gameSession.SetSimulationVariables(dayDuration, numberOfDays);
        gameSession.InitializeGameElements();

        planningUI.Hide();
        simulationUI.Hide();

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
    
    public MainMenuUI GetMainMenuUI()
    {
        return mainMenuUI;
    }

    public PlanningUI GetPlanningUI()
    {
        return planningUI;
    }

    public SimulationUI GetSimulationUI()
    {
        return simulationUI;
    }

}
