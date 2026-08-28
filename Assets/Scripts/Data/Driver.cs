using System;
using System.Runtime.CompilerServices;
using Unity.Properties;
using UnityEngine.UIElements;

public enum DriverAgreement
{
    PushCollections,
    Balanced,
    ProtectJeep
}

[Serializable]
public class Driver : INotifyBindablePropertyChanged
{
    private string name;
    private int trust;
    private DriverAgreement agreement;

    public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

    [CreateProperty]
    public string Name
    {
        get => name;
        set
        {
            if (name == value)
                return;

            name = value;
            Notify();
        }
    }

    [CreateProperty]
    public int Trust
    {
        get => trust;
        private set
        {
            if (trust == value)
                return;

            trust = value;
            Notify();
        }
    }

    [CreateProperty]
    public DriverAgreement Agreement
    {
        get => agreement;
        set
        {
            if (agreement == value)
                return;

            agreement = value;
            Notify();
        }
    }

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

    private void Notify(
        [CallerMemberName] string property = "")
    {
        propertyChanged?.Invoke(
            this,
            new BindablePropertyChangedEventArgs(property)
        );
    }
}