using Azure.Core;

namespace SecureBackendApi.Test;

public class AuthenticatedHttpHandler(ConfidentialAppTokenProvider confidentialAppTokenProvider, IHttpContextAccessor httpContextAccessor) : DelegatingHandler()
{
    private readonly ConfidentialAppTokenProvider _confidentialAppTokenProvider = confidentialAppTokenProvider;
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken ct)
    {
        // Extract the incoming user token from the Authorization header
        var incomingToken = _httpContextAccessor.HttpContext!.Request.Headers.Authorization.ToString().Replace("Bearer ", "");

        // Inject fresh OBO token on every request (MSAL caches internally)
        var oboAccessToken = await _confidentialAppTokenProvider.GetOBOAccessTokenAsync(incomingToken);


        request.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", oboAccessToken);

        return await base.SendAsync(request, ct);
    }
}