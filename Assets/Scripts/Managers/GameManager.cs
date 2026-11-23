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
    [Tooltip("Real-time seconds required for one operating day at 1x speed.")]
    [SerializeField] private float dayDuration = 30f;
    [SerializeField] private int numberOfDays = OperatingCalendar.DaysPerWeek;

    [Header("Operating Calendar")]
    [Tooltip("Absolute campaign operating days treated as holidays. Week 1 Monday = 1. Default test holidays: Day 3 (Wednesday, Week 1) and Day 34 (Saturday, Week 5).")]
    [SerializeField] private int[] holidayOperatingDays = { 3, 34 };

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
        if (numberOfDays != OperatingCalendar.DaysPerWeek)
        {
            Debug.LogWarning(
                $"[GameManager] The operating calendar requires " +
                $"{OperatingCalendar.DaysPerWeek} days per week. " +
                $"Overriding the Inspector value ({numberOfDays})."
            );

            numberOfDays = OperatingCalendar.DaysPerWeek;
        }

        if (dayDuration <= 0f)
        {
            Debug.LogWarning(
                "[GameManager] Day Duration must be greater than zero. " +
                "Using 30 seconds instead."
            );

            dayDuration = 30f;
        }

        MainMenuState = new MainMenuState();
        PlanningState = new PlanningState();
        simulationStateController = new SimulationState();
        SimulationState = simulationStateController;
        SettlementState = new SettlementState();
        EndingState = new EndingState();

        gameSession = ScriptableObject.CreateInstance<GameSessionData>();
        gameSession.SetSimulationVariables(dayDuration, numberOfDays);
        gameSession.SetHolidayOperatingDays(holidayOperatingDays);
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
