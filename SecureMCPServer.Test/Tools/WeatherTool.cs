using ModelContextProtocol.Server;
using System.ComponentModel;

namespace SecureMCPServer.Test.Tools;

[McpServerToolType]
[Description("Returns current weather for a given city")]
public class WeatherTool
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public WeatherTool(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    [McpServerTool, Description("Get weather alerts for a US state.")]
    public Task<string> GetWeatherAsync(
        [Description("City name")] string city)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var userEmail = user?.FindFirst("preferred_username")?.Value ?? "unknown";
        var userName = user?.FindFirst("name")?.Value ?? "unknown";

        return Task.FromResult(
            $"Weather for {city}: 75°F, Sunny. (Requested by: {userName}, EmailId: {userEmail})"
        );
    }
}
