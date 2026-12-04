using Microsoft.EntityFrameworkCore;
using Presentkort.Shared.Persistence;

namespace Presentkort.Simulators.BankId;

internal sealed class BankIdSimulator(BankIdSimulatorDbContext db, UnitOfWork unitOfWork, TimeProvider time) : IBankIdSimulator
{
    public const string PagePath = "/simulator/bankid";

    public async Task<BankIdOrder> StartOrderAsync(string returnUrl, CancellationToken ct = default)
    {
        var order = new Order { Reference = Guid.NewGuid(), ReturnUrl = returnUrl, StartedAt = time.GetUtcNow() };
        await unitOfWork.RunAsync(async t =>
        {
            db.Orders.Add(order);
            await db.SaveChangesAsync(t);
        }, ct);
        return new BankIdOrder(order.Reference.ToString(), $"{PagePath}?order={order.Reference}");
    }

    public async Task<BankIdResult> CollectAsync(string orderReference, CancellationToken ct = default)
    {
        if (!Guid.TryParse(orderReference, out var reference))
        {
            return new BankIdResult(BankIdStatus.Unknown);
        }

        return await unitOfWork.RunAsync(async t =>
        {
            var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(o => o.Reference == reference && !o.Collected, t);
            if (order is null)
            {
                return new BankIdResult(BankIdStatus.Unknown);
            }

            if (order.Status == BankIdStatus.Pending)
            {
                return new BankIdResult(BankIdStatus.Pending);
            }

            var taken = await db.Orders
                .Where(o => o.Reference == reference && !o.Collected)
                .ExecuteUpdateAsync(o => o.SetProperty(x => x.Collected, true), t);
            return taken == 1
                ? new BankIdResult(order.Status, order.PersonalIdentityNumber, order.Name)
                : new BankIdResult(BankIdStatus.Unknown);
        }, ct);
    }

    /// <summary>The pending order the simulator page shows, or null.</summary>
    internal Task<Order?> FindPendingAsync(Guid reference, CancellationToken ct) =>
        db.Orders.SingleOrDefaultAsync(o => o.Reference == reference && o.Status == BankIdStatus.Pending, ct);

    /// <summary>Saves the tester's choice and returns the address the tester is sent back to.</summary>
    internal async Task<string> CompleteAsync(Order order, BankIdStatus outcome, TestIdentity? identity, CancellationToken ct)
    {
        order.Status = outcome;
        order.PersonalIdentityNumber = identity?.PersonalIdentityNumber;
        order.Name = identity?.Name;
        await unitOfWork.RunAsync(t => db.SaveChangesAsync(t), ct);
        var separator = order.ReturnUrl.Contains('?') ? '&' : '?';
        return $"{order.ReturnUrl}{separator}order={order.Reference}";
    }
}
