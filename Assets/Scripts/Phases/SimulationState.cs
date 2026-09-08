using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using Unity.Properties;
using System;

public class SimulationState: IGameState, INotifyBindablePropertyChanged
{
    private VisualTreeAsset uxmlAsset;
    private GameManager1 gameManager;
    private GameSessionData session;
    private VisualElement root;

    // gameplay
    private bool isRunning;
    private bool isPaused;
    private float duration;
    private float remainingTime;
    public float dayDuration;
    public float numberOfDaysInWeek;

    public List<GameEvent> events;

    public SimulationState(VisualTreeAsset asset) => uxmlAsset = asset;

    public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

    [CreateProperty]
    public GameSessionData Session => session;

    [CreateProperty]
    public float RemainingTime => remainingTime;

    [CreateProperty]
    public string FormattedTime
    {
        get
        {
            TimeSpan time = TimeSpan.FromSeconds(RemainingTime);
            
            return time.ToString(@"mm\:ss");
        }
    }

    public void EnterState(GameManager1 manager)
    {
        gameManager = manager;
        session = gameManager.GetGameSession();
        
        root = gameManager.GetUIRoot();
        root.dataSource = this;
        Debug.Log("entering simulation " + root.dataSource);

        SetupSimulation();
        StartSimulation();
    }

    public void ExitState()
    {
        Debug.Log("Exited Simulation State");

        root = null;
        session = null;
        gameManager = null;
    }

    public VisualTreeAsset GetUI()
    {
        return uxmlAsset;
    }

    public void UpdateState()
    {
        if (!isRunning) return;
        if (isPaused) return;

        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0f)
        {
            EndSimulation();
            return;
        }
        Debug.Log(remainingTime);
    }

    private void QueryUI()
    {
        
    }

    private void SetupSimulation()
    {
        dayDuration = session.dayDuration;
        numberOfDaysInWeek = session.numberOfDaysInWeek;
        duration = dayDuration * numberOfDaysInWeek;
        remainingTime = duration;
    }

    private void StartSimulation()
    {
        isRunning = true;
        isPaused = false;
    }

    private void PauseSimulation()
    {
        isPaused = true;
    }

    private void ResumeSimulation()
    {
        isPaused = false;
    }

    private void EndSimulation()
    {
        isRunning = false;
        isPaused = false;
        OnSimulationEnd();
    }
    private void OnSimulationEnd()
    {
        gameManager.SwitchState(gameManager.SettlementState);
    }
}
