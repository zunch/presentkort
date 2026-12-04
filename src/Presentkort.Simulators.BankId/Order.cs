namespace Presentkort.Simulators.BankId;

internal sealed class Order
{
    public Guid Reference { get; init; }
    public required string ReturnUrl { get; init; }
    public DateTimeOffset StartedAt { get; init; }
    public BankIdStatus Status { get; set; } = BankIdStatus.Pending;
    public string? PersonalIdentityNumber { get; set; }
    public string? Name { get; set; }
    public bool Collected { get; set; }
}
