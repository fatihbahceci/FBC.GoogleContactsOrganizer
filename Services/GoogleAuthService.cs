using FBC.DBRepository;
using FBC.GoogleContactsOrganizer.Data.Repositories;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.PeopleService.v1;
using Google.Apis.Services;
using Google.Apis.Util.Store;

namespace FBC.GoogleContactsOrganizer.Services;

public class GoogleAuthService
{
    private readonly SettingRepository _settingRepo;
    private readonly IConfiguration _configuration;

    private static readonly string[] Scopes = new[]
    {
        PeopleServiceService.Scope.Contacts,
        PeopleServiceService.Scope.ContactsReadonly,
        "https://www.googleapis.com/auth/userinfo.email",
        "https://www.googleapis.com/auth/userinfo.profile"
    };

    public GoogleAuthService(SettingRepository settingRepo, IConfiguration configuration)
    {
        _settingRepo = settingRepo;
        _configuration = configuration;
    }

    public async Task<string?> GetSettingAsync(string key, CancellationToken ct = default)
    {
        var setting = await _settingRepo.GetAsync(x => x.Key == key, cancellationToken: ct);
        return setting?.Value;
    }

    public async Task SetSettingAsync(string key, string value, CancellationToken ct = default)
    {
        var setting = await _settingRepo.GetAsync(x => x.Key == key, cancellationToken: ct);
        if (setting is null)
        {
            setting = new Models.Setting { Key = key, Value = value };
            await _settingRepo.ApplyOperation(EntityOperation.Create, setting, alsoValidate: false);
        }
        else
        {
            setting.Value = value;
            await _settingRepo.ApplyOperation(EntityOperation.Update, setting, alsoValidate: false);
        }
    }

    public async Task<string> GetAuthModeAsync(CancellationToken ct = default)
    {
        return await GetSettingAsync("AuthMode", ct) ?? "desktop";
    }

    // ===================== WEB FLOW =====================

    public async Task<string> GetAuthorizationUrlAsync(CancellationToken ct = default)
    {
        var clientId = await GetSettingAsync("ClientId", ct)
            ?? throw new InvalidOperationException("ClientId not configured");
        var clientSecret = await GetSettingAsync("ClientSecret", ct)
            ?? throw new InvalidOperationException("ClientSecret not configured");
        var redirectUri = GetRedirectUri();

        var flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = new ClientSecrets { ClientId = clientId, ClientSecret = clientSecret },
            Scopes = Scopes
        });

        var codeRequestUrl = flow.CreateAuthorizationCodeRequest(redirectUri);
        var uri = codeRequestUrl.Build();
        var uriBuilder = new UriBuilder(uri);
        var query = System.Web.HttpUtility.ParseQueryString(uriBuilder.Query);
        query["access_type"] = "offline";
        query["prompt"] = "consent";
        uriBuilder.Query = query.ToString();
        return uriBuilder.ToString();
    }

    public async Task ExchangeCodeAsync(string code, CancellationToken ct = default)
    {
        var clientId = await GetSettingAsync("ClientId", ct)
            ?? throw new InvalidOperationException("ClientId not configured");
        var clientSecret = await GetSettingAsync("ClientSecret", ct)
            ?? throw new InvalidOperationException("ClientSecret not configured");
        var redirectUri = GetRedirectUri();

        var flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = new ClientSecrets { ClientId = clientId, ClientSecret = clientSecret },
            Scopes = Scopes
        });

        var tokenResponse = await flow.ExchangeCodeForTokenAsync("user", code, redirectUri, ct);

        await SetSettingAsync("AccessToken", tokenResponse.AccessToken ?? "", ct);
        await SetSettingAsync("RefreshToken", tokenResponse.RefreshToken ?? "", ct);
        await SetSettingAsync("TokenExpiry", tokenResponse.ExpiresInSeconds?.ToString() ?? "", ct);
        await SetSettingAsync("TokenIssuedUtc", tokenResponse.IssuedUtc.ToString("o"), ct);
    }

    // ===================== DESKTOP FLOW =====================

    public async Task AuthorizeDesktopAsync(CancellationToken ct = default)
    {
        var clientId = await GetSettingAsync("ClientId", ct)
            ?? throw new InvalidOperationException("ClientId not configured");
        var clientSecret = await GetSettingAsync("ClientSecret", ct)
            ?? throw new InvalidOperationException("ClientSecret not configured");

        // GoogleWebAuthorizationBroker opens the default browser,
        // listens on a local loopback port, and handles the entire flow.
        var credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
            new ClientSecrets { ClientId = clientId, ClientSecret = clientSecret },
            Scopes,
            "user",
            ct,
            new NullDataStore());

        await SetSettingAsync("AccessToken", credential.Token.AccessToken ?? "", ct);
        await SetSettingAsync("RefreshToken", credential.Token.RefreshToken ?? "", ct);
        await SetSettingAsync("TokenExpiry", credential.Token.ExpiresInSeconds?.ToString() ?? "", ct);
        await SetSettingAsync("TokenIssuedUtc", credential.Token.IssuedUtc.ToString("o"), ct);
    }

    // ===================== SHARED =====================

    public async Task<PeopleServiceService?> GetPeopleServiceAsync(CancellationToken ct = default)
    {
        var clientId = await GetSettingAsync("ClientId", ct);
        var clientSecret = await GetSettingAsync("ClientSecret", ct);
        var accessToken = await GetSettingAsync("AccessToken", ct);
        var refreshToken = await GetSettingAsync("RefreshToken", ct);

        if (string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(clientSecret) ||
            string.IsNullOrEmpty(accessToken))
            return null;

        var flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = new ClientSecrets { ClientId = clientId, ClientSecret = clientSecret },
            Scopes = Scopes
        });

        var tokenResponse = new TokenResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken
        };

        var tokenIssuedStr = await GetSettingAsync("TokenIssuedUtc", ct);
        if (DateTime.TryParse(tokenIssuedStr, out var issuedUtc))
            tokenResponse.IssuedUtc = issuedUtc;

        var expiryStr = await GetSettingAsync("TokenExpiry", ct);
        if (long.TryParse(expiryStr, out var expiresIn))
            tokenResponse.ExpiresInSeconds = expiresIn;

        var credential = new UserCredential(flow, "user", tokenResponse);

        if (credential.Token.IsStale)
        {
            await credential.RefreshTokenAsync(ct);
            await SetSettingAsync("AccessToken", credential.Token.AccessToken ?? "", ct);
            await SetSettingAsync("TokenIssuedUtc", credential.Token.IssuedUtc.ToString("o"), ct);
        }

        return new PeopleServiceService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "FBC.GoogleContactsOrganizer"
        });
    }

    public async Task<bool> IsAuthenticatedAsync(CancellationToken ct = default)
    {
        var accessToken = await GetSettingAsync("AccessToken", ct);
        return !string.IsNullOrEmpty(accessToken);
    }

    public async Task DisconnectAsync(CancellationToken ct = default)
    {
        await SetSettingAsync("AccessToken", "", ct);
        await SetSettingAsync("RefreshToken", "", ct);
        await SetSettingAsync("TokenExpiry", "", ct);
        await SetSettingAsync("TokenIssuedUtc", "", ct);
        await SetSettingAsync("ConnectedEmail", "", ct);
    }

    private string GetRedirectUri()
    {
        var urls = _configuration["ASPNETCORE_URLS"] ?? _configuration["urls"] ?? "http://localhost:5000";
        var baseUrl = urls.Split(';').First().TrimEnd('/');
        return $"{baseUrl}/api/auth/callback";
    }
}

/// <summary>
/// A no-op data store — we manage tokens ourselves in SQLite.
/// </summary>
public class NullDataStore : IDataStore
{
    public Task ClearAsync() => Task.CompletedTask;
    public Task DeleteAsync<T>(string key) => Task.CompletedTask;
    public Task<T?> GetAsync<T>(string key) => Task.FromResult(default(T));
    public Task StoreAsync<T>(string key, T value) => Task.CompletedTask;
}
