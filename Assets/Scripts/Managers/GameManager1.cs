using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;

public class GameManager1 : MonoBehaviour
{
    [Header("UI System References")]
    [SerializeField] private UIDocument uiDocument;
    
    [Header("UXML UI Layout Templates")]
    [SerializeField] private VisualTreeAsset mainMenuUXML;
    [SerializeField] private VisualTreeAsset planningUXML;
    [SerializeField] private VisualTreeAsset simulationUXML;
    [SerializeField] private VisualTreeAsset settlementUXML;

    public IGameState MainMenuState { get; private set; }
    public IGameState PlanningState { get; private set; }
    public IGameState SimulationState { get; private set; }
    public IGameState SettlementState { get; private set; }
    public IGameState PauseState { get; private set; } // Implement similarly if needed

    private IGameState currentState;

    // Game Economy
    public List<Jeepney> Fleet { get; private set;} = new();

    public int Capital { get; private set;}
    public int CurrentWeek { get; private set;}
    private WeeklyReport currentWeekReport;
    private List<WeeklyReport> weeklyReports;
    private int currentWeekStartingCapital;
    private int currentWeekMaintenanceCost;

    void Start()
    {
        MainMenuState = new MainMenuState(mainMenuUXML);
        PlanningState = new PlanningState(planningUXML);
        SimulationState = new SimulationState(simulationUXML);
        SettlementState = new SettlementState(settlementUXML);

        InitializeGameElements();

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

    private void InitializeGameElements()
    {
        Fleet.Clear();
        Capital = 15000; // initial capital
        CurrentWeek = 1;

        CreateFleet();
    }

    private void CreateFleet()
    {
        Driver driver1 = new Driver("Driver #1");
        Driver driver2 = new Driver("Driver #2");
        Driver driver3 = new Driver("Driver #3");

        Jeepney jeepney1 = new Jeepney("j1", "Jeepney #1");
        Jeepney jeepney2 = new Jeepney("j2", "Jeepney #2");
        Jeepney jeepney3 = new Jeepney("j3", "Jeepney #3");

        jeepney1.AssignedDriver = driver1;
        jeepney2.AssignedDriver = driver2;
        jeepney3.AssignedDriver = driver3;

        Fleet.Add(jeepney1);
        Fleet.Add(jeepney2);
        Fleet.Add(jeepney3);

        Debug.Log($"Initialized Week {CurrentWeek}");
        Debug.Log($"Starting Capital: ₱{Capital}");
        Debug.Log($"Fleet Size: {Fleet.Count}");
    }

}
