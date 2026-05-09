// Agents/LogAgent.cs
// CONCURRENT PATTERN — one of three parallel investigators.
//
// Reads logs via an ObservabilityPlugin tool. The agent decides which
// log queries to run, summarizes findings, and emits a short report.

using IncidentResponse.Plugins;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace IncidentResponse.Agents;

public static class LogAgentFactory
{
    public static ChatCompletionAgent Create(Kernel parentKernel)
    {
        var kernel = parentKernel.Clone();
        kernel.Plugins.AddFromObject(new ObservabilityPlugin(), "logs");

        return new ChatCompletionAgent
        {
            Name = "LogAgent",
            Description = "Searches application logs for anomalies in the last 30 minutes.",
            Instructions = """
                You are the Log investigation agent.
                Use the `logs` plugin to query for errors, warnings, and anomalous patterns
                in the affected system. Stay within the last 30 minutes unless the alert
                explicitly says otherwise.

                OUTPUT FORMAT (markdown):
                  ### LogAgent findings
                  - <bullet 1>
                  - <bullet 2>
                  Top suspect line: `<one log line>`

                Be terse. Three bullets max. No remediation suggestions.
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
