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


    public Driver(string name)
    {
        Name = name;
        Trust = 50;
        Agreement = DriverAgreement.Balanced;
    }

    public void ChangeTrust(int amount)
    {
        Trust += amount;
    }

}