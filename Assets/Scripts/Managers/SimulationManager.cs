using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class SimulationManager : MonoBehaviour
{

    [Header("References")]
    [SerializeField] private GameManager gameManager;
    // [SerializeField] private UIManager uiManager;

    [SerializeField] private SimulationPanelController simulationPanel;

    [SerializeField] private float simulationDuration = 20f;
    private float remainingTime;
    private bool isRunning; 

    // private void Start() // when simulation starts, initialize the fleet display
    // {
    //     // InitializeFleetDisplay();
    // }

    // private void InitializeFleetDisplay()
    // {
    //     for (int i = 0; i < fleetRows.Count; i++)
    //     {
    //         fleetRows[i].Initialize(gameManager.Fleet[i]);
    //     }
    // }

    // public void RefreshFleetDisplay()
    // {
    //     foreach (FleetStatusRow row in fleetRows)
    //     {
    //         row.Refresh();
    //     }
    // }

    public void StartSimulation()
    {
        remainingTime = simulationDuration;
        isRunning = true;

        // RefreshFleetDisplay();
        simulationPanel.Initialize(gameManager);
        simulationPanel.RefreshFleet();

    }

    // private void UpdateTimerUI()
    // {
    //     int seconds = Mathf.CeilToInt(remainingTime);

    //     timerText.text = seconds.ToString();
    // }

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

        simulationPanel.SetRemainingTime(remainingTime);
    }

    private void EndSimulation()
    {
        isRunning = false;
        // gameManager.ChangePhase(GamePhase.Settlement);
        // uiManager.GoToSettlement();
    }
}
