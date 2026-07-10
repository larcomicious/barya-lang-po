using UnityEngine;
using TMPro;
using System;

public class SimulationPanelController : MonoBehaviour
{
    [Header("Header")]
    [SerializeField] private TMP_Text weekText;
    [SerializeField] private TMP_Text timerText;

    [Header("Fleet")]
    [SerializeField] private FleetStatusRow[] fleetRows;

    public void Initialize(GameManager gameManager)
    {
        weekText.text = $"Week {gameManager.CurrentWeek}";

        for (int i = 0; i < fleetRows.Length; i++)
        {
            fleetRows[i].Initialize(gameManager.Fleet[i]);
        }
    }

    public void RefreshFleet()
    {
        foreach (FleetStatusRow row in fleetRows)
        {
            row.Refresh();
        }
    }

    public void SetRemainingTime(float seconds)
    {
        TimeSpan time = TimeSpan.FromSeconds(seconds);
            
        timerText.text = time.ToString(@"mm\:ss");
    }

    public void RefreshEarnings()
    {
        foreach (FleetStatusRow row in fleetRows)
        {
            row.RefreshEarnings();
        }
    }
}
