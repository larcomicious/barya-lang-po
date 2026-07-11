using UnityEngine;

public class SimulationManager : MonoBehaviour
{

    [Header("References")]
    [SerializeField] private GameManager gameManager;

    [SerializeField] private SimulationPanelController simulationPanel;


    [SerializeField] private float dayDuration;
    [SerializeField] private float numberOfDaysInWeek;
    private float simulationDuration;
    private float remainingTime;
    private bool isRunning = false; 


    public float boundary = 500f; // will get changed somewhere in the future
    public float earningInterval = 5f; // here for now, but ideally jeeps have their own rate as well
    private float currentTotalEarnings;
    private float expectedTotalEarnings; // can also possibly change in the future


    public void StartSimulation()
    {
        simulationDuration = dayDuration * numberOfDaysInWeek;
        remainingTime = simulationDuration;

        currentTotalEarnings = 0f;
        expectedTotalEarnings = boundary * numberOfDaysInWeek * gameManager.Fleet.Count; // expected earnings for the week

        isRunning = true;

        simulationPanel.Initialize(gameManager);
        simulationPanel.RefreshFleet();
        simulationPanel.SetCurrentTotalEarnings(currentTotalEarnings, expectedTotalEarnings);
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
            simulationPanel.RefreshRowEarnings();
            Debug.Log("Earning Opportunity Triggered");

            // update total expected earnings display
        }

        // payout whenever a day ends
        if (remainingTime % dayDuration < Time.deltaTime)
        {
            Debug.Log("Day Ended, Paying Out Earnings");
            EndOfDayPayOutEarnings();
            simulationPanel.RefreshRowEarnings();

            Debug.Log("Degrade Jeeps");
            DegradeJeeps();

        }

        simulationPanel.RefreshFleet();
        simulationPanel.SetRemainingTime(remainingTime);
    }

    private void EndOfDayPayOutEarnings()
    {
        float totalExpectedEarnings = 0;
        foreach (Jeepney jeep in gameManager.Fleet)
        {
            totalExpectedEarnings += jeep.PayOutEarnings();
        }

        currentTotalEarnings += totalExpectedEarnings;

        // simulationPanel.RefreshRowEarnings();
        simulationPanel.SetCurrentTotalEarnings(currentTotalEarnings, expectedTotalEarnings);
    }

    private void EarningOpportunity()
    {
        foreach (Jeepney jeepney in gameManager.Fleet)
        {
            jeepney.GenerateIncome();
            // Debug.Log($"{jeepney.AssignedDriver.Agreement}, min: {jeepney.EarningsVarianceMin}, max: {jeepney.EarningsVarianceMax}, degradeChance: {jeepney.DegradeChance}");
        }
    }

    private void DegradeJeeps()
    {
        foreach (Jeepney jeepney in gameManager.Fleet)
        {
            jeepney.DegradeJeep();
            // Debug.Log($"{jeepney.Name}'s condition is: {jeepney.Condition}");
        }
    }


    private void EndSimulation()
    {
        isRunning = false;
        gameManager.OnSimulationEnded();
    }
}
