// Program.cs
// Entry point for the Multi-Agent Incident Response system.
// Wires Azure OpenAI -> Kernel -> IncidentOrchestrator and runs an incident.

using IncidentResponse.Orchestration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

// 1. Load config (Azure OpenAI endpoint, deployment, API key).
var config = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: false)
    .AddEnvironmentVariables()
    .Build();

var endpoint = config["AzureOpenAI:Endpoint"]
    ?? throw new InvalidOperationException("AzureOpenAI:Endpoint missing.");
var deployment = config["AzureOpenAI:DeploymentName"]
    ?? throw new InvalidOperationException("AzureOpenAI:DeploymentName missing.");
var apiKey = config["AzureOpenAI:ApiKey"]
    ?? throw new InvalidOperationException("AzureOpenAI:ApiKey missing.");

// 2. Build a Kernel. Each agent will Clone() this so plugins can vary per agent.
var builder = Kernel.CreateBuilder();
builder.AddAzureOpenAIChatCompletion(deployment, endpoint, apiKey);
builder.Services.AddLogging(c => c.AddConsole().SetMinimumLevel(LogLevel.Information));
var kernel = builder.Build();

// 3. Read a sample alert.
var alertPath = args.FirstOrDefault() ?? "samples/alert-db-cpu-spike.json";
var alertJson = await File.ReadAllTextAsync(alertPath);

Console.WriteLine("============================================================");
Console.WriteLine($"INCIDENT RECEIVED  ::  {Path.GetFileName(alertPath)}");
Console.WriteLine("============================================================\n");

// 4. Run the orchestrator end-to-end.
var orchestrator = new IncidentOrchestrator(kernel);
var report = await orchestrator.HandleIncidentAsync(alertJson);

Console.WriteLine("\n============================================================");
Console.WriteLine("INCIDENT RESOLVED  ::  Final report");
Console.WriteLine("============================================================");
Console.WriteLine(report);
