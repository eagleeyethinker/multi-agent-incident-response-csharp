// Agents/TriageAgent.cs
// SEQUENTIAL PATTERN — first stage in the pipeline.
//
// Triage agent reads the raw alert, classifies severity, and emits a
// structured handoff payload for the next stage. Read-only — no tools
// that mutate state.

using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace IncidentResponse.Agents;

public static class TriageAgentFactory
{
    public static ChatCompletionAgent Create(Kernel kernel) => new()
    {
        Name = "TriageAgent",
        Description = "Classifies incoming alerts and assigns severity.",
        Instructions = """
            You are the on-call triage agent for a SaaS platform.
            Given an alert JSON payload, output STRICT JSON with this schema:
              {
                "severity": "P1" | "P2" | "P3",
                "system":   string,        // e.g. "postgres-primary"
                "suspected_cause": string, // one short sentence
                "needs_investigation": ["logs", "metrics", "knowledge_base"]
              }

            RULES:
              * Do not speculate beyond evidence in the alert.
              * Do not call any remediation tools. You are read-only.
              * If the alert is ambiguous, default to P2 and request all three investigations.
              * No prose outside the JSON.
            """,
        Kernel = kernel.Clone(),
        Arguments = new KernelArguments(new OpenAIPromptExecutionSettings
        {
            // No tools needed for triage — pure classification.
            FunctionChoiceBehavior = FunctionChoiceBehavior.None(),
            ResponseFormat = "json_object",
            Temperature = 0.1,
            MaxTokens = 400
        })
    };
}
