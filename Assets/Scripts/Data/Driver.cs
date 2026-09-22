using System;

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
    public int Fatigue { get; private set; } // 0–39 Low fatigue 40–59 Moderate 60–79 High 80–100 Severe
    public bool IsAvailable { get; private set; }
    public bool HasResigned { get; private set; }

    public Driver(string name)
    {
        Name = name;
        Trust = 50;
        Agreement = DriverAgreement.Balanced;
        Fatigue = 0;
        IsAvailable = true;
        HasResigned = false;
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

    public void BecomeAvailable()
    {
        if (HasResigned)
            return;

        IsAvailable = true;
    }
    public void BecomeUnavailable()
    {
        IsAvailable = false;
    }

    public void Resign()
    {
        HasResigned = true;
        IsAvailable = false;
    }
}