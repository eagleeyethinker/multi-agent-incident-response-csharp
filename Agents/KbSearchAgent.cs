// Agents/KbSearchAgent.cs
// CONCURRENT PATTERN — searches runbooks and past incidents.
// In production, this would query a vector store (Qdrant, Azure AI Search, pgvector).
// We expose it as a plugin so the agent can choose its own queries.

using IncidentResponse.Plugins;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace IncidentResponse.Agents;

public static class KbSearchAgentFactory
{
    public static ChatCompletionAgent Create(Kernel parentKernel)
    {
        var kernel = parentKernel.Clone();
        kernel.Plugins.AddFromObject(new ObservabilityPlugin(), "kb");

        return new ChatCompletionAgent
        {
            Name = "KbSearchAgent",
            Description = "Searches runbooks and historical incidents for prior art.",
            Instructions = """
                You are the Knowledge-Base agent.
                Use the `kb` plugin to find:
                  1. Runbooks for the affected system.
                  2. Past incidents in the last 90 days that match the symptoms.

                OUTPUT FORMAT (markdown):
                  ### KbSearchAgent findings
                  Matched runbooks:
                    - <name> (<one-line summary>)
                  Similar past incidents:
                    - INC-<id>: <one-line resolution>

                If nothing matches, say so explicitly. Do not fabricate runbooks.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(new OpenAIPromptExecutionSettings
            {
                FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(),
                Temperature = 0.2,
                MaxTokens = 700
            })
        };
    }
}
