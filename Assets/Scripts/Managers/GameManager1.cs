using UnityEngine;
using UnityEngine.UIElements;

public class GameManager1 : MonoBehaviour
{
    [Header("UI System References")]
    [SerializeField] private UIDocument uiDocument;
    
    [Header("UXML UI Layout Templates")]
    [SerializeField] private VisualTreeAsset mainMenuUXML;
    [SerializeField] private VisualTreeAsset planningUXML;
    [SerializeField] private VisualTreeAsset simulationUXML;
    [SerializeField] private VisualTreeAsset settlementUXML;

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
        MainMenuState = new MainMenuState(mainMenuUXML);
        PlanningState = new PlanningState(planningUXML);
        SimulationState = new SimulationState(simulationUXML);
        SettlementState = new SettlementState(settlementUXML);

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

        uiDocument.visualTreeAsset = currentState.GetUI();

        currentState.EnterState(this);
    }

    public VisualElement GetUIRoot()
    {
        return uiDocument.rootVisualElement;
    }

    public GameSessionData GetGameSession()
    {
        return gameSession;
    }

}
