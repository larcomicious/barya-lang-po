using UnityEngine;
using UnityEngine.UIElements;
using Unity.Properties;
using System.Collections.Generic;
using System;

public class GameSessionData : ScriptableObject, INotifyBindablePropertyChanged
{
    public float dayDuration, numberOfDaysInWeek;
    private int capital;
    private int currentWeek;

    private List<Jeepney> fleet = new();
    private List<WeeklyReport> weeklyReports = new();

    public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;
    
    [CreateProperty]
    public int CurrentWeek
    {
        get => currentWeek;
        set
        {
            if (currentWeek == value)
                return;
            currentWeek = value;
            Notify();
        }
    }
    [CreateProperty]
    public int Capital
    {
        get => capital;
        set
        {
            if (capital == value)
                return;

            capital = value;
            Notify();
        }
    }

    [CreateProperty]
    public List<WeeklyReport> WeeklyReports
    {
        get => weeklyReports;
        set
        {
            if (weeklyReports == value)
                return;

            weeklyReports = value;
            Notify();
        }
    }

    [CreateProperty]
    public List<Jeepney> Fleet
    {
        get => fleet;
        set
        {
            if (fleet == value)
                return;

            fleet = value;
            Notify();
        }
    }

    private void Notify(
        [System.Runtime.CompilerServices.CallerMemberName] string property = "")
    {
        propertyChanged?.Invoke(
            this,
            new BindablePropertyChangedEventArgs(property)
        );
    }

    public void InitializeGameElements()
    {
        currentWeek = 1;
        capital = 15000; // initial capital
        
        fleet.Clear();
        weeklyReports.Clear();
        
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

        fleet.Add(jeepney1);
        fleet.Add(jeepney2);
        fleet.Add(jeepney3);

        Debug.Log($"Initialized Week {currentWeek}");
        Debug.Log($"Starting Capital: ₱{capital}");
        Debug.Log($"Fleet Size: {fleet.Count}");
    }
}
