using Presentkort.Accounts;
using Presentkort.Shared.Configuration;
using Presentkort.Shared.Persistence;
using Presentkort.Simulators.BankId;
using Presentkort.Web;
using Presentkort.Web.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddAppSettings();
builder.Services.AddPresentkortPersistence();
builder.Services.AddAccounts();
builder.Services.AddBankIdSimulator();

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
app.MapRazorComponents<App>()
    .AddAdditionalAssemblies(ModulePages.Assemblies);

app.Run();

public partial class Program;
