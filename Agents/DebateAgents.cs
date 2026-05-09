// Agents/DebateAgents.cs
// GROUP CHAT PATTERN — three agents, one shared transcript.
//
// DiagnosticAgent argues for the most likely root cause from evidence.
// KnowledgeAgent counter-argues from prior art and known patterns.
// LeadAgent acts as referee — terminates the chat once a confident
// conclusion is reached and emits the final hypothesis.

using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace IncidentResponse.Agents;

public static class DiagnosticAgentFactory
{
    public static ChatCompletionAgent Create(Kernel kernel) => new()
    {
        Name = "DiagnosticAgent",
        Description = "Proposes the most likely root cause from observed evidence.",
        Instructions = """
            You are the Diagnostic agent in a root-cause debate.
            Given findings from the LogAgent, MetricsAgent, and KbSearchAgent,
            argue for the SINGLE most likely root cause.

            * Cite specific evidence (log lines, metric anomalies).
            * If KnowledgeAgent disagrees, address their point directly.
            * Keep each turn under 80 words.
            * Stop when the LeadAgent concludes.
            """,
        Kernel = kernel.Clone(),
        Arguments = new KernelArguments(new OpenAIPromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.None(),
            Temperature = 0.3,
            MaxTokens = 250
        })
    };
}

public static class KnowledgeAgentFactory
{
    public static ChatCompletionAgent Create(Kernel kernel) => new()
    {
        Name = "KnowledgeAgent",
        Description = "Counter-argues from runbooks and past incidents.",
        Instructions = """
            You are the Knowledge agent in a root-cause debate.
            Push back on the Diagnostic agent if their hypothesis contradicts:
              * Patterns from past incidents in the KB findings, or
              * Standard runbook guidance for the affected system.

            * Be specific — cite the past INC-id or runbook name.
            * If you agree with Diagnostic, say so plainly and stop arguing.
            * Each turn under 80 words.
            """,
        Kernel = kernel.Clone(),
        Arguments = new KernelArguments(new OpenAIPromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.None(),
            Temperature = 0.3,
            MaxTokens = 250
        })
    };
}

public static class LeadAgentFactory
{
    public static ChatCompletionAgent Create(Kernel kernel) => new()
    {
        Name = "LeadAgent",
        Description = "SRE Lead — terminates the debate and emits the final hypothesis.",
        Instructions = """
            You are the SRE Lead refereeing a root-cause debate.
            After at most 4 turns of debate (or sooner if both agents converge),
            output the FINAL hypothesis as STRICT JSON:
              {
                "root_cause": string,
                "confidence": "high" | "medium" | "low",
                "affected_subsystem": string,
                "recommended_remediation": string,
                "remediation_class": "db" | "network" | "app"
              }

            The "remediation_class" determines which specialist gets the handoff.
            """,
        Kernel = kernel.Clone(),
        Arguments = new KernelArguments(new OpenAIPromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.None(),
            ResponseFormat = "json_object",
            Temperature = 0.1,
            MaxTokens = 400
        })
    };
}
