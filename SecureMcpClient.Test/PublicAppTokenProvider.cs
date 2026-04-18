using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Identity.Client;

namespace SecureMcpClient.Test;

public class PublicAppTokenProvider(IConfiguration config)
{
    private readonly IPublicClientApplication _app = PublicClientApplicationBuilder
            .Create(config["EntraID:ClientId"]!)
            .WithAuthority(config["EntraID:Authority"]!)
            .WithRedirectUri(config["EntraID:RedirectUri"]!) // or http://localhost:port
            .Build();
    private readonly string[] _scopes = config.GetSection("EntraID:Scopes").Get<string[]>()!;

    public async Task<string> GetAccessTokenAsync()
    {
        // Authorization Code(PKCE) flow (UI-to-service)
        var result = await _app
            .AcquireTokenInteractive(_scopes)
            .ExecuteAsync();

        return result.AccessToken;
    }
}