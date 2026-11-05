using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("UI")] 
    [SerializeField] private MainMenuUI mainMenuUI;
    [SerializeField] private PlanningUI planningUI;
    [SerializeField] private SimulationUI simulationUI;
    [SerializeField] private SettlementUI settlementUI;
    [SerializeField] private EndingUI endingUI;

    [Header("Simulation Variables")] 
    [SerializeField] private float dayDuration;
    [SerializeField] private int numberOfDays;

    [Header("Campaign Settings")]
    [SerializeField] private bool allowPostFailureContinuation = true;

    public IGameState MainMenuState { get; private set; }
    public IGameState PlanningState { get; private set; }
    public IGameState SimulationState { get; private set; }
    public IGameState SettlementState { get; private set; }
    public IGameState EndingState { get; private set; }
    public IGameState PauseState { get; private set; } // Implement similarly if needed

    private IGameState currentState;
    private GameSessionData gameSession;

    private SimulationState simulationStateController;

    private CampaignManager campaignManager;
    public CampaignManager CampaignManager => campaignManager;

    private CooperativeManager cooperativeManager;
    public CooperativeManager CooperativeManager =>
    cooperativeManager;

    void Start()
    {
        MainMenuState = new MainMenuState();
        PlanningState = new PlanningState();
        simulationStateController = new SimulationState();
        SimulationState = simulationStateController;
        SettlementState = new SettlementState();
        EndingState = new EndingState();

        gameSession = ScriptableObject.CreateInstance<GameSessionData>();
        gameSession.SetSimulationVariables(dayDuration, numberOfDays);
        gameSession.InitializeGameElements();

        campaignManager = new CampaignManager(gameSession, allowPostFailureContinuation);
        cooperativeManager = new CooperativeManager(gameSession);
        
        planningUI.Hide();
        simulationUI.Hide();
        settlementUI.Hide();
        endingUI.Hide();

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

    public void StartNewCampaign()
    {
        if (gameSession == null)
        {
            Debug.LogError(
                "[GameManager] Cannot start campaign. GameSessionData is missing."
            );

            return;
        }

        // Reset all campaign data.
        gameSession.InitializeGameElements();

        // Reset simulation-specific runtime data.
        simulationStateController?.ResetForNewCampaign();

        Debug.Log("[GameManager] Starting a new campaign.");

        gameSession.CampaignCheck();

        Debug.Log(
            $"New Campaign | " +
            $"Current Plan Cleared: {gameSession.CurrentPlan == null} | " +
            $"Reports: {gameSession.WeeklyReports.Count}"
        );

        // Begin the new campaign.
        SwitchState(PlanningState);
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
    
    public SettlementUI GetSettlementUI()
    {
        return settlementUI;
    }

    public EndingUI GetEndingUI()
    {
        return endingUI;
    }
}
