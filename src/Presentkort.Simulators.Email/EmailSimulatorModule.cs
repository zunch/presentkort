namespace Presentkort.Simulators.Email;

/// <summary>The email simulator with one inbox per account in the app. Filled by later stories.</summary>
public static class EmailSimulatorModule
{
    /// <summary>The prefix of the module's tables; the architecture test allows the module only such tables.</summary>
    public const string TablePrefix = "email_simulator_";
}
