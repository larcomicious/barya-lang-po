using UnityEngine;
using System.Collections.Generic;
using System;

public class SimulationState : IGameState
{
    private GameManager1 gameManager;
    private GameSessionData session;

    // gameplay
    private bool isRunning;
    private bool isPaused;
    private float duration;
    private float remainingTime;
    public float dayDuration;
    public float numberOfDaysInWeek;

    public List<GameEvent> events;


    public void EnterState(GameManager1 manager)
    {
        gameManager = manager;
        session = gameManager.GetGameSession();
        
        SetupSimulation();
        StartSimulation();
    }

    public void ExitState()
    {
        Debug.Log("Exited Simulation State");

        session = null;
        gameManager = null;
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
        dayDuration = session.DayDuration;
        numberOfDaysInWeek = session.NumberOfDaysInWeek;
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
