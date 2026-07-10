[System.Serializable]

public class Driver
{
    public string Name;
    public int Trust;
    public DriverAgreement Agreement;

    public Driver(string name)
    {
        Name = name;
        Trust = 50; // starting value for now
        Agreement = DriverAgreement.Balanced;
    }
}