namespace DatabaseConcurrencySample.Data.Entities;

public class Account
{
    public Guid Id { get; set; }

    public string Number { get; set; } = null!;

    public DateTimeOffset LastUpdate { get; set; }

    public double Amount { get; set; }

    public byte[] Version { get; set; } = null!;
}
