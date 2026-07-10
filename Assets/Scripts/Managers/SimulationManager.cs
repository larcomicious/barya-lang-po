using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class SimulationManager : MonoBehaviour
{

    [Header("References")]
    [SerializeField] private GameManager gameManager;

    [SerializeField] private SimulationPanelController simulationPanel;

    [SerializeField] private float simulationDuration = 75f;
    private float remainingTime;
    private bool isRunning = false; 
    private float earningInterval = 5f;

    public void StartSimulation()
    {
        remainingTime = simulationDuration;
        isRunning = true;

        simulationPanel.Initialize(gameManager);
        simulationPanel.RefreshFleet();
    }


    private void Update()
    {
        if (!isRunning) 
            return;

        remainingTime -= Time.deltaTime;
        
        if (remainingTime <= 0f)
        {
            EndSimulation();
            return;
        }

        if (remainingTime % earningInterval < Time.deltaTime)
        {
            EarningOpportunity();
            simulationPanel.RefreshEarnings();
            Debug.Log("Earning Opportunity Triggered");
        }


        simulationPanel.SetRemainingTime(remainingTime);
    }

    private void EndSimulation()
    {
        isRunning = false;
        gameManager.OnSimulationEnded();
    }

    private void EarningOpportunity()
    {
        foreach (Jeepney jeepney in gameManager.Fleet)
        {
            jeepney.GenerateIncome();
        }
    }
}
