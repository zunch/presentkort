using System.Reflection;

namespace Presentkort.Web;

/// <summary>The modules whose pages the app routes to, in addition to the host's own.</summary>
internal static class ModulePages
{
    public static readonly Assembly[] Assemblies =
    [
        typeof(Presentkort.Accounts.AccountsModule).Assembly,
        typeof(Presentkort.Simulators.BankId.BankIdSimulatorModule).Assembly,
        typeof(Presentkort.Simulators.PaymentProvider.PaymentProviderSimulatorModule).Assembly,
    ];
}
