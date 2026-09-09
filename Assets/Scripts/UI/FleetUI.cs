using System.Collections.Generic;
using UnityEngine;

public class FleetUI : MonoBehaviour
{
    [Header("Roster")]
    [SerializeField] private Transform rosterContainer;
    [SerializeField] private JeepneyRosterRow rosterRowPrefab;

    [Header("Driver Profile")]
    [SerializeField] private DriverProfileUI driverProfileUI;

    private PlanningState planningState;
    private GameSessionData session;

    private readonly List<JeepneyRosterRow> rosterRows = new();

    private Jeepney selectedJeepney;

    public void Initialize(
        PlanningState state,
        GameSessionData gameSession)
    {
        planningState = state;
        session = gameSession;

        driverProfileUI.Initialize(planningState);

        BuildRoster();

        if (session.Fleet.Count > 0)
        {
            SelectJeepney(session.Fleet[0]);
        }
    }

    public void Refresh()
    {
        foreach (JeepneyRosterRow row in rosterRows)
        {
            row.Refresh();
        }

        if (selectedJeepney != null)
        {
            driverProfileUI.Refresh();
        }
    }

    private void BuildRoster()
    {
        ClearRoster();

        foreach (Jeepney jeepney in session.Fleet)
        {
            JeepneyRosterRow row =
                Instantiate(
                    rosterRowPrefab,
                    rosterContainer
                );

            row.Initialize(
                jeepney,
                SelectJeepney
            );

            rosterRows.Add(row);
        }
    }

    private void SelectJeepney(Jeepney jeepney)
    {
        if (jeepney == null)
            return;

        selectedJeepney = jeepney;

        foreach (JeepneyRosterRow row in rosterRows)
        {
            row.SetSelected(false);
        }

        JeepneyRosterRow selectedRow = rosterRows.Find(row => row.GetJeepney() == jeepney);

        if (selectedRow != null)
        {
            selectedRow.SetSelected(true);
        }

        driverProfileUI.ShowJeepney(jeepney);
    }

    private void ClearRoster()
    {
        foreach (Transform child in rosterContainer)
        {
            Destroy(child.gameObject);
        }

        rosterRows.Clear();
    }

    public void Cleanup()
    {
        driverProfileUI.Hide();

        ClearRoster();

        selectedJeepney = null;
        planningState = null;
        session = null;
    }
}