using Microsoft.Agents.AI;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.AzureOpenAI;
using Microsoft.SemanticKernel.Memory;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using SecureBackendApi.Test;
using System.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

// ── 1. Azure Entra ID / JWT Authentication ──────────────────────────────────
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(options =>
    {
        builder.Configuration.Bind("EntraID", options);
        options.TokenValidationParameters.ValidateIssuer = false; // For external tenants
    },
    options => builder.Configuration.Bind("EntraID", options));

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("ApiAccess", policy =>
        policy.RequireAuthenticatedUser()
              .RequireAssertion(ctx =>
                  ctx.User.HasClaim(c => (c.Type == "scp" || c.Type == "http://schemas.microsoft.com/identity/claims/scope") &&
                      c.Value.Split(' ').Contains("access_as_user"))));

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<ConfidentialAppTokenProvider>();
builder.Services.AddTransient<AuthenticatedHttpHandler>();
builder.Services.AddHttpClient("MCPServer")
    .ConfigureHttpClient((sp, client) =>
    {
        var config = sp.GetRequiredService<IConfiguration>();
        client.BaseAddress = new Uri(config["McpServer:BaseUrl"]!);
    })
    .AddHttpMessageHandler<AuthenticatedHttpHandler>();
builder.Services.AddScoped(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient("MCPServer");
    var transport = new HttpClientTransport(new()
    {
        Endpoint = new Uri(config["McpServer:BaseUrl"]!),
        Name = "Weather Tool"
    }, httpClient);

    return McpClient.CreateAsync(transport).GetAwaiter().GetResult();
});

builder.Services.AddScoped(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var mcpClient = sp.GetRequiredService<McpClient>();

    var kernel = Kernel.CreateBuilder()
    .AddAzureOpenAIChatCompletion(deploymentName: config["AzureOpenAI:DeploymentName"]!, endpoint: config["AzureOpenAI:EndPoint"]!, apiKey: config["AzureOpenAI:ApiKey"]!)
    .Build();

    var tools = mcpClient.ListToolsAsync().AsTask().GetAwaiter().GetResult();

    kernel.Plugins.AddFromFunctions("WeatherTools", tools.Select(t => t.AsKernelFunction()));

    return kernel;
});

builder.Services.AddScoped(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var kernel = sp.GetRequiredService<Kernel>();

    ChatCompletionAgent chatCompletionAgent = new()
    {
        Name = "WeatherAgent",
        Instructions = "You are a helpful assistant that provides weather information based on the tools available to you. Use the tools to get accurate and up-to-date weather information for any location.",
        Kernel = kernel,       
        Arguments =
            new KernelArguments(new AzureOpenAIPromptExecutionSettings() { FunctionChoiceBehavior = FunctionChoiceBehavior.Auto() })
            {
            }
    };

    return chatCompletionAgent;
});

builder.Services.AddScoped(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var httpContextAccessor = sp.GetRequiredService<IHttpContextAccessor>();

    var userId = "U1";

    if (httpContextAccessor.HttpContext != null)
    {
        // Extract user information from the token
        userId = httpContextAccessor.HttpContext.User.Claims.FirstOrDefault(c => c.Type == "oid" || c.Type == "http://schemas.microsoft.com/identity/claims/objectidentifier")?.Value ?? "U1";
    }

    // Create an HttpClient for the Mem0 service.
    var httpClient = new HttpClient()
    {
        BaseAddress = new Uri("https://api.mem0.ai")
    };
    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Token", config["Mem0:ApiKey"]);

    // Create a Mem0 provider for the current user.
    var mem0Provider = new Mem0Provider(httpClient, options: new()
    {
        UserId = userId
    });

    return mem0Provider;
});

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapPost("/ask-agent", async ([FromBody]string prompt, ChatCompletionAgent agent, Mem0Provider mem0Provider) =>
{
    ChatHistoryAgentThread agentThread = new();
    agentThread.AIContextProviders.Add(mem0Provider);

    string completion = string.Empty;

    await foreach (ChatMessageContent response in agent.InvokeAsync(prompt, agentThread))
    {
        completion += response.Content;
    }

    return completion;
})
.RequireAuthorization("ApiAccess")
.WithName("AskAgent");

app.Run();

internal record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
