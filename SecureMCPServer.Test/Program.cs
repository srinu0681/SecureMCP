using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Identity.Web;
using ModelContextProtocol.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ── 1. Azure Entra ID / JWT Authentication ──────────────────────────────────
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("EntraID"));

// ── 2. Authorization policies ────────────────────────────────────────────────
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("McpAccess", policy =>
        policy.RequireAuthenticatedUser()
              .RequireAssertion(ctx =>
                  // Delegated token: has scp claim (user-facing clients)
                  ctx.User.HasClaim(c => (c.Type == "scp" || c.Type == "http://schemas.microsoft.com/identity/claims/scope") &&
                                        c.Value.Split(' ').Contains("access_as_user"))
                  ||
                  // App-only token: has roles claim (client credentials flow)
                  ctx.User.HasClaim(c => c.Type == "http://schemas.microsoft.com/ws/2008/06/identity/claims/role" &&
                                        c.Value == "MCP.Access")
              ))
    .AddPolicy("DataReaderPolicy", policy =>
        policy.RequireAuthenticatedUser()
              .RequireAssertion(ctx =>
                  ctx.User.IsInRole("DataReader") ||          // delegated
                  ctx.User.HasClaim("http://schemas.microsoft.com/ws/2008/06/identity/claims/role", "DataReader")    // app-only
              ));

// ── 3. Required for accessing HttpContext inside tool classes ─────────────────
builder.Services.AddHttpContextAccessor();

// ── 4. MCP Server registration ───────────────────────────────────────────────
builder.Services
    .AddMcpServer()
    .WithHttpTransport()         // SSE + HTTP streaming
    .WithToolsFromAssembly();    // Auto-discover [McpTool] classes

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// ── 5. Protect MCP endpoints ─────────────────────────────────────────────────
app.MapMcp("/mcp")
   .RequireAuthorization("McpAccess");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.Run();