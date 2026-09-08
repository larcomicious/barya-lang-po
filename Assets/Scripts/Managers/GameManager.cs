using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public enum GamePhase
{
    Planning,
    Simulation,
    Settlement
}

public class GameManager : MonoBehaviour
{
    [SerializeField] private UIManager uiManager;
    [SerializeField] private PlanningManager planningManager;
    [SerializeField] private SimulationManager simulationManager;
    [SerializeField] private SettlementManager settlementManager;
    [SerializeField] private EventManager eventManager;
    public GamePhase CurrentPhase { get; private set;}

    public List<Jeepney> Fleet { get; private set;} = new();

    public int Capital { get; private set;}
    public int CurrentWeek { get; private set;}
    private WeeklyReport currentWeekReport;
    private List<WeeklyReport> weeklyReports;
    private int currentWeekStartingCapital;
    private int currentWeekMaintenanceCost;

    void Awake()
    {
        InitializeGame();
    }

    private void InitializeGame()
    {
        Fleet.Clear();

        Capital = 15000; // initial capital
        CurrentWeek = 1; // initial week

        CreateFleet();
        
        eventManager.Initialize();
        planningManager.Initialize();
        simulationManager.Initialize();
        settlementManager.Initialize();

        weeklyReports = new List<WeeklyReport>();
    }

    private void CreateFleet()
    {
        Driver driver1 = new Driver("Driver #1");
        Driver driver2 = new Driver("Driver #2");
        Driver driver3 = new Driver("Driver #3");

        Jeepney jeepney1 = new Jeepney("j1", "Jeepney #1");
        Jeepney jeepney2 = new Jeepney("j2", "Jeepney #2");
        Jeepney jeepney3 = new Jeepney("j3", "Jeepney #3");

        // jeepney1.AssignedDriver = driver1;
        // jeepney2.AssignedDriver = driver2;
        // jeepney3.AssignedDriver = driver3;

        Fleet.Add(jeepney1);
        Fleet.Add(jeepney2);
        Fleet.Add(jeepney3);

        Debug.Log($"Initialized Week {CurrentWeek}");
        Debug.Log($"Starting Capital: ₱{Capital}");
        Debug.Log($"Fleet Size: {Fleet.Count}");
    }

    private void Start()
    {
        foreach (Jeepney jeep in Fleet)
        {
            Debug.Log(
                $"{jeep.Name} | " +
                $"{jeep.AssignedDriver.Name} | " +
                $"{jeep.Condition}"
            );
        }

        StartPlanning();
    }

    // private void ChangePhase(GamePhase newPhase)
    // {
    //     CurrentPhase = newPhase;
    //     Debug.Log($"Game phase changed to: {CurrentPhase}");
    // }

    private void StartPlanning() {
        CurrentPhase = GamePhase.Planning;
        planningManager.StartPlanning();
        uiManager.ShowPlanning();
    }

    private void StartSimulation() {
        CurrentPhase = GamePhase.Simulation;
        simulationManager.StartSimulation(currentWeekStartingCapital, currentWeekMaintenanceCost);
        uiManager.ShowSimulation();
    }

    private void StartSettlement() {
        CurrentPhase = GamePhase.Settlement;
        settlementManager.StartSettlement(currentWeekReport);
        uiManager.ShowSettlement();
    }

    public void OnPlanningConfirmed(int startingCapital, int maintenanceCost)
    {
        currentWeekStartingCapital = startingCapital;
        currentWeekMaintenanceCost = maintenanceCost;
        StartSimulation();
    }

    public void OnSimulationEnded(WeeklyReport report)
    {
        currentWeekReport = report;
        weeklyReports.Append(currentWeekReport);
        StartSettlement();
    }

    public void OnSettlementConfirmed()
    {
        CurrentWeek++;
        StartPlanning();
    }

    // for events
    public void ChangeCapital(int amount)
    {
        Capital += amount;
    }
}
