using Microsoft.Extensions.Configuration;
using SecureMcpClient.Test;
using System.Net.Http.Headers;
using System.Net.Http.Json;

var config = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json")
    .Build();

var publicAppTokenProvider = new PublicAppTokenProvider(config);
var token = await publicAppTokenProvider.GetAccessTokenAsync();

HttpClient httpClient = new();
httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

while (true)
{
    Console.WriteLine("Press Enter to send a request to the MCP server..."); 
    string? question = Console.ReadLine();
    if (string.IsNullOrEmpty(question))
    {
        continue;
    }

    string requestUri = $"{config["Api:BaseUrl"]}{config["Api:Endpoint"]}";

    var response = await httpClient.PostAsJsonAsync(requestUri, question);

    var content = await response.Content.ReadAsStringAsync();
    if (response.IsSuccessStatusCode)
    {        
        Console.WriteLine($"Response: {content}");
    }
    else
    {
        Console.WriteLine($"StatusCode: {response.StatusCode}, Error: {content}");
    }
}

