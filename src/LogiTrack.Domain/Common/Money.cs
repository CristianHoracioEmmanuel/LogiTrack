namespace LogiTrack.Domain.Common;
using LogiTrack.SharedKernel.Base;

public sealed class Money : ValueObject
{
    public static readonly Money Zero = new(0m, "USD");
    public decimal Amount { get; }
    public string Currency { get; } = string.Empty;
    private Money() { }
    public Money(decimal amount, string currency)
    {
        if (amount < 0) throw new ArgumentException("Amount cannot be negative.", nameof(amount));
        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
            throw new ArgumentException("Currency must be ISO 4217 (3 chars).", nameof(currency));
        Amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        Currency = currency.ToUpperInvariant();
    }
    public Money Add(Money other) { EnsureSame(other); return new Money(Amount + other.Amount, Currency); }
    public Money Subtract(Money other)
    {
        EnsureSame(other);
        var r = Amount - other.Amount;
        if (r < 0) throw new InvalidOperationException("Subtraction cannot result in negative amount.");
        return new Money(r, Currency);
    }
    public Money Multiply(decimal factor)
    {
        if (factor < 0) throw new ArgumentException("Factor cannot be negative.", nameof(factor));
        return new Money(Amount * factor, Currency);
    }
    public bool IsGreaterThan(Money other) { EnsureSame(other); return Amount > other.Amount; }
    public bool IsZero() => Amount == 0m;
    private void EnsureSame(Money other)
    {
        if (Currency != other.Currency)
            throw new InvalidOperationException($"Cannot operate on different currencies: {Currency} and {other.Currency}.");
    }
    protected override IEnumerable<object?> GetEqualityComponents() { yield return Amount; yield return Currency; }
    public override string ToString() => $"{Amount:F2} {Currency}";
}
