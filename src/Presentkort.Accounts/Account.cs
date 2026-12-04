namespace Presentkort.Accounts;

internal sealed class Account
{
    public Guid Id { get; init; }
    public required string PersonalIdentityNumber { get; init; }
    public required string Name { get; init; }
    public string? Email { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
}
