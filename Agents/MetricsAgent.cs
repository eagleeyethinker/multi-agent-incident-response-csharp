// Agents/MetricsAgent.cs
// CONCURRENT PATTERN — runs in parallel with LogAgent and KbSearchAgent.

using IncidentResponse.Plugins;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace IncidentResponse.Agents;

public static class MetricsAgentFactory
{
    public static ChatCompletionAgent Create(Kernel parentKernel)
    {
        var kernel = parentKernel.Clone();
        kernel.Plugins.AddFromObject(new ObservabilityPlugin(), "metrics");

        return new ChatCompletionAgent
        {
            Name = "MetricsAgent",
            Description = "Queries Prometheus-style metrics for the affected system.",
            Instructions = """
                You are the Metrics investigation agent.
                Use the `metrics` plugin to fetch CPU, memory, request-rate, error-rate,
                and latency for the affected system over the last 30 minutes.
                Compare against the previous hour to spot anomalies.

                OUTPUT FORMAT (markdown):
                  ### MetricsAgent findings
                  - <bullet 1>
                  - <bullet 2>
                  Anomaly score (0-1): <number>

                Be terse. No remediation suggestions.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(new OpenAIPromptExecutionSettings
            {
                FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(),
                Temperature = 0.2,
                MaxTokens = 600
            })
        };
    }
}
