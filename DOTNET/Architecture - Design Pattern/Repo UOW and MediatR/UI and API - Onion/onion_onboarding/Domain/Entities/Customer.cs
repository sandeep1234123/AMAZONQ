using System;

namespace Domain.Entities;

public class Customer
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string ConsumerName { get; private set; }
    public string MobileNumber { get; private set; }

    public Customer(string consumerName, string mobileNumber)
    {
        ConsumerName = consumerName ?? throw new ArgumentException("Required");
        MobileNumber = mobileNumber;
    }
    // Domain Rule — Encapsulated update
    public void Update(string consumerName, string mobileNumber)
    {
        UpdateInternal(consumerName, mobileNumber);
    }
    private void UpdateInternal(string consumerName, string mobileNumber)
    {
        ConsumerName = consumerName;
        MobileNumber = mobileNumber;
    }

}

