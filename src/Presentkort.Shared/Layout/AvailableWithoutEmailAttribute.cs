namespace Presentkort.Shared.Layout;

/// <summary>
/// Marks a page that a logged-in account without an email address may open, such as the create-account page and the
/// simulators. Every other app page sends such an account to the create-account page.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class AvailableWithoutEmailAttribute : Attribute;
