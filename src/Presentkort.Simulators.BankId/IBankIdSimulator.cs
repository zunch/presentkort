namespace Presentkort.Simulators.BankId;

/// <summary>
/// The BankID simulator's public functions, shaped like a real BankID service's start and collect: an order is
/// started, the tester chooses an identity and an outcome on the simulator page, and the result is collected once.
/// </summary>
public interface IBankIdSimulator
{
    /// <summary>
    /// Starts an order. When an outcome has been chosen the simulator sends the tester to
    /// <paramref name="returnUrl"/> with <c>order=&lt;order reference&gt;</c> added.
    /// </summary>
    Task<BankIdOrder> StartOrderAsync(string returnUrl, CancellationToken ct = default);

    /// <summary>Collects the order's result; a finished result is handed out only once.</summary>
    Task<BankIdResult> CollectAsync(string orderReference, CancellationToken ct = default);
}

/// <param name="OrderReference">The order's reference.</param>
/// <param name="SimulatorUrl">The simulator page where the tester chooses an identity and an outcome.</param>
public sealed record BankIdOrder(string OrderReference, string SimulatorUrl);

public sealed record BankIdResult(BankIdStatus Status, string? PersonalIdentityNumber = null, string? Name = null);

public enum BankIdStatus
{
    /// <summary>No order with the reference is waiting to be collected.</summary>
    Unknown,
    Pending,
    Complete,
    Cancelled,
    Failed,
}
