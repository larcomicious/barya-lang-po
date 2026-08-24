using UnityEngine;
using TMPro;
using System;

public class SimulationPanelController : MonoBehaviour
{
    [SerializeField] private TMP_Text weekText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text capitalText;

    [SerializeField] private FleetStatusRow[] fleetRows;

    [SerializeField] private TMP_Text expectedEarningsText;
    [SerializeField] private EventPanelController eventPanel;
    // [SerializeField] private GameObject eventPanel;

    public void Initialize(GameManager gameManager)
    {
        for (int i = 0; i < fleetRows.Length; i++)
        {
            fleetRows[i].Initialize(gameManager.Fleet[i]);
        }

        eventPanel.Initialize();
        UpdateHeader(gameManager);
    }

    public void UpdateHeader(GameManager gameManager)
    {
        weekText.text = $"Week {gameManager.CurrentWeek}";
        RefreshCapital(gameManager.Capital);
        RefreshFleet();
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

    public void RefreshRowEarnings()
    {
        foreach (FleetStatusRow row in fleetRows)
        {
            row.RefreshEarnings();
        }
    }

    public void RefreshCapital(int newCapital)
    {
        capitalText.text = $"Capital: ₱{newCapital}";
    }

    public void SetCurrentTotalEarnings(float totalEarnings, float expectedTotalEarnings)
    {
        expectedEarningsText.text = $"Current Total Earnings: ₱{totalEarnings:0} / ₱{expectedTotalEarnings:0}";
    }

    public void ShowEvent(GameEvent gameEvent, SimulationManager manager)
    {
        eventPanel.Show(gameEvent, manager);
    }

    public void HideEvent()
    {
        eventPanel.Hide();
    }
}
