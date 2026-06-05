namespace LogiTrack.Domain.Common;
using LogiTrack.SharedKernel.Base;

public sealed class Address : ValueObject
{
    public string Street { get; } = string.Empty;
    public string City { get; } = string.Empty;
    public string State { get; } = string.Empty;
    public string PostalCode { get; } = string.Empty;
    public string CountryCode { get; } = string.Empty;
    private Address() { }
    public Address(string street, string city, string state, string postalCode, string countryCode)
    {
        if (string.IsNullOrWhiteSpace(street)) throw new ArgumentException("Street required.", nameof(street));
        if (string.IsNullOrWhiteSpace(city)) throw new ArgumentException("City required.", nameof(city));
        if (string.IsNullOrWhiteSpace(postalCode)) throw new ArgumentException("PostalCode required.", nameof(postalCode));
        if (string.IsNullOrWhiteSpace(countryCode) || countryCode.Length != 2)
            throw new ArgumentException("CountryCode must be ISO 3166-1 alpha-2.", nameof(countryCode));
        Street = street.Trim(); City = city.Trim(); State = state?.Trim() ?? string.Empty;
        PostalCode = postalCode.Trim(); CountryCode = countryCode.Trim().ToUpperInvariant();
    }
    protected override IEnumerable<object?> GetEqualityComponents()
    { yield return Street; yield return City; yield return State; yield return PostalCode; yield return CountryCode; }
    public override string ToString() => $"{Street}, {City}, {PostalCode}, {CountryCode}";
}
