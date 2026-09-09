using System;
using System.Runtime.CompilerServices;

public enum DriverAgreement
{
    PushCollections,
    Balanced,
    ProtectJeep
}

[Serializable]
public class Driver
{
    public string Name;
    public int Trust;
    public DriverAgreement Agreement;

    public int Fatigue { get; private set; }

    public Driver(string name)
    {
        Name = name;
        Trust = 50;
        Agreement = DriverAgreement.Balanced;
        Fatigue = 0;
    }

    public void AddTrust(int amount)
    {
        Trust = Math.Clamp(Trust + amount, 0, 100);
    }

    public void ReduceTrust(int amount)
    {
        Trust = Math.Clamp(Trust - amount, 0, 100);
    }

    public void AddFatigue(int amount)
    {
        Fatigue = Math.Clamp(Fatigue + amount, 0, 100);
    }

    public void ReduceFatigue(int amount)
    {
        Fatigue = Math.Clamp(Fatigue - amount, 0, 100);
    }

    public void ResetFatigue()
    {
        Fatigue = 0;
    }
}