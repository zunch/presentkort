using Presentkort.Accounts;
using Presentkort.Listings;
using Presentkort.PaymentProvider;
using Presentkort.Shared.Configuration;
using Presentkort.Shared.GiftCardCodes;
using Presentkort.Shared.Persistence;
using Presentkort.Shared.Polling;
using Presentkort.Simulators.BankId;
using Presentkort.Simulators.PaymentProvider;
using Presentkort.Web;
using Presentkort.Web.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddAppSettings();
builder.Services.AddGiftCardCodeProtection();
builder.Services.AddPresentkortPersistence();
builder.Services.AddPoller();
builder.Services.AddAccounts();
builder.Services.AddListings();
builder.Services.AddPaymentProvider();
builder.Services.AddBankIdSimulator();
builder.Services.AddPaymentProviderSimulator();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseRequestLocalization("sv-SE");
app.UseAuthentication();
app.UseAuthorization();
app.UseEmailGate();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapAccounts();
app.MapPaymentProvider();
app.MapRazorComponents<App>()
    .AddAdditionalAssemblies(ModulePages.Assemblies);

app.Run();

public partial class Program;
