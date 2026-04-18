using Microsoft.Identity.Client;

namespace SecureBackendApi.Test;

public class ConfidentialAppTokenProvider(IConfiguration config)
{
    private readonly IConfidentialClientApplication _app = ConfidentialClientApplicationBuilder
            .Create(config["EntraID:ClientId"])
            .WithClientSecret(config["EntraID:ClientSecret"])
            .WithAuthority(config["EntraID:Instance"])
            .Build();

    private readonly string[] _scopes = config.GetSection("EntraID:Scopes").Get<string[]>()!;

    public async Task<string> GetAccessTokenAsync()
    {
        // Client Credentials flow (service-to-service)
        var result = await _app
            .AcquireTokenForClient(_scopes)
            .ExecuteAsync();

        return result.AccessToken;
    }

    public async Task<string> GetOBOAccessTokenAsync(string userToken)
    {
        // On-Behalf-Of flow (service-to-service with user context)
        var result = await _app
            .AcquireTokenOnBehalfOf(_scopes, new UserAssertion(userToken))
            .ExecuteAsync();
        return result.AccessToken;
    }
}