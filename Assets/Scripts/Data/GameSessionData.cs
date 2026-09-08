using UnityEngine;
using System.Collections.Generic;
using System;

public class GameSessionData : ScriptableObject
{
    public float dayDuration, numberOfDaysInWeek;
    private int Capital;
    private int CurrentWeek;

    public List<Jeepney> Fleet = new();
    public List<WeeklyReport> WeeklyReports = new();

    public void InitializeGameElements()
    {
        CurrentWeek = 1;
        Capital = 15000; // initial capital
        
        Fleet.Clear();
        WeeklyReports.Clear();
        
        CreateFleet();
    }

    public void SetSimulationVariables(float dur, float num)
    {
        dayDuration = dur;
        numberOfDaysInWeek = num;
    }

    // note to self: outsource this somtime in the future! probably via .asset files or import files like json
    private void CreateFleet()
    {
        Driver driver1 = new Driver("Mang Tani");
        Driver driver2 = new Driver("Aling Cora");
        Driver driver3 = new Driver("Ka Noel");

        Jeepney jeepney1 = new Jeepney("j1", "Bulalakaw");
        Jeepney jeepney2 = new Jeepney("j2", "Bagsik Prime");
        Jeepney jeepney3 = new Jeepney("j3", "Jeeperson");

        jeepney1.SetDriver(driver1);
        jeepney2.SetDriver(driver2);
        jeepney3.SetDriver(driver3);

        Fleet.Add(jeepney1);
        Fleet.Add(jeepney2);
        Fleet.Add(jeepney3);

        Debug.Log($"Initialized Week {CurrentWeek}");
        Debug.Log($"Starting Capital: ₱{Capital}");
        Debug.Log($"Fleet Size: {Fleet.Count}");
    }
}
