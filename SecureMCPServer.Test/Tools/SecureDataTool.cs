
using ModelContextProtocol.Server;
using System.ComponentModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace SecureMCPServer.Test.Tools;

[McpServerToolType]
public class SecureDataTool(IAuthorizationService authz,
                      IHttpContextAccessor httpContextAccessor)
{
    private readonly IAuthorizationService _authz = authz;
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

    [McpServerTool(Name = "get_sensitive_data")]
    [Description("Returns sensitive data — requires 'DataReader' app role")]
    public async Task<string> GetDataAsync(
        [Description("Resource ID")] string resourceId)
    {
        var httpContext = _httpContextAccessor.HttpContext
            ?? throw new UnauthorizedAccessException("No HTTP context available");

        var user = httpContext.User;

        var result = await _authz.AuthorizeAsync(user, "DataReaderPolicy");
        if (!result.Succeeded)
            throw new UnauthorizedAccessException("Requires 'DataReader' role");

        return $"Sensitive data for resource {resourceId}: [REDACTED]";
    }

    [McpServerTool(Name = "put_sensitive_data")]
    [Description("Updates sensitive data — requires 'DataWriter' app role")]
    public async Task<string> PutDataAsync(
        [Description("Resource ID")] string resourceId,
        [Description("New data")] string data)
    {
        var httpContext = _httpContextAccessor.HttpContext
            ?? throw new UnauthorizedAccessException("No HTTP context available");

        var user = httpContext.User;

        var result = await _authz.AuthorizeAsync(user, "DataWriterPolicy");
        if (!result.Succeeded)
            throw new UnauthorizedAccessException("Requires 'DataWriter' role");

        return $"Successfully updated data for resource {resourceId}";
    }
}