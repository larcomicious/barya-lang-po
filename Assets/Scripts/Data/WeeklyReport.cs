using System;
using System.Collections.Generic;
using Unity.Properties;
using UnityEngine.UIElements;

[Serializable]
public class WeeklyReport : INotifyBindablePropertyChanged
{
    private int weekNumber;
    private int boundaryIncome;
    private int maintenanceExpenses;
    private int eventExpenses;
    private int netIncome;
    private int startingCapital;
    private int endingCapital;

    public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

    [CreateProperty]
    public int WeekNumber
    {
        get => weekNumber;
        set
        {
            if (weekNumber == value)
                return;

            weekNumber = value;
            Notify();
        }
    }

    [CreateProperty]
    public int BoundaryIncome
    {
        get => boundaryIncome;
        set
        {
            if (boundaryIncome == value)
                return;

            boundaryIncome = value;
            Notify();
        }
    }

    [CreateProperty]
    public int MaintenanceExpenses
    {
        get => maintenanceExpenses;
        set
        {
            if (maintenanceExpenses == value)
                return;

            maintenanceExpenses = value;
            Notify();
        }
    }

    [CreateProperty]
    public int EventExpenses
    {
        get => eventExpenses;
        set
        {
            if (eventExpenses == value)
                return;

            eventExpenses = value;
            Notify();
        }
    }

    [CreateProperty]
    public int NetIncome
    {
        get => netIncome;
        set
        {
            if (netIncome == value)
                return;

            netIncome = value;
            Notify();
        }
    }

    [CreateProperty]
    public int StartingCapital
    {
        get => startingCapital;
        set
        {
            if (startingCapital == value)
                return;

            startingCapital = value;
            Notify();
        }
    }

    [CreateProperty]
    public int EndingCapital
    {
        get => endingCapital;
        set
        {
            if (endingCapital == value)
                return;

            endingCapital = value;
            Notify();
        }
    }

    [CreateProperty]
    public List<string> Summary { get; set; } = new();

    private List<JeepneySnapshot> fleetSnapshot = new();

    [CreateProperty]
    public List<JeepneySnapshot> FleetSnapshot
    {
        get => fleetSnapshot;
        set => fleetSnapshot = value;
    }

    private void Notify(
        [System.Runtime.CompilerServices.CallerMemberName] string property = "")
    {
        propertyChanged?.Invoke(
            this,
            new BindablePropertyChangedEventArgs(property)
        );
    }
}