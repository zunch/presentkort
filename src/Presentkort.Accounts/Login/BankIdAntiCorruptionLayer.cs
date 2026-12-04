using Presentkort.Simulators.BankId;

namespace Presentkort.Accounts.Login;

/// <summary>
/// The anti-corruption layer towards BankID: translates the provider's start and collect into the
/// Accounts module's concepts. In test mode it talks to the BankID simulator; going live replaces only this layer.
/// </summary>
internal sealed class BankIdAntiCorruptionLayer(IBankIdSimulator simulator)
{
    /// <summary>Starts an identification and gives the address the tester is sent to in order to identify.</summary>
    public async Task<BankIdStart> StartAsync(string returnUrl, CancellationToken ct)
    {
        var order = await simulator.StartOrderAsync(returnUrl, ct);
        return new BankIdStart(order.OrderReference, order.SimulatorUrl);
    }

    /// <summary>The identified person, or null when the identification was cancelled, failed or is unknown.</summary>
    public async Task<BankIdIdentity?> CollectAsync(string orderReference, CancellationToken ct)
    {
        var result = await simulator.CollectAsync(orderReference, ct);
        return result is { Status: BankIdStatus.Complete, PersonalIdentityNumber: { } number, Name: { } name }
            ? new BankIdIdentity(number, name)
            : null;
    }
}

internal sealed record BankIdStart(string OrderReference, string Url);

internal sealed record BankIdIdentity(string PersonalIdentityNumber, string Name);
