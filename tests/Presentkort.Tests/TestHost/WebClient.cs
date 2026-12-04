using System.Net;
using System.Text.RegularExpressions;

namespace Presentkort.Tests.TestHost;

/// <summary>
/// A browser without JavaScript against the test host: follows redirects, keeps cookies, and submits the app's
/// static SSR forms with their antiforgery token.
/// </summary>
public sealed partial class WebClient(PresentkortApp app) : IDisposable
{
    private readonly HttpClient _http = app.CreateClient(new() { AllowAutoRedirect = true, HandleCookies = true });

    public Uri? Url { get; private set; }

    public string Html { get; private set; } = "";

    /// <summary>The page's HTML with entities decoded, so that text with Swedish letters can be searched for.</summary>
    public string Text => WebUtility.HtmlDecode(Html);

    public HttpStatusCode Status { get; private set; }

    public async Task OpenAsync(string url)
    {
        await KeepAsync(await _http.GetAsync(url));
    }

    /// <summary>Submits the form named <paramref name="form"/> on the open page.</summary>
    public Task SubmitAsync(string form, params (string Name, string Value)[] fields) => PostAsync(Url!.PathAndQuery, form, fields);

    /// <summary>
    /// Posts the form named <paramref name="form"/> to <paramref name="url"/> with the open page's antiforgery token, as a
    /// post made directly rather than from the page that shows the form.
    /// </summary>
    public async Task PostAsync(string url, string form, params (string Name, string Value)[] fields)
    {
        var token = AntiforgeryToken().Match(Html);
        Assert.True(token.Success, $"No antiforgery token on {Url} ({Status})");
        var content = new List<KeyValuePair<string, string>>
        {
            new("__RequestVerificationToken", WebUtility.HtmlDecode(token.Groups[1].Value)),
            new("_handler", form),
        };
        content.AddRange(fields.Select(f => new KeyValuePair<string, string>(f.Name, f.Value)));
        await KeepAsync(await _http.PostAsync(url, new FormUrlEncodedContent(content)));
    }

    /// <summary>The whole login with a new test identity, with an email address on the account's first login.</summary>
    public async Task LogInAsync(string personalIdentityNumber, string name, string email = "test@exempel.se")
    {
        await OpenAsync("/login");
        await SubmitAsync("login");
        await SubmitAsync("bankid-simulator",
            ("Choice", "new"), ("PersonalIdentityNumber", personalIdentityNumber), ("Name", name), ("Outcome", "Complete"));
        if (Url!.AbsolutePath == "/create-account")
        {
            await SubmitAsync("create-account", ("Email", email));
        }
    }

    private async Task KeepAsync(HttpResponseMessage response)
    {
        Url = response.RequestMessage!.RequestUri;
        Status = response.StatusCode;
        Html = await response.Content.ReadAsStringAsync();
    }

    public void Dispose() => _http.Dispose();

    [GeneratedRegex("name=\"__RequestVerificationToken\" value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryToken();
}
